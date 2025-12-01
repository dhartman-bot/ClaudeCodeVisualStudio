# Windows Testing Setup Guide

## Quick Start (5 minutes)

### 1. Clone the Repository
```powershell
git clone https://github.com/dhartman-bot/ClaudeCodeVisualStudio.git
cd ClaudeCodeVisualStudio
```

### 2. Run the Quick Fix Script
```powershell
.\scripts\quick-fix.ps1
```
This creates placeholder icons and fixes common issues.

### 3. Open in Visual Studio 2022
```powershell
start ClaudeCodeVisualStudio.sln
```

### 4. Build and Run
1. Right-click solution → **Restore NuGet Packages**
2. Press **F6** to build
3. Press **F5** to debug (launches experimental VS instance)

---

## Prerequisites

### Required Software

| Software | Version | Download |
|----------|---------|----------|
| Visual Studio 2022 | 17.0+ | [Download](https://visualstudio.microsoft.com/downloads/) |
| VS Extension Development workload | - | Via VS Installer |
| .NET Framework 4.8 | - | Usually pre-installed |
| Claude Code CLI | Latest | `npm install -g @anthropic-ai/claude-code` |

### Installing VS Extension Development Workload

1. Open **Visual Studio Installer**
2. Click **Modify** on Visual Studio 2022
3. Go to **Workloads** tab
4. Check **Visual Studio extension development**
5. Click **Modify** and wait for installation

---

## Step-by-Step Build

### Method 1: Command Line
```powershell
# Navigate to project
cd ClaudeCodeVisualStudio

# Run quick fix first
.\scripts\quick-fix.ps1

# Build
.\build.cmd debug

# Or for release
.\build.cmd release
```

### Method 2: Visual Studio

1. Open `ClaudeCodeVisualStudio.sln`
2. Wait for NuGet restore (check bottom status bar)
3. If restore doesn't start automatically:
   - Right-click solution → Restore NuGet Packages
4. Build → Build Solution (F6)
5. Fix any errors (see TROUBLESHOOTING.md)
6. Debug → Start Debugging (F5)

---

## Testing the Extension

Once the experimental instance launches:

### Test 1: Open Chat Window
1. Press `Ctrl+K, Ctrl+C`
2. Or: Tools → Open Claude Code Chat
3. Chat window should appear

### Test 2: Context Menu
1. Open any code file
2. Select some code
3. Right-click → should see "Ask Claude About Selection"

### Test 3: Send a Message
1. Open chat window
2. Type "Hello, can you help me with C# code?"
3. Press Enter or click Send

**Note**: Claude Code CLI must be installed and authenticated for responses to work.

---

## Installing Claude Code CLI

```powershell
# Install via npm
npm install -g @anthropic-ai/claude-code

# Verify installation
claude --version

# Authenticate
claude auth login
```

Follow the browser prompts to complete authentication.

---

## Common Issues

### "Package did not load correctly"
```powershell
# Reset experimental instance
Remove-Item -Path "$env:LOCALAPPDATA\Microsoft\VisualStudio\17.0_*Exp\Extensions" -Recurse -Force
```

### "The type or namespace could not be found"
```powershell
# Run quick fix and rebuild
.\scripts\quick-fix.ps1
.\build.cmd clean
.\build.cmd debug
```

### NuGet packages won't restore
```powershell
# Clear NuGet cache
nuget locals all -clear

# Restore manually
nuget restore ClaudeCodeVisualStudio.sln
```

---

## Project Files Overview

```
ClaudeCodeVisualStudio/
├── build.cmd                 # Build launcher (run this)
├── scripts/
│   ├── build.ps1            # Full build script
│   └── quick-fix.ps1        # Auto-fix common issues
├── src/
│   ├── ClaudeCodePackage.cs # Extension entry point
│   ├── Commands/            # VS commands
│   ├── Services/            # Claude CLI integration
│   ├── ToolWindows/         # Chat UI (WPF)
│   └── Models/              # Data classes
└── assets/                  # Icons (created by quick-fix)
```

---

## Debugging Tips

### View Extension Logs
1. In experimental VS: View → Output
2. Select "Claude Code" from dropdown
3. See all extension logging

### Check Package Loading
1. In experimental VS: View → Other Windows → Package Manager Console
2. Run: `Get-Package | Where-Object {$_.Id -like "*Claude*"}`

### Enable Diagnostic Mode
1. Tools → Options → Environment → Diagnostics
2. Enable detailed logging
3. Check %TEMP%\VisualStudio for logs

---

## Expected First-Run Experience

1. **Build succeeds** (possibly with warnings)
2. **F5 launches experimental VS instance**
3. **Chat window opens** with Ctrl+K, Ctrl+C
4. **Welcome message appears** in chat
5. **Typing a message** and pressing Enter sends to Claude

If Claude Code CLI is not installed, you'll see a warning but the UI still works.

---

## Need Help?

1. Check `TROUBLESHOOTING.md` for detailed error fixes
2. Review build output for specific errors
3. File issues at: https://github.com/dhartman-bot/ClaudeCodeVisualStudio/issues
