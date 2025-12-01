using System;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ClaudeCodeVisualStudio.Models;
using ClaudeCodeVisualStudio.Services;
using Microsoft.VisualStudio.Shell;

namespace ClaudeCodeVisualStudio.ToolWindows;

/// <summary>
/// Chat window control for Claude Code interaction
/// </summary>
public partial class ChatToolWindowControl : UserControl
{
    private readonly ObservableCollection<ChatMessage> _messages = new();
    private CancellationTokenSource? _cancellationTokenSource;
    private EditorContext? _pendingContext;
    private ChatMessage? _currentStreamingMessage;

    public ChatToolWindowControl()
    {
        InitializeComponent();
        MessagesItemsControl.ItemsSource = _messages;

        // Subscribe to service events
        if (ClaudeCodePackage.Instance != null)
        {
            var service = ClaudeCodePackage.Instance.ClaudeCodeService;
            service.ResponseChunkReceived += OnResponseChunk;
            service.ResponseComplete += OnResponseComplete;
            service.ErrorOccurred += OnError;
        }

        // Add welcome message
        _messages.Add(ChatMessage.System(
            "Welcome to Claude Code! Ask me anything about your code, or use the right-click menu in the editor for quick actions.\n\n" +
            "Keyboard shortcuts:\n" +
            "• Ctrl+K, Ctrl+C - Open this chat\n" +
            "• Ctrl+K, Ctrl+A - Ask about selection"));
    }

    /// <summary>
    /// Sends a message to Claude with optional context
    /// </summary>
    public async Task SendMessageAsync(string prompt, EditorContext? context = null)
    {
        if (string.IsNullOrWhiteSpace(prompt))
            return;

        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();

        // Add user message
        var userMessage = ChatMessage.User(prompt, context);
        _messages.Add(userMessage);

        // Create streaming message placeholder
        _currentStreamingMessage = ChatMessage.Assistant(isStreaming: true);
        _messages.Add(_currentStreamingMessage);

        // Update UI state
        SetBusy(true);
        ScrollToBottom();

        // Send to Claude
        _cancellationTokenSource = new CancellationTokenSource();

        try
        {
            if (ClaudeCodePackage.Instance != null)
            {
                await ClaudeCodePackage.Instance.ClaudeCodeService.SendPromptAsync(
                    prompt, context, _cancellationTokenSource.Token);
            }
        }
        catch (Exception ex)
        {
            OnError(this, new ErrorEventArgs($"Failed to send message: {ex.Message}"));
        }
    }

    /// <summary>
    /// Sets the input text (used by commands)
    /// </summary>
    public void SetInputText(string text)
    {
        InputTextBox.Text = text;
        InputTextBox.CaretIndex = text.Length;
    }

    /// <summary>
    /// Focuses the input textbox
    /// </summary>
    public void FocusInput()
    {
        InputTextBox.Focus();
    }

