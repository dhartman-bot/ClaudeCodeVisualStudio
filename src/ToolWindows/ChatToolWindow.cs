using System;
using System.Runtime.InteropServices;
using Community.VisualStudio.Toolkit;
using Microsoft.VisualStudio.Imaging;
using Microsoft.VisualStudio.Shell;

namespace ClaudeCodeVisualStudio.ToolWindows;

/// <summary>
/// Claude Code Chat Tool Window
/// </summary>
[Guid("e5f6a7b8-c9d0-1234-ef01-567890123456")]
public class ChatToolWindow : BaseToolWindow<ChatToolWindow>
{
    public override string GetTitle(int toolWindowId) => "Claude Code";

    public override Type PaneType => typeof(Pane);

    public override async Task<FrameworkElement> CreateAsync(int toolWindowId, CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        return new ChatToolWindowControl();
    }

    [Guid("f6a7b8c9-d0e1-2345-f012-678901234567")]
    internal class Pane : ToolWindowPane
    {
        public Pane()
        {
            BitmapImageMoniker = KnownMonikers.Chat;
        }
    }
}
