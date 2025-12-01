# Quick Fix Script for Common Compilation Errors
# Run this before building if you encounter errors

$ErrorActionPreference = "Continue"
$SolutionRoot = Split-Path -Parent $PSScriptRoot
$SrcPath = Join-Path $SolutionRoot "src"

Write-Host "Claude Code VS Extension - Quick Fix Script" -ForegroundColor Cyan
Write-Host "============================================" -ForegroundColor Cyan
Write-Host ""

# Fix 1: Add missing using statements
Write-Host "[1/5] Adding missing using statements..." -ForegroundColor Yellow

$requiredUsings = @{
    "ClaudeCodePackage.cs" = @(
        "using System;",
        "using System.ComponentModel;",
        "using System.Runtime.InteropServices;",
        "using System.Threading;",
        "using System.Threading.Tasks;",
        "using Community.VisualStudio.Toolkit;",
        "using Microsoft.VisualStudio;",
        "using Microsoft.VisualStudio.Shell;",
        "using Microsoft.VisualStudio.Shell.Interop;"
    )
    "ClaudeCodeService.cs" = @(
        "using System;",
        "using System.Diagnostics;",
        "using System.IO;",
        "using System.Linq;",
        "using System.Text;",
        "using System.Threading;",
        "using System.Threading.Tasks;",
        "using Newtonsoft.Json;",
        "using Newtonsoft.Json.Linq;"
    )
    "EditorContextProvider.cs" = @(
        "using System;",
        "using System.Collections.Generic;",
        "using System.IO;",
        "using System.Linq;",
        "using System.Threading.Tasks;",
        "using Community.VisualStudio.Toolkit;",
        "using Microsoft.VisualStudio.Shell;",
        "using Microsoft.VisualStudio.Text;",
        "using Microsoft.VisualStudio.Text.Editor;"
    )
    "ChatToolWindowControl.xaml.cs" = @(
        "using System;",
        "using System.Collections.ObjectModel;",
        "using System.Linq;",
        "using System.Threading;",
        "using System.Threading.Tasks;",
        "using System.Windows;",
        "using System.Windows.Controls;",
        "using System.Windows.Input;",
        "using Microsoft.VisualStudio.Shell;"
    )
    "ChatToolWindow.cs" = @(
        "using System;",
        "using System.Runtime.InteropServices;",
        "using System.Threading;",
        "using System.Threading.Tasks;",
        "using System.Windows;",
        "using Community.VisualStudio.Toolkit;",
        "using Microsoft.VisualStudio.Imaging;",
        "using Microsoft.VisualStudio.Shell;"
    )
}

foreach ($file in $requiredUsings.Keys) {
    $filePath = Get-ChildItem -Path $SrcPath -Filter $file -Recurse | Select-Object -First 1
    if ($filePath) {
        $content = Get-Content $filePath.FullName -Raw
        $usings = $requiredUsings[$file]
        $modified = $false

        foreach ($using in $usings) {
            if ($content -notmatch [regex]::Escape($using)) {
                # Add at the top
                $content = $using + "`r`n" + $content
                $modified = $true
            }
        }

        if ($modified) {
            Set-Content -Path $filePath.FullName -Value $content -NoNewline
            Write-Host "  Fixed: $file" -ForegroundColor Green
        }
    }
}

# Fix 2: Ensure FrameworkElement type is available
Write-Host "[2/5] Fixing ChatToolWindow return type..." -ForegroundColor Yellow

$chatWindowPath = Join-Path $SrcPath "ToolWindows\ChatToolWindow.cs"
if (Test-Path $chatWindowPath) {
    $content = Get-Content $chatWindowPath -Raw

    # Add FrameworkElement alias if needed
    if ($content -notmatch "using FrameworkElement") {
        $content = "using FrameworkElement = System.Windows.FrameworkElement;`r`n" + $content
        Set-Content -Path $chatWindowPath -Value $content -NoNewline
        Write-Host "  Added FrameworkElement alias" -ForegroundColor Green
    }
}

# Fix 3: Create placeholder assets
Write-Host "[3/5] Creating placeholder assets..." -ForegroundColor Yellow

$assetsPath = Join-Path $SolutionRoot "assets"
if (-not (Test-Path $assetsPath)) {
    New-Item -ItemType Directory -Path $assetsPath -Force | Out-Null
}

