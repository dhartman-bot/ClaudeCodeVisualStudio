using System;
using System.Threading.Tasks;
using Community.VisualStudio.Toolkit;
using Microsoft.VisualStudio.Shell;

namespace ClaudeCodeVisualStudio.Commands;

/// <summary>
/// Command to explain the currently selected code
/// </summary>
[Command(PackageGuids.guidClaudeCodePackageCmdSetString, PackageIds.ExplainCodeCommandId)]
internal sealed class ExplainCodeCommand : CommandBase<ExplainCodeCommand>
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
                await VS.MessageBox.ShowWarningAsync("No Selection", "Please select some code to explain.");
                return;
            }

            await ShowStatusAsync("Asking Claude to explain code...");
            await OpenChatAndSendAsync(
                $"Please explain what this code does, step by step:\n\n```\n{selectedText}\n```",
                includeContext: true);
        }
        catch (Exception ex)
        {
            await LogAsync($"Error: {ex.Message}");
        }
    }

    protected override void BeforeQueryStatus(EventArgs e)
    {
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
