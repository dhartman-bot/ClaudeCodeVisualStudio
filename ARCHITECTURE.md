# Claude Code for Visual Studio - Architecture

## Overview

A Visual Studio 2022 extension that integrates Claude Code directly into the IDE, providing AI-powered coding assistance for .NET developers.

---

## Architecture Diagram

```
┌─────────────────────────────────────────────────────────────────┐
│                     Visual Studio 2022                          │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  ┌─────────────────┐    ┌─────────────────┐    ┌─────────────┐ │
│  │   Tool Window   │    │  Editor Margin  │    │  Commands   │ │
│  │   (Chat UI)     │    │  (Inline Hints) │    │  (Menu/KB)  │ │
│  └────────┬────────┘    └────────┬────────┘    └──────┬──────┘ │
│           │                      │                     │        │
│           └──────────────────────┼─────────────────────┘        │
│                                  │                              │
│                    ┌─────────────▼─────────────┐                │
│                    │    ClaudeCodeService      │                │
│                    │    (Core Integration)     │                │
│                    └─────────────┬─────────────┘                │
│                                  │                              │
├──────────────────────────────────┼──────────────────────────────┤
│                                  │                              │
│                    ┌─────────────▼─────────────┐                │
│                    │   Claude Code CLI         │                │
│                    │   (subprocess)            │                │
│                    └─────────────┬─────────────┘                │
│                                  │                              │
└──────────────────────────────────┼──────────────────────────────┘
                                   │
                     ┌─────────────▼─────────────┐
                     │   Anthropic API           │
                     │   (via Claude Code)       │
                     └───────────────────────────┘
```

---

## Core Components

### 1. ClaudeCodePackage (Entry Point)
- **File**: `ClaudeCodePackage.cs`
- **Purpose**: VSIX package initialization, command registration
- **Responsibilities**:
  - Register tool windows
  - Initialize services
  - Set up keyboard shortcuts
  - Handle extension lifecycle

### 2. ClaudeCodeService (Core Logic)
- **File**: `Services/ClaudeCodeService.cs`
- **Purpose**: Bridge between VS and Claude Code CLI
- **Responsibilities**:
  - Spawn and manage Claude Code CLI process
  - Send prompts with context
  - Stream responses back to UI
  - Handle authentication state
  - Manage conversation history

### 3. ChatToolWindow (Primary UI)
- **Files**: `ToolWindows/ChatToolWindow.cs`, `ChatToolWindowControl.xaml`
- **Purpose**: Main chat interface
- **Features**:
  - Message input with markdown support
  - Response streaming display
  - File context chips
  - Conversation history
  - Settings access

### 4. EditorContextProvider
- **File**: `Services/EditorContextProvider.cs`
- **Purpose**: Gather context from active editor
- **Provides**:
  - Current file path and content
  - Selected text
  - Cursor position
  - Solution/project structure
  - Open files list
  - Error list items

### 5. Commands
- **Files**: `Commands/*.cs`
- **Available Commands**:
  - `OpenChatCommand` - Open/focus chat window
  - `AskAboutSelectionCommand` - Send selection to Claude
  - `ExplainCodeCommand` - Explain selected code
  - `FixErrorCommand` - Fix error at cursor
  - `GenerateTestCommand` - Generate unit tests

---

## Data Flow

### User Prompt Flow
```
1. User types in ChatToolWindow
2. EditorContextProvider gathers current context
3. ClaudeCodeService builds prompt with context
4. CLI subprocess receives prompt via stdin
5. Response streams back via stdout
6. ChatToolWindow renders markdown response
7. Code suggestions can be applied to editor
```

### Context Injection
```csharp
{
  "prompt": "user's question",
  "context": {
    "activeFile": {
      "path": "src/MyClass.cs",
      "content": "...",
      "language": "csharp"
    },
    "selection": {
      "text": "selected code",
      "startLine": 10,
      "endLine": 15
    },
    "solution": {
      "name": "MyProject",
      "projects": ["MyProject.Core", "MyProject.Tests"]
    },
    "errors": [
      {"file": "MyClass.cs", "line": 42, "message": "CS0103: ..."}
    ]
  }
}
```

---

## Technology Stack

| Component | Technology |
|-----------|------------|
| Extension Framework | Visual Studio SDK 2022 (17.0+) |
| UI Framework | WPF with XAML |
| Language | C# 11 / .NET 4.8 (VS requirement) |
| Markdown Rendering | Markdig + custom WPF renderer |
| CLI Communication | System.Diagnostics.Process (stdin/stdout) |
| Settings Storage | VS Settings Store |
| Async Patterns | async/await with JoinableTaskFactory |

---

## Project Structure

