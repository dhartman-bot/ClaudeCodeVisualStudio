using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using ClaudeCodeVisualStudio.Commands;
using ClaudeCodeVisualStudio.Services;
using ClaudeCodeVisualStudio.ToolWindows;
using Community.VisualStudio.Toolkit;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;

namespace ClaudeCodeVisualStudio;

/// <summary>
/// Claude Code Visual Studio Extension Package
/// Integrates Claude Code AI assistant into Visual Studio 2022
/// </summary>
[PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
[Guid(PackageGuidString)]
[ProvideMenuResource("Menus.ctmenu", 1)]
[ProvideToolWindow(typeof(ChatToolWindow), Style = VsDockStyle.Tabbed, Window = "3ae79031-e1bc-11d0-8f78-00a0c9110057")]
[ProvideAutoLoad(VSConstants.UICONTEXT.SolutionExists_string, PackageAutoLoadFlags.BackgroundLoad)]
[ProvideOptionPage(typeof(ClaudeCodeOptionsPage), "Claude Code", "General", 0, 0, true)]
public sealed class ClaudeCodePackage : ToolkitPackage
{
    public const string PackageGuidString = "a1b2c3d4-e5f6-7890-abcd-ef1234567890";

    // Service instances (lazy loaded)
    private ClaudeCodeService? _claudeCodeService;
    private EditorContextProvider? _editorContextProvider;

    /// <summary>
    /// Gets the Claude Code service instance
    /// </summary>
    public ClaudeCodeService ClaudeCodeService
    {
        get
        {
            _claudeCodeService ??= new ClaudeCodeService();
            return _claudeCodeService;
        }
    }

    /// <summary>
    /// Gets the editor context provider instance
    /// </summary>
    public EditorContextProvider EditorContextProvider
    {
        get
        {
            _editorContextProvider ??= new EditorContextProvider();
            return _editorContextProvider;
        }
    }

    /// <summary>
    /// Singleton instance for easy access
    /// </summary>
    public static ClaudeCodePackage? Instance { get; private set; }

    protected override async Task InitializeAsync(CancellationToken cancellationToken, IProgress<ServiceProgressData> progress)
    {
        await base.InitializeAsync(cancellationToken, progress);

        // Store instance for global access
        Instance = this;

        // Switch to the main thread for UI-related initialization
        await JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        // Register commands
        await OpenChatCommand.InitializeAsync(this);
        await AskAboutSelectionCommand.InitializeAsync(this);
        await ExplainCodeCommand.InitializeAsync(this);
        await FixErrorCommand.InitializeAsync(this);
        await GenerateTestCommand.InitializeAsync(this);

        // Log initialization
        await OutputPaneAsync("Claude Code extension initialized successfully.");

        // Check CLI availability
        await CheckClaudeCodeCliAsync();
    }

    /// <summary>
    /// Checks if Claude Code CLI is installed and authenticated
    /// </summary>
    private async Task CheckClaudeCodeCliAsync()
    {
        await JoinableTaskFactory.SwitchToMainThreadAsync();

        try
        {
            var isInstalled = await ClaudeCodeService.CheckCliInstalledAsync();
            if (!isInstalled)
            {
                await VS.MessageBox.ShowWarningAsync(
                    "Claude Code CLI Not Found",
                    "Claude Code CLI is not installed or not in PATH. Please install it from https://docs.anthropic.com/claude-code");
                return;
            }

            var isAuthenticated = await ClaudeCodeService.CheckAuthenticatedAsync();
            if (!isAuthenticated)
            {
                await OutputPaneAsync("Claude Code CLI is installed but not authenticated. Run 'claude auth login' in terminal.");
            }
            else
            {
                await OutputPaneAsync("Claude Code CLI is ready.");
            }
        }
        catch (Exception ex)
        {
            await OutputPaneAsync($"Error checking Claude Code CLI: {ex.Message}");
        }
    }

    /// <summary>
    /// Writes a message to the Claude Code output pane
    /// </summary>
    public async Task OutputPaneAsync(string message)
    {
        var pane = await VS.Windows.CreateOutputWindowPaneAsync("Claude Code");
        await pane.WriteLineAsync($"[{DateTime.Now:HH:mm:ss}] {message}");
    }

    /// <summary>
    /// Opens the chat tool window
    /// </summary>
    public async Task<ChatToolWindow?> ShowChatWindowAsync()
    {
        return await ShowToolWindowAsync<ChatToolWindow>();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _claudeCodeService?.Dispose();
        }
        base.Dispose(disposing);
    }
}

/// <summary>
/// Options page for Claude Code settings
/// </summary>
[Guid("b2c3d4e5-f6a7-8901-bcde-f23456789012")]
public class ClaudeCodeOptionsPage : DialogPage
{
    [Category("General")]
    [DisplayName("Claude Code CLI Path")]
    [Description("Path to the Claude Code CLI executable. Leave empty for auto-detection.")]
    public string CliPath { get; set; } = string.Empty;

    [Category("General")]
    [DisplayName("Default Model")]
    [Description("Default Claude model to use for requests.")]
    public ClaudeModel DefaultModel { get; set; } = ClaudeModel.Sonnet;

    [Category("Context")]
    [DisplayName("Auto-Include File Context")]
    [Description("Automatically include the current file in prompts.")]
    public bool AutoIncludeContext { get; set; } = true;

    [Category("Context")]
    [DisplayName("Max Context Lines")]
    [Description("Maximum number of lines to include as context.")]
    public int MaxContextLines { get; set; } = 500;

    [Category("UI")]
    [DisplayName("Stream Responses")]
    [Description("Stream responses as they arrive instead of waiting for completion.")]
    public bool StreamResponses { get; set; } = true;

    [Category("UI")]
    [DisplayName("Theme")]
    [Description("UI theme for the chat window.")]
    public ClaudeCodeTheme Theme { get; set; } = ClaudeCodeTheme.Auto;
}

public enum ClaudeModel
{
    Sonnet,
    Opus,
    Haiku
}

public enum ClaudeCodeTheme
{
    Auto,
    Light,
    Dark
}
