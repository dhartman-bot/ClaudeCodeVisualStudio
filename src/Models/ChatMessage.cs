using System;

namespace ClaudeCodeVisualStudio.Models;

/// <summary>
/// Represents a message in the chat conversation
/// </summary>
public class ChatMessage
{
    /// <summary>
    /// Unique identifier for the message
    /// </summary>
    public string Id { get; set; } = Guid.NewGuid().ToString();

    /// <summary>
    /// Role of the message sender
    /// </summary>
    public MessageRole Role { get; set; }

    /// <summary>
    /// Content of the message (may contain markdown)
    /// </summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// Timestamp when the message was created
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.Now;

    /// <summary>
    /// Whether this message is still being streamed
    /// </summary>
    public bool IsStreaming { get; set; }

    /// <summary>
    /// Context that was included with this message (for user messages)
    /// </summary>
    public EditorContext? Context { get; set; }

    /// <summary>
    /// Error message if the request failed
    /// </summary>
    public string? Error { get; set; }

    /// <summary>
    /// Creates a new user message
    /// </summary>
    public static ChatMessage User(string content, EditorContext? context = null)
    {
        return new ChatMessage
        {
            Role = MessageRole.User,
            Content = content,
            Context = context
        };
    }

    /// <summary>
    /// Creates a new assistant message
    /// </summary>
    public static ChatMessage Assistant(string content = "", bool isStreaming = false)
    {
        return new ChatMessage
        {
            Role = MessageRole.Assistant,
            Content = content,
            IsStreaming = isStreaming
        };
    }

    /// <summary>
    /// Creates a new system message
    /// </summary>
    public static ChatMessage System(string content)
    {
        return new ChatMessage
        {
            Role = MessageRole.System,
            Content = content
        };
    }

    /// <summary>
    /// Creates an error message
    /// </summary>
    public static ChatMessage ErrorMessage(string error)
    {
        return new ChatMessage
        {
            Role = MessageRole.Assistant,
            Content = string.Empty,
            Error = error
        };
    }
}

/// <summary>
/// Message sender roles
/// </summary>
public enum MessageRole
{
    User,
    Assistant,
    System
}