    private void OnResponseChunk(object? sender, ResponseChunkEventArgs e)
    {
        ThreadHelper.JoinableTaskFactory.Run(async () =>
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();

            if (_currentStreamingMessage != null)
            {
                _currentStreamingMessage.Content += e.Chunk;

                // Force UI update
                var index = _messages.IndexOf(_currentStreamingMessage);
                if (index >= 0)
                {
                    _messages[index] = _currentStreamingMessage;
                }

                ScrollToBottom();
            }
        });
    }

    private void OnResponseComplete(object? sender, ResponseCompleteEventArgs e)
    {
        ThreadHelper.JoinableTaskFactory.Run(async () =>
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();

            if (_currentStreamingMessage != null)
            {
                _currentStreamingMessage.IsStreaming = false;
                if (string.IsNullOrEmpty(_currentStreamingMessage.Content))
                {
                    _currentStreamingMessage.Content = e.Response;
                }

                // Force UI update
                var index = _messages.IndexOf(_currentStreamingMessage);
                if (index >= 0)
                {
                    _messages[index] = _currentStreamingMessage;
                }

                _currentStreamingMessage = null;
            }

            SetBusy(false);
            ScrollToBottom();
        });
    }

    private void OnError(object? sender, ErrorEventArgs e)
    {
        ThreadHelper.JoinableTaskFactory.Run(async () =>
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();

            if (_currentStreamingMessage != null)
            {
                _currentStreamingMessage.IsStreaming = false;
                _currentStreamingMessage.Error = e.Message;

                var index = _messages.IndexOf(_currentStreamingMessage);
                if (index >= 0)
                {
                    _messages[index] = _currentStreamingMessage;
                }

                _currentStreamingMessage = null;
            }
            else
            {
                _messages.Add(ChatMessage.ErrorMessage(e.Message));
            }

            SetBusy(false);
            ScrollToBottom();
        });
    }

    private void SetBusy(bool busy)
    {
        SendButton.IsEnabled = !busy;
        InputTextBox.IsEnabled = !busy;
        StatusIndicator.Text = busy ? " ● Thinking..." : " ● Ready";
        StatusIndicator.Foreground = busy
            ? new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(234, 179, 8))
            : new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(34, 197, 94));
    }

    private void ScrollToBottom()
    {
        MessagesScrollViewer.ScrollToEnd();
    }

    private async void SendButton_Click(object sender, RoutedEventArgs e)
    {
        var text = InputTextBox.Text.Trim();
        if (string.IsNullOrEmpty(text))
            return;

        InputTextBox.Clear();

        // Include pending context if available
        var context = _pendingContext;
        _pendingContext = null;
        HideContextBar();

        // If no pending context, get current context
        if (context == null && ClaudeCodePackage.Instance != null)
        {
            var options = ClaudeCodePackage.Instance.GetDialogPage(typeof(ClaudeCodeOptionsPage)) as ClaudeCodeOptionsPage;
            if (options?.AutoIncludeContext == true)
            {
                context = await ClaudeCodePackage.Instance.EditorContextProvider.GetCurrentContextAsync();
            }
        }

        await SendMessageAsync(text, context);
    }

    private async void InputTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        // Ctrl+Enter or just Enter (without Shift) to send
        if (e.Key == Key.Enter && !Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
        {
            if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control) || !string.IsNullOrWhiteSpace(InputTextBox.Text))
            {
                e.Handled = true;
                SendButton_Click(sender, e);
            }
        }
        // Escape to cancel
        else if (e.Key == Key.Escape)
        {
            _cancellationTokenSource?.Cancel();
            if (ClaudeCodePackage.Instance != null)
            {
                ClaudeCodePackage.Instance.ClaudeCodeService.Cancel();
            }
        }
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        _messages.Clear();
        _messages.Add(ChatMessage.System("Conversation cleared. How can I help you?"));
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        // Open the options dialog
        ThreadHelper.JoinableTaskFactory.Run(async () =>
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            ClaudeCodePackage.Instance?.ShowOptionPage(typeof(ClaudeCodeOptionsPage));
        });
    }

    private void RemoveContextButton_Click(object sender, RoutedEventArgs e)
    {
        _pendingContext = null;
        HideContextBar();
    }

    /// <summary>
    /// Shows context info bar with file information
    /// </summary>
    public void ShowContextBar(EditorContext context)
    {
        _pendingContext = context;
        ContextFileName.Text = System.IO.Path.GetFileName(context.ActiveFilePath ?? "Current file");
        if (!string.IsNullOrEmpty(context.SelectedText))
        {
            var lines = context.SelectedText.Split('\n').Length;
            ContextFileName.Text += $" ({lines} lines selected)";
        }
        ContextBar.Visibility = Visibility.Visible;
    }

    private void HideContextBar()
    {
        ContextBar.Visibility = Visibility.Collapsed;
    }
}
