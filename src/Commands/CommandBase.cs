using System;
using System.Threading.Tasks;
using Community.VisualStudio.Toolkit;
using Microsoft.VisualStudio.Shell;

namespace ClaudeCodeVisualStudio.Commands;

/// <summary>
/// Base class for Claude Code commands
/// </summary>
public abstract class CommandBase<T> : BaseCommand<T> where T : class, new()
{
    /// <summary>
    /// Gets the package instance
    /// </summary>
    protected ClaudeCodePackage? Package => ClaudeCodePackage.Instance;

    /// <summary>
    /// Opens the chat window and optionally sends a prompt
    /// </summary>
    protected async Task OpenChatAndSendAsync(string prompt, bool includeContext = true)
    {
        if (Package == null) return;

        var chatWindow = await Package.ShowChatWindowAsync();
        if (chatWindow?.Content is ToolWindows.ChatToolWindowControl control)
        {
            Models.EditorContext? context = null;
            if (includeContext)
            {
                context = await Package.EditorContextProvider.GetCurrentContextAsync();
            }

            await control.SendMessageAsync(prompt, context);
        }
    }

    /// <summary>
    /// Logs a message to the output pane
    /// </summary>
    protected async Task LogAsync(string message)
    {
        if (Package != null)
        {
            await Package.OutputPaneAsync(message);
        }
    }

    /// <summary>
    /// Shows a status bar message
    /// </summary>
    protected async Task ShowStatusAsync(string message)
    {
        await VS.StatusBar.ShowMessageAsync(message);
    }
}
