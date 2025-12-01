using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ClaudeCodeVisualStudio.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace ClaudeCodeVisualStudio.Services;

/// <summary>
/// Service for interacting with Claude Code CLI
/// Manages process lifecycle, sends prompts, and streams responses
/// </summary>
public class ClaudeCodeService : IDisposable
{
    private Process? _cliProcess;
    private readonly object _processLock = new();
    private string? _cliPath;

    /// <summary>
    /// Event raised when a response chunk is received (for streaming)
    /// </summary>
    public event EventHandler<ResponseChunkEventArgs>? ResponseChunkReceived;

    /// <summary>
    /// Event raised when a complete response is received
    /// </summary>
    public event EventHandler<ResponseCompleteEventArgs>? ResponseComplete;

    /// <summary>
    /// Event raised when an error occurs
    /// </summary>
    public event EventHandler<ErrorEventArgs>? ErrorOccurred;

    /// <summary>
    /// Checks if the Claude Code CLI is installed
    /// </summary>
    public async Task<bool> CheckCliInstalledAsync()
    {
        _cliPath = await FindCliPathAsync();
        return !string.IsNullOrEmpty(_cliPath);
    }

    /// <summary>
    /// Checks if the user is authenticated with Claude Code
    /// </summary>
    public async Task<bool> CheckAuthenticatedAsync()
    {
        if (string.IsNullOrEmpty(_cliPath))
        {
            _cliPath = await FindCliPathAsync();
            if (string.IsNullOrEmpty(_cliPath)) return false;
        }

        try
        {
            var result = await RunCliCommandAsync("auth", "status");
            return result.Contains("authenticated", StringComparison.OrdinalIgnoreCase) ||
                   result.Contains("logged in", StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Sends a prompt to Claude Code and streams the response
    /// </summary>
    public async Task SendPromptAsync(string prompt, EditorContext? context, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(_cliPath))
        {
            _cliPath = await FindCliPathAsync();
            if (string.IsNullOrEmpty(_cliPath))
            {
                ErrorOccurred?.Invoke(this, new ErrorEventArgs("Claude Code CLI not found"));
                return;
            }
        }

        try
        {
            // Build the full prompt with context
            var fullPrompt = BuildPromptWithContext(prompt, context);

            // Start the CLI process in print mode for streaming
            await StartStreamingSessionAsync(fullPrompt, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // Cancelled by user
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke(this, new ErrorEventArgs($"Error: {ex.Message}"));
        }
    }

    /// <summary>
    /// Sends a prompt and waits for the complete response
    /// </summary>
    public async Task<string> SendPromptAndWaitAsync(string prompt, EditorContext? context, CancellationToken cancellationToken = default)
    {
        var responseBuilder = new StringBuilder();
        var tcs = new TaskCompletionSource<string>();

        void OnChunk(object? sender, ResponseChunkEventArgs e)
        {
            responseBuilder.Append(e.Chunk);
        }

        void OnComplete(object? sender, ResponseCompleteEventArgs e)
        {
            tcs.TrySetResult(responseBuilder.ToString());
        }

        void OnError(object? sender, ErrorEventArgs e)
        {
            tcs.TrySetException(new Exception(e.Message));
        }

        ResponseChunkReceived += OnChunk;
        ResponseComplete += OnComplete;
        ErrorOccurred += OnError;

        try
        {
            await SendPromptAsync(prompt, context, cancellationToken);
            return await tcs.Task;
        }
        finally
        {
            ResponseChunkReceived -= OnChunk;
            ResponseComplete -= OnComplete;
            ErrorOccurred -= OnError;
        }
    }

    /// <summary>
    /// Cancels the current operation
    /// </summary>
    public void Cancel()
    {
        lock (_processLock)
        {
            if (_cliProcess != null && !_cliProcess.HasExited)
            {
                try
                {
                    _cliProcess.Kill();
                }
                catch { }
            }
        }
    }

    private async Task StartStreamingSessionAsync(string prompt, CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = _cliPath,
            Arguments = $"--print --output-format stream-json",
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        lock (_processLock)
        {
            _cliProcess = new Process { StartInfo = startInfo };
            _cliProcess.Start();
        }

        // Write prompt to stdin
        await _cliProcess.StandardInput.WriteLineAsync(prompt);
        _cliProcess.StandardInput.Close();

        // Read output stream
        var responseBuilder = new StringBuilder();
        var buffer = new char[1024];

        while (!_cliProcess.StandardOutput.EndOfStream && !cancellationToken.IsCancellationRequested)
        {
            var line = await _cliProcess.StandardOutput.ReadLineAsync();
            if (string.IsNullOrEmpty(line)) continue;

            try
            {
                // Parse streaming JSON format
                var json = JObject.Parse(line);
                var type = json["type"]?.ToString();

                if (type == "assistant")
                {
                    var content = json["content"]?.ToString();
                    if (!string.IsNullOrEmpty(content))
                    {
                        responseBuilder.Append(content);
                        ResponseChunkReceived?.Invoke(this, new ResponseChunkEventArgs(content));
                    }
                }
                else if (type == "result")
                {
                    // Final result
                    var content = json["result"]?.ToString() ?? responseBuilder.ToString();
                    ResponseComplete?.Invoke(this, new ResponseCompleteEventArgs(content, true));
                    return;
                }
                else if (type == "error")
                {
                    var error = json["error"]?.ToString() ?? "Unknown error";
                    ErrorOccurred?.Invoke(this, new ErrorEventArgs(error));
                    return;
                }
            }
            catch (JsonException)
            {
                // Not JSON, treat as plain text
                responseBuilder.Append(line);
                ResponseChunkReceived?.Invoke(this, new ResponseChunkEventArgs(line + "\n"));
            }
        }

        // Check stderr for errors
        var stderr = await _cliProcess.StandardError.ReadToEndAsync();
        if (!string.IsNullOrWhiteSpace(stderr))
        {
            ErrorOccurred?.Invoke(this, new ErrorEventArgs(stderr));
        }

        ResponseComplete?.Invoke(this, new ResponseCompleteEventArgs(responseBuilder.ToString(), _cliProcess.ExitCode == 0));
    }

    private string BuildPromptWithContext(string prompt, EditorContext? context)
    {
        if (context == null) return prompt;

        var sb = new StringBuilder();

        // Add file context if available
        if (!string.IsNullOrEmpty(context.ActiveFilePath))
        {
            sb.AppendLine($"Current file: {context.ActiveFilePath}");

            if (!string.IsNullOrEmpty(context.SelectedText))
            {
                sb.AppendLine("Selected code:");
                sb.AppendLine("```");
                sb.AppendLine(context.SelectedText);
                sb.AppendLine("```");
            }
            else if (!string.IsNullOrEmpty(context.FileContent))
            {
                // Truncate if too long
                var content = context.FileContent;
                var maxLines = ClaudeCodePackage.Instance?.GetDialogPage(typeof(ClaudeCodeOptionsPage)) is ClaudeCodeOptionsPage options
                    ? options.MaxContextLines
                    : 500;

                var lines = content.Split('\n');
                if (lines.Length > maxLines)
                {
                    content = string.Join("\n", lines.Take(maxLines)) + $"\n... ({lines.Length - maxLines} more lines)";
                }

                sb.AppendLine("File content:");
                sb.AppendLine($"```{context.Language}");
                sb.AppendLine(content);
                sb.AppendLine("```");
            }
        }

        // Add error context if available
        if (context.Errors?.Count > 0)
        {
            sb.AppendLine("Current errors:");
            foreach (var error in context.Errors.Take(5))
            {
                sb.AppendLine($"- Line {error.Line}: {error.Message}");
            }
        }

        // Add the user's prompt
        sb.AppendLine();
        sb.AppendLine("User request:");
        sb.AppendLine(prompt);

        return sb.ToString();
    }

    private async Task<string> RunCliCommandAsync(params string[] args)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = _cliPath,
            Arguments = string.Join(" ", args),
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        using var process = Process.Start(startInfo);
        if (process == null) return string.Empty;

        var output = await process.StandardOutput.ReadToEndAsync();
        await process.WaitForExitAsync();
        return output;
    }

    private async Task<string?> FindCliPathAsync()
    {
        // Check if user specified a path in settings
        if (ClaudeCodePackage.Instance?.GetDialogPage(typeof(ClaudeCodeOptionsPage)) is ClaudeCodeOptionsPage options
            && !string.IsNullOrEmpty(options.CliPath))
        {
            if (File.Exists(options.CliPath))
                return options.CliPath;
        }

        // Common installation locations
        var possiblePaths = new[]
        {
            // Windows npm global
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "npm", "claude.cmd"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "npm", "claude"),
            // User profile
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude", "claude.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude", "claude"),
            // Program Files
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Claude Code", "claude.exe"),
        };

        foreach (var path in possiblePaths)
        {
            if (File.Exists(path))
                return path;
        }

        // Try to find via PATH
        return await FindInPathAsync("claude");
    }

    private async Task<string?> FindInPathAsync(string executable)
    {
        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = "where",
                Arguments = executable,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            };

            using var process = Process.Start(startInfo);
            if (process == null) return null;

            var output = await process.StandardOutput.ReadToEndAsync();
            await process.WaitForExitAsync();

            if (process.ExitCode == 0 && !string.IsNullOrWhiteSpace(output))
            {
                return output.Split('\n')[0].Trim();
            }
        }
        catch { }

        return null;
    }

    public void Dispose()
    {
        Cancel();
        _cliProcess?.Dispose();
    }
}

public class ResponseChunkEventArgs : EventArgs
{
    public string Chunk { get; }
    public ResponseChunkEventArgs(string chunk) => Chunk = chunk;
}

public class ResponseCompleteEventArgs : EventArgs
{
    public string Response { get; }
    public bool Success { get; }
    public ResponseCompleteEventArgs(string response, bool success)
    {
        Response = response;
        Success = success;
    }
}

public class ErrorEventArgs : EventArgs
{
    public string Message { get; }
    public ErrorEventArgs(string message) => Message = message;
}
