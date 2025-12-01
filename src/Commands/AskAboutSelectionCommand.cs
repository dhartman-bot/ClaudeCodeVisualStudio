using System;
using System.Threading.Tasks;
using Community.VisualStudio.Toolkit;
using Microsoft.VisualStudio.Shell;

namespace ClaudeCodeVisualStudio.Commands;

/// <summary>
/// Command to ask Claude about the currently selected code
/// Keyboard shortcut: Ctrl+K, Ctrl+A
/// </summary>
[Command(PackageGuids.guidClaudeCodePackageCmdSetString, PackageIds.AskAboutSelectionCommandId)]
internal sealed class AskAboutSelectionCommand : CommandBase<AskAboutSelectionCommand>
{
    protected override async Task ExecuteAsync(OleMenuCmdEventArgs e)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();

        try
        {
            if (Package == null) return;

            var selectedText = await Package.EditorContextProvider.GetSelectedTextAsync();
            if (string.IsNullOrWhiteSpace(selectedText))
            {
                await VS.MessageBox.ShowWarningAsync("No Selection", "Please select some code first.");
                return;
            }

            // Open chat with a generic prompt - user can type their question
            var chatWindow = await Package.ShowChatWindowAsync();
            if (chatWindow?.Content is ToolWindows.ChatToolWindowControl control)
            {
                control.SetInputText($"About this code:\n```\n{selectedText}\n```\n\n");
                control.FocusInput();
            }
        }
        catch (Exception ex)
        {
            await LogAsync($"Error: {ex.Message}");
        }
    }

    protected override void BeforeQueryStatus(EventArgs e)
    {
        // Only show if there's a selection
        ThreadHelper.JoinableTaskFactory.Run(async () =>
        {
            if (Package != null)
            {
                var selectedText = await Package.EditorContextProvider.GetSelectedTextAsync();
                Command.Visible = !string.IsNullOrWhiteSpace(selectedText);
            }
        });
    }
}
