using System;
using System.Threading.Tasks;
using Community.VisualStudio.Toolkit;
using Microsoft.VisualStudio.Shell;

namespace ClaudeCodeVisualStudio.Commands;

/// <summary>
/// Command to ask Claude to fix errors in the current file
/// </summary>
[Command(PackageGuids.guidClaudeCodePackageCmdSetString, PackageIds.FixErrorCommandId)]
internal sealed class FixErrorCommand : CommandBase<FixErrorCommand>
{
    protected override async Task ExecuteAsync(OleMenuCmdEventArgs e)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();

        try
        {
            if (Package == null) return;

            var context = await Package.EditorContextProvider.GetCurrentContextAsync();
            if (context == null)
            {
                await VS.MessageBox.ShowWarningAsync("No File", "Please open a file first.");
                return;
            }

            await ShowStatusAsync("Asking Claude to fix errors...");

            string prompt;
            if (context.Errors?.Count > 0)
            {
                prompt = "Please fix the following errors in my code:\n\n";
                foreach (var error in context.Errors)
                {
                    prompt += $"- Line {error.Line}: {error.Code} - {error.Message}\n";
                }
                prompt += "\nProvide the corrected code with explanations.";
            }
            else
            {
                // No specific errors, ask about the current selection or cursor position
                if (!string.IsNullOrWhiteSpace(context.SelectedText))
                {
                    prompt = $"Please review this code for potential issues and suggest improvements:\n\n```{context.Language}\n{context.SelectedText}\n```";
                }
                else
                {
                    prompt = "Please review the current file for any errors, bugs, or issues and suggest fixes.";
                }
            }

            await OpenChatAndSendAsync(prompt, includeContext: true);
        }
        catch (Exception ex)
        {
            await LogAsync($"Error: {ex.Message}");
        }
    }
}