$iconPath = Join-Path $assetsPath "icon.png"
if (-not (Test-Path $iconPath)) {
    Add-Type -AssemblyName System.Drawing

    # Create 32x32 icon
    $bmp = New-Object System.Drawing.Bitmap(32, 32)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.Clear([System.Drawing.Color]::FromArgb(217, 119, 87))

    # Draw a simple "C" for Claude
    $font = New-Object System.Drawing.Font("Arial", 18, [System.Drawing.FontStyle]::Bold)
    $brush = [System.Drawing.Brushes]::White
    $g.DrawString("C", $font, $brush, 6, 2)

    $font.Dispose()
    $g.Dispose()
    $bmp.Save($iconPath, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()

    Write-Host "  Created icon.png" -ForegroundColor Green
}

$previewPath = Join-Path $assetsPath "preview.png"
if (-not (Test-Path $previewPath)) {
    Add-Type -AssemblyName System.Drawing

    $bmp = New-Object System.Drawing.Bitmap(200, 200)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.Clear([System.Drawing.Color]::FromArgb(245, 242, 237))

    # Draw Claude logo placeholder
    $orangeBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(217, 119, 87))
    $g.FillEllipse($orangeBrush, 60, 40, 80, 80)

    $font = New-Object System.Drawing.Font("Arial", 12)
    $blackBrush = [System.Drawing.Brushes]::Black
    $g.DrawString("Claude Code", $font, $blackBrush, 55, 140)
    $g.DrawString("for Visual Studio", $font, $blackBrush, 45, 160)

    $font.Dispose()
    $orangeBrush.Dispose()
    $g.Dispose()
    $bmp.Save($previewPath, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()

    Write-Host "  Created preview.png" -ForegroundColor Green
}

# Fix 4: Fix XAML resource dictionary merge
Write-Host "[4/5] Fixing XAML resource references..." -ForegroundColor Yellow

$xamlPath = Join-Path $SrcPath "ToolWindows\ChatToolWindowControl.xaml"
if (Test-Path $xamlPath) {
    $content = Get-Content $xamlPath -Raw

    # Check if ResourceDictionary merge is missing
    if ($content -notmatch "ResourceDictionary.MergedDictionaries") {
        # Add merged dictionary reference after UserControl.Resources opening tag
        $replacement = @"
    <UserControl.Resources>
        <ResourceDictionary>
            <ResourceDictionary.MergedDictionaries>
                <ResourceDictionary Source="MessageTemplates.xaml"/>
            </ResourceDictionary.MergedDictionaries>
"@
        $content = $content -replace "<UserControl\.Resources>", $replacement

        # Also need to close the extra ResourceDictionary tag
        $content = $content -replace "</UserControl\.Resources>", "        </ResourceDictionary>`r`n    </UserControl.Resources>"

        Set-Content -Path $xamlPath -Value $content -NoNewline
        Write-Host "  Fixed resource dictionary merge" -ForegroundColor Green
    }
}

# Fix 5: Verify project references
Write-Host "[5/5] Checking project file..." -ForegroundColor Yellow

$csprojPath = Join-Path $SrcPath "ClaudeCodeVisualStudio.csproj"
if (Test-Path $csprojPath) {
    $content = Get-Content $csprojPath -Raw

    # Ensure nullable is handled for older framework
    if ($content -match "<Nullable>enable</Nullable>") {
        # This might cause issues with .NET 4.8, make it a warning instead
        $content = $content -replace "<Nullable>enable</Nullable>", "<Nullable>warnings</Nullable>"
        Set-Content -Path $csprojPath -Value $content -NoNewline
        Write-Host "  Adjusted nullable setting for compatibility" -ForegroundColor Green
    }
}

Write-Host ""
Write-Host "Quick fix complete!" -ForegroundColor Green
Write-Host ""
Write-Host "Next steps:" -ForegroundColor Cyan
Write-Host "  1. Open ClaudeCodeVisualStudio.sln in Visual Studio 2022"
Write-Host "  2. Right-click solution > Restore NuGet Packages"
Write-Host "  3. Build > Build Solution (or press F6)"
Write-Host "  4. If errors remain, check TROUBLESHOOTING.md"
Write-Host ""
