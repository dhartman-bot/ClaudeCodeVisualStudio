# Troubleshooting Guide

## Build Errors

### Error: "The type or namespace 'Community' could not be found"

**Fix**: NuGet packages not restored properly.

```powershell
# Run from solution root
nuget restore ClaudeCodeVisualStudio.sln
# Or in Visual Studio: Right-click solution > Restore NuGet Packages
```

---

### Error: "Cannot find type 'FrameworkElement'"

**Fix**: Missing WPF reference or using statement.

Add to `ChatToolWindow.cs`:
```csharp
using System.Windows;
```

---

### Error: "'DialogPage' does not contain a definition for 'Category'"

**Fix**: Missing attributes namespace.

Add to `ClaudeCodePackage.cs`:
```csharp
using System.ComponentModel;
```

---

### Error: "The name 'VS' does not exist in the current context"

**Fix**: Missing Community Toolkit using.

Add:
```csharp
using Community.VisualStudio.Toolkit;
```

---

### Error: "Cannot convert lambda expression to type 'Span'"

**Fix**: LINQ extension methods not available.

Add to any file using LINQ:
```csharp
using System.Linq;
```

---

### Error: "Bitmap cannot be found in namespace"

**Fix**: The VSCT bitmap reference needs actual image files.

1. Create placeholder images in `/assets/`:
   - `icon.png` (32x32 pixels)

2. Or run:
```powershell
.\scripts\build.ps1 -Fix
```

---

### Error: "The type 'Task' exists in both 'mscorlib' and 'System.Threading.Tasks'"

**Fix**: Ambiguous reference. Be explicit:

```csharp
using Task = System.Threading.Tasks.Task;
```

Or use fully qualified name:
```csharp
public async System.Threading.Tasks.Task<bool> MyMethodAsync()
```

---

### Error: VSCT compilation failed

**Fix**: Command table XML syntax error.

1. Check GUIDs match between `.vsct` and `PackageGuids` class
2. Ensure all IDSymbol values are unique
3. Validate XML structure

---

### Error: "Package did not load correctly"

**Fix**: Multiple possible causes.

1. Check Output window > General for detailed error
2. Clear experimental instance:
```powershell
# Reset experimental instance
& "${env:LOCALAPPDATA}\Microsoft\VisualStudio\17.0_*Exp\Extensions" | Remove-Item -Recurse -Force
```

3. Check `source.extension.vsixmanifest` for valid GUIDs

---

## Runtime Errors

### Claude Code CLI not found

**Symptoms**: Warning message on startup.

**Fix**:
1. Install Claude Code CLI:
```bash
npm install -g @anthropic-ai/claude-code
```

2. Verify installation:
```bash
claude --version
```

3. If installed but not found, set path manually:
   - Tools > Options > Claude Code > CLI Path
   - Enter full path: `C:\Users\{you}\AppData\Roaming\npm\claude.cmd`

---

### "Not authenticated" error

**Fix**:
```bash
claude auth login
```

Follow the browser prompts to authenticate.

---

### Chat window doesn't open

**Fix**:
1. Check View > Other Windows > Claude Code
2. Reset window layout: Window > Reset Window Layout
3. Check for exceptions in Output window

---

### Responses are empty or truncated

**Fix**:
1. Check Output window > Claude Code for errors
2. Verify CLI is responding:
```bash
echo "Hello" | claude --print
```

3. Check network connectivity

---

## Development Issues

### Experimental instance won't start

**Fix**:
```powershell
# Kill any hung devenv processes
Get-Process devenv | Stop-Process -Force

# Clear experimental instance
$expPath = "${env:LOCALAPPDATA}\Microsoft\VisualStudio\17.0_*Exp"
Remove-Item -Path $expPath -Recurse -Force -ErrorAction SilentlyContinue

# Restart Visual Studio and try again
```

---

### Changes not appearing after rebuild

**Fix**: Extension cached in experimental instance.

1. Uninstall extension from experimental instance:
   - Extensions > Manage Extensions > Installed
   - Find "Claude Code" > Uninstall
2. Close experimental instance
3. Rebuild and launch again

---

### Breakpoints not hitting

**Fix**:
1. Ensure Debug configuration is selected
2. Clean and rebuild
3. Check that symbols are loading:
   - Debug > Windows > Modules
   - Find ClaudeCodeVisualStudio.dll
   - Should show "Symbols loaded"

---

## Package/Publishing Issues

### VSIX won't install

**Fix**:
1. Check Visual Studio version compatibility in manifest
2. Ensure all prerequisites are met
3. Check Windows Event Viewer for detailed errors

---

### Extension not appearing in Marketplace

**Fix**:
1. Verify `source.extension.vsixmanifest` has all required fields
2. Check icon and preview images are valid PNGs
3. Ensure description is not empty

---

## Quick Fixes Script

Run this PowerShell script to apply common fixes:

```powershell
# quick-fix.ps1
$srcPath = ".\src"

# Add missing usings to all .cs files
$usings = @(
    "using System;",
    "using System.Linq;",
    "using System.Threading.Tasks;",
    "using System.ComponentModel;"
)

Get-ChildItem -Path $srcPath -Filter "*.cs" -Recurse | ForEach-Object {
    $content = Get-Content $_.FullName -Raw
    $modified = $false

    foreach ($using in $usings) {
        if ($content -notmatch [regex]::Escape($using)) {
            $content = $using + "`n" + $content
            $modified = $true
        }
    }

    if ($modified) {
        Set-Content -Path $_.FullName -Value $content
        Write-Host "Fixed: $($_.Name)"
    }
}
```

---

## Getting Help

1. **Check Output Window**: View > Output > Show output from: General
2. **Enable Diagnostic Logging**: Tools > Options > Environment > Diagnostic
3. **VS SDK Docs**: https://learn.microsoft.com/en-us/visualstudio/extensibility/
4. **Report Issues**: https://github.com/anthropics/claude-code-visual-studio/issues
