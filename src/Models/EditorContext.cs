using System.Collections.Generic;

namespace ClaudeCodeVisualStudio.Models;

/// <summary>
/// Represents the current state of the Visual Studio editor
/// Used to provide context to Claude for better responses
/// </summary>
public class EditorContext
{
    /// <summary>
    /// Path to the currently active file
    /// </summary>
    public string? ActiveFilePath { get; set; }

    /// <summary>
    /// Full content of the current file
    /// </summary>
    public string? FileContent { get; set; }

    /// <summary>
    /// Currently selected text (if any)
    /// </summary>
    public string? SelectedText { get; set; }

    /// <summary>
    /// Programming language of the current file
    /// </summary>
    public string? Language { get; set; }

    /// <summary>
    /// Current cursor line (1-based)
    /// </summary>
    public int CursorLine { get; set; }

    /// <summary>
    /// Current cursor column (1-based)
    /// </summary>
    public int CursorColumn { get; set; }

    /// <summary>
    /// Start line of selection (1-based)
    /// </summary>
    public int SelectionStartLine { get; set; }

    /// <summary>
    /// End line of selection (1-based)
    /// </summary>
    public int SelectionEndLine { get; set; }

    /// <summary>
    /// List of errors in the current file
    /// </summary>
    public List<EditorError>? Errors { get; set; }

    /// <summary>
    /// Solution-level context
    /// </summary>
    public SolutionContext? Solution { get; set; }

    /// <summary>
    /// List of currently open files
    /// </summary>
    public List<string>? OpenFiles { get; set; }
}

/// <summary>
/// Represents an error or warning in the editor
/// </summary>
public class EditorError
{
    /// <summary>
    /// File containing the error
    /// </summary>
    public string? File { get; set; }

    /// <summary>
    /// Line number of the error
    /// </summary>
    public int Line { get; set; }

    /// <summary>
    /// Column number of the error
    /// </summary>
    public int Column { get; set; }

    /// <summary>
    /// Error code (e.g., CS0103)
    /// </summary>
    public string? Code { get; set; }

    /// <summary>
    /// Error message
    /// </summary>
    public string? Message { get; set; }

    /// <summary>
    /// Severity level
    /// </summary>
    public ErrorSeverity Severity { get; set; }
}

/// <summary>
/// Error severity levels
/// </summary>
public enum ErrorSeverity
{
    Error,
    Warning,
    Info,
    Hint
}

/// <summary>
/// Represents solution-level context
/// </summary>
public class SolutionContext
{
    /// <summary>
    /// Solution name
    /// </summary>
    public string? Name { get; set; }

    /// <summary>
    /// Full path to the solution file
    /// </summary>
    public string? Path { get; set; }

    /// <summary>
    /// List of project names in the solution
    /// </summary>
    public List<string>? Projects { get; set; }

    /// <summary>
    /// Target framework(s) of the solution
    /// </summary>
    public List<string>? TargetFrameworks { get; set; }
}
