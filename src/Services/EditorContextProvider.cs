using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using ClaudeCodeVisualStudio.Models;
using Community.VisualStudio.Toolkit;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Editor;

namespace ClaudeCodeVisualStudio.Services;

/// <summary>
/// Provides context from the Visual Studio editor for Claude prompts
/// </summary>
public class EditorContextProvider
{
    /// <summary>
    /// Gets the current editor context including file, selection, and errors
    /// </summary>
    public async Task<EditorContext?> GetCurrentContextAsync()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();

        try
        {
            var docView = await VS.Documents.GetActiveDocumentViewAsync();
            if (docView?.TextView == null)
                return null;

            var context = new EditorContext();

            // Get file info
            var filePath = docView.FilePath;
            if (!string.IsNullOrEmpty(filePath))
            {
                context.ActiveFilePath = filePath;
                context.Language = GetLanguageFromExtension(Path.GetExtension(filePath));
            }

            // Get text content
            var textBuffer = docView.TextView.TextBuffer;
            context.FileContent = textBuffer.CurrentSnapshot.GetText();

            // Get selection if any
            var selection = docView.TextView.Selection;
            if (!selection.IsEmpty)
            {
                var selectedSpans = selection.SelectedSpans;
                if (selectedSpans.Count > 0)
                {
                    var selectedText = string.Join(Environment.NewLine,
                        selectedSpans.Select(span => span.GetText()));
                    context.SelectedText = selectedText;

                    // Get selection position
                    var startLine = textBuffer.CurrentSnapshot.GetLineNumberFromPosition(selectedSpans[0].Start);
                    var endLine = textBuffer.CurrentSnapshot.GetLineNumberFromPosition(selectedSpans[^1].End);
                    context.SelectionStartLine = startLine + 1;
                    context.SelectionEndLine = endLine + 1;
                }
            }

            // Get cursor position
            var caretPosition = docView.TextView.Caret.Position.BufferPosition;
            context.CursorLine = textBuffer.CurrentSnapshot.GetLineNumberFromPosition(caretPosition) + 1;
            context.CursorColumn = caretPosition.Position -
                textBuffer.CurrentSnapshot.GetLineFromPosition(caretPosition).Start.Position + 1;

            // Get errors from error list
            context.Errors = await GetErrorsForFileAsync(filePath);

            // Get solution context
            context.Solution = await GetSolutionContextAsync();

            return context;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Gets the currently selected text, or null if nothing is selected
    /// </summary>
    public async Task<string?> GetSelectedTextAsync()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();

        try
        {
            var docView = await VS.Documents.GetActiveDocumentViewAsync();
            if (docView?.TextView == null)
                return null;

            var selection = docView.TextView.Selection;
            if (selection.IsEmpty)
                return null;

            var selectedSpans = selection.SelectedSpans;
            if (selectedSpans.Count == 0)
                return null;

            return string.Join(Environment.NewLine,
                selectedSpans.Select(span => span.GetText()));
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Gets the current file path
    /// </summary>
    public async Task<string?> GetCurrentFilePathAsync()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();

        try
        {
            var docView = await VS.Documents.GetActiveDocumentViewAsync();
            return docView?.FilePath;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Inserts text at the current cursor position
    /// </summary>
    public async Task InsertTextAsync(string text)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();

        try
        {
            var docView = await VS.Documents.GetActiveDocumentViewAsync();
            if (docView?.TextView == null)
                return;

            var textBuffer = docView.TextView.TextBuffer;
            var caretPosition = docView.TextView.Caret.Position.BufferPosition;

            using var edit = textBuffer.CreateEdit();
            edit.Insert(caretPosition.Position, text);
            edit.Apply();
        }
        catch { }
    }

    /// <summary>
    /// Replaces the current selection with the specified text
    /// </summary>
    public async Task ReplaceSelectionAsync(string text)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();

        try
        {
            var docView = await VS.Documents.GetActiveDocumentViewAsync();
            if (docView?.TextView == null)
                return;

            var textBuffer = docView.TextView.TextBuffer;
            var selection = docView.TextView.Selection;

            if (selection.IsEmpty)
            {
                await InsertTextAsync(text);
                return;
            }

            using var edit = textBuffer.CreateEdit();
            foreach (var span in selection.SelectedSpans)
            {
                edit.Replace(span, text);
            }
            edit.Apply();
        }
        catch { }
    }

    private async Task<List<EditorError>> GetErrorsForFileAsync(string? filePath)
    {
        var errors = new List<EditorError>();

        if (string.IsNullOrEmpty(filePath))
            return errors;

        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();

        try
        {
            var errorList = await VS.Windows.GetErrorListWindowAsync();
            // Note: Full error list integration requires additional VS SDK work
            // This is a simplified version
        }
        catch { }

        return errors;
    }

    private async Task<SolutionContext?> GetSolutionContextAsync()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();

        try
        {
            var solution = await VS.Solutions.GetCurrentSolutionAsync();
            if (solution == null)
                return null;

            var context = new SolutionContext
            {
                Name = Path.GetFileNameWithoutExtension(solution.FullPath),
                Path = solution.FullPath
            };

            // Get projects
            var projects = await VS.Solutions.GetAllProjectsAsync();
            context.Projects = projects
                .Select(p => p.Name ?? "Unknown")
                .Where(n => !string.IsNullOrEmpty(n))
                .ToList();

            return context;
        }
        catch
        {
            return null;
        }
    }

    private string GetLanguageFromExtension(string extension)
    {
        return extension.ToLowerInvariant() switch
        {
            ".cs" => "csharp",
            ".vb" => "vb",
            ".fs" => "fsharp",
            ".cpp" or ".cc" or ".cxx" => "cpp",
            ".c" => "c",
            ".h" or ".hpp" => "cpp",
            ".js" => "javascript",
            ".ts" => "typescript",
            ".jsx" => "jsx",
            ".tsx" => "tsx",
            ".py" => "python",
            ".json" => "json",
            ".xml" => "xml",
            ".xaml" => "xml",
            ".html" or ".htm" => "html",
            ".css" => "css",
            ".scss" or ".sass" => "scss",
            ".sql" => "sql",
            ".md" => "markdown",
            ".yaml" or ".yml" => "yaml",
            ".sh" or ".bash" => "bash",
            ".ps1" => "powershell",
            ".razor" or ".cshtml" => "razor",
            _ => "text"
        };
    }
}
