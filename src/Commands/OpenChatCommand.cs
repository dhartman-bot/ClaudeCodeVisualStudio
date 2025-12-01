using System;
using System.Threading.Tasks;
using Community.VisualStudio.Toolkit;
using Microsoft.VisualStudio.Shell;

namespace ClaudeCodeVisualStudio.Commands;

/// <summary>
/// Command to open the Claude Code chat window
/// Keyboard shortcut: Ctrl+K, Ctrl+C
/// </summary>
[Command(PackageGuids.guidClaudeCodePackageCmdSetString, PackageIds.OpenChatCommandId)]
internal sealed class OpenChatCommand : CommandBase<OpenChatCommand>
{
    protected override async Task ExecuteAsync(OleMenuCmdEventArgs e)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();

        try
        {
            if (Package != null)
            {
                await Package.ShowChatWindowAsync();
                await ShowStatusAsync("Claude Code chat opened");
            }
        }
        catch (Exception ex)
        {
            await LogAsync($"Error opening chat: {ex.Message}");
        }
    }
}

/// <summary>
/// Package GUIDs for command registration
/// </summary>
public static class PackageGuids
{
    public const string guidClaudeCodePackageString = "a1b2c3d4-e5f6-7890-abcd-ef1234567890";
    public const string guidClaudeCodePackageCmdSetString = "c3d4e5f6-a7b8-9012-cdef-345678901234";

    public static readonly Guid guidClaudeCodePackage = new(guidClaudeCodePackageString);
    public static readonly Guid guidClaudeCodePackageCmdSet = new(guidClaudeCodePackageCmdSetString);
}

/// <summary>
/// Command IDs
/// </summary>
public static class PackageIds
{
    public const int OpenChatCommandId = 0x0100;
    public const int AskAboutSelectionCommandId = 0x0101;
    public const int ExplainCodeCommandId = 0x0102;
    public const int FixErrorCommandId = 0x0103;
    public const int GenerateTestCommandId = 0x0104;
}
