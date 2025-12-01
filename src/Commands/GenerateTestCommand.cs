using System;
using System.IO;
using System.Threading.Tasks;
using Community.VisualStudio.Toolkit;
using Microsoft.VisualStudio.Shell;

namespace ClaudeCodeVisualStudio.Commands;

/// <summary>
/// Command to generate unit tests for the selected code
/// </summary>
[Command(PackageGuids.guidClaudeCodePackageCmdSetString, PackageIds.GenerateTestCommandId)]
internal sealed class GenerateTestCommand : CommandBase<GenerateTestCommand>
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

            await ShowStatusAsync("Asking Claude to generate tests...");

            // Determine the test framework based on the project
            var testFramework = await DetectTestFrameworkAsync(context);

            string prompt;
            if (!string.IsNullOrWhiteSpace(context.SelectedText))
            {
                prompt = $"Please generate comprehensive unit tests for this code using {testFramework}:\n\n" +
                         $"```{context.Language}\n{context.SelectedText}\n```\n\n" +
                         "Include:\n" +
                         "- Happy path tests\n" +
                         "- Edge cases\n" +
                         "- Error handling tests\n" +
                         "- Appropriate mocking where needed";
            }
            else
            {
                var fileName = Path.GetFileNameWithoutExtension(context.ActiveFilePath);
                prompt = $"Please generate comprehensive unit tests for the '{fileName}' class/module using {testFramework}.\n\n" +
                         "Include:\n" +
                         "- Happy path tests for all public methods\n" +
                         "- Edge cases\n" +
                         "- Error handling tests\n" +
                         "- Appropriate mocking where needed";
            }

            await OpenChatAndSendAsync(prompt, includeContext: true);
        }
        catch (Exception ex)
        {
            await LogAsync($"Error: {ex.Message}");
        }
    }

    private async Task<string> DetectTestFrameworkAsync(Models.EditorContext context)
    {
        // Default frameworks based on language
        var language = context.Language?.ToLowerInvariant() ?? "";

        return language switch
        {
            "csharp" => "xUnit (or NUnit/MSTest if preferred)",
            "vb" => "MSTest",
            "fsharp" => "xUnit or Expecto",
            "javascript" or "typescript" => "Jest",
            "python" => "pytest",
            _ => "appropriate testing framework"
        };
    }

    protected override void BeforeQueryStatus(EventArgs e)
    {
        ThreadHelper.JoinableTaskFactory.Run(async () =>
        {
            if (Package != null)
            {
                var context = await Package.EditorContextProvider.GetCurrentContextAsync();
                Command.Visible = context != null;
            }
        });
    }
}