```
ClaudeCodeVisualStudio/
├── ClaudeCodeVisualStudio.sln
├── src/
│   ├── ClaudeCodePackage.cs          # Extension entry point
│   ├── ClaudeCodePackage.vsct        # Command definitions
│   ├── source.extension.vsixmanifest # VSIX metadata
│   │
│   ├── Commands/
│   │   ├── OpenChatCommand.cs
│   │   ├── AskAboutSelectionCommand.cs
│   │   ├── ExplainCodeCommand.cs
│   │   └── CommandBase.cs
│   │
│   ├── Services/
│   │   ├── ClaudeCodeService.cs      # CLI wrapper
│   │   ├── EditorContextProvider.cs  # Context extraction
│   │   ├── ConversationManager.cs    # History management
│   │   └── SettingsService.cs        # User preferences
│   │
│   ├── ToolWindows/
│   │   ├── ChatToolWindow.cs
│   │   ├── ChatToolWindowControl.xaml
│   │   ├── ChatToolWindowControl.xaml.cs
│   │   └── MessageTemplates.xaml     # UI templates
│   │
│   ├── Models/
│   │   ├── ChatMessage.cs
│   │   ├── EditorContext.cs
│   │   ├── ClaudeResponse.cs
│   │   └── ConversationState.cs
│   │
│   └── Utils/
│       ├── MarkdownRenderer.cs
│       ├── CodeHighlighter.cs
│       └── ProcessHelper.cs
│
├── tests/
│   └── ClaudeCodeVisualStudio.Tests/
│
├── assets/
│   ├── logo.png
│   ├── icon.ico
│   └── preview.png
│
├── ARCHITECTURE.md
├── README.md
└── CHANGELOG.md
```

---

## Key Integration Points

### 1. Solution Explorer Integration
- Right-click context menu on files/folders
- "Ask Claude about this file"
- "Generate tests for this class"

### 2. Editor Integration
- Right-click context menu on selection
- Lightbulb actions for errors
- Inline diff view for suggested changes

### 3. Error List Integration
- Click error → "Fix with Claude"
- Batch fix multiple errors

### 4. Output Window
- Claude Code output pane for logs/debugging

---

## Authentication Flow

```
1. Extension checks for Claude Code CLI installation
2. If not found → prompt to install
3. If found → check auth status via `claude auth status`
4. If not authenticated → open browser for OAuth
5. Store auth state in secure credential store
6. Periodically validate token
```

---

## Settings

| Setting | Type | Default | Description |
|---------|------|---------|-------------|
| `ClaudeCode.CliPath` | string | auto-detect | Path to claude CLI |
| `ClaudeCode.Model` | enum | sonnet | Default model to use |
| `ClaudeCode.AutoContext` | bool | true | Auto-include file context |
| `ClaudeCode.MaxContextLines` | int | 500 | Max lines to include |
| `ClaudeCode.StreamResponses` | bool | true | Stream vs wait for complete |
| `ClaudeCode.Theme` | enum | auto | Light/Dark/Auto |

---

## Performance Considerations

1. **Lazy Loading**: Don't initialize CLI until first use
2. **Context Caching**: Cache solution structure, refresh on changes
3. **Streaming**: Always stream responses for responsiveness
4. **Background Threads**: Use JoinableTaskFactory for async operations
5. **Memory**: Limit conversation history to prevent bloat

---

## Security

1. **No API Keys in Extension**: Uses Claude Code CLI auth
2. **Credential Storage**: Leverages VS credential manager
3. **File Access**: Only reads files user explicitly includes
4. **Network**: All traffic goes through Claude Code CLI

---

## Future Enhancements

### Phase 2
- [ ] Inline code completions (like Copilot)
- [ ] Multi-file refactoring preview
- [ ] Git integration (commit messages, PR descriptions)

### Phase 3
- [ ] Custom MCP server support
- [ ] Team sharing of prompts/templates
- [ ] Enterprise proxy configuration

---

## Development Setup

```bash
# Prerequisites
- Visual Studio 2022 17.8+
- Visual Studio SDK workload installed
- Claude Code CLI installed and authenticated

# Build
dotnet build ClaudeCodeVisualStudio.sln

# Debug
# Press F5 in VS - launches experimental instance

# Package
msbuild /t:Package
# Creates .vsix in bin/Release/
```

---

## References

- [Visual Studio Extensibility Docs](https://learn.microsoft.com/en-us/visualstudio/extensibility/)
- [VSIX Manifest Schema](https://learn.microsoft.com/en-us/visualstudio/extensibility/vsix-manifest-designer)
- [Claude Code CLI Documentation](https://docs.anthropic.com/claude-code)
- [VS SDK Samples](https://github.com/microsoft/VSSDK-Extensibility-Samples)
