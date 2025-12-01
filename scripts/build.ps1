# Claude Code for Visual Studio - Build Script
# Run from the solution root directory

param(
    [switch]$Debug,
    [switch]$Release,
    [switch]$Clean,
    [switch]$Package,
    [switch]$Test,
    [switch]$Fix  # Attempt to auto-fix common issues
)

$ErrorActionPreference = "Stop"
$SolutionRoot = Split-Path -Parent $PSScriptRoot
$SolutionFile = Join-Path $SolutionRoot "ClaudeCodeVisualStudio.sln"
$ProjectFile = Join-Path $SolutionRoot "src\ClaudeCodeVisualStudio.csproj"

# Colors for output
function Write-Info { Write-Host "[INFO] $args" -ForegroundColor Cyan }
function Write-Success { Write-Host "[OK] $args" -ForegroundColor Green }
function Write-Warn { Write-Host "[WARN] $args" -ForegroundColor Yellow }
function Write-Err { Write-Host "[ERROR] $args" -ForegroundColor Red }

# Banner
Write-Host ""
Write-Host "========================================" -ForegroundColor Magenta
Write-Host "  Claude Code for Visual Studio Build  " -ForegroundColor Magenta
Write-Host "========================================" -ForegroundColor Magenta
Write-Host ""

# Check prerequisites
function Test-Prerequisites {
    Write-Info "Checking prerequisites..."

    # Check for Visual Studio 2022
    $vsWhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
    if (-not (Test-Path $vsWhere)) {
        Write-Err "Visual Studio Installer not found. Please install Visual Studio 2022."
        return $false
    }

    $vsPath = & $vsWhere -version "[17.0,18.0)" -property installationPath -latest
    if (-not $vsPath) {
        Write-Err "Visual Studio 2022 not found."
        return $false
    }
    Write-Success "Visual Studio 2022 found at: $vsPath"

    # Check for VS SDK workload
    $vsixCompiler = Join-Path $vsPath "MSBuild\Microsoft\VisualStudio\v17.0\VSSDK\Microsoft.VsSDK.targets"
    if (-not (Test-Path $vsixCompiler)) {
        Write-Err "Visual Studio SDK not found. Please install the 'Visual Studio extension development' workload."
        Write-Info "Run: Visual Studio Installer > Modify > Workloads > Visual Studio extension development"
        return $false
    }
    Write-Success "Visual Studio SDK found"

    # Check for .NET Framework 4.8
    $dotnet48 = Test-Path "HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full"
    if (-not $dotnet48) {
        Write-Err ".NET Framework 4.8 not found."
        return $false
    }
    Write-Success ".NET Framework 4.8 found"

    # Check for solution file
    if (-not (Test-Path $SolutionFile)) {
        Write-Err "Solution file not found: $SolutionFile"
        return $false
    }
    Write-Success "Solution file found"

    return $true
}

# Check and create missing assets
function Test-Assets {
    Write-Info "Checking assets..."

    $assetsDir = Join-Path $SolutionRoot "assets"
    $iconPath = Join-Path $assetsDir "icon.png"
    $previewPath = Join-Path $assetsDir "preview.png"

    if (-not (Test-Path $assetsDir)) {
        New-Item -ItemType Directory -Path $assetsDir -Force | Out-Null
    }

    $missingAssets = @()
    if (-not (Test-Path $iconPath)) { $missingAssets += "icon.png (32x32)" }
    if (-not (Test-Path $previewPath)) { $missingAssets += "preview.png (200x200)" }

    if ($missingAssets.Count -gt 0) {
        Write-Warn "Missing asset files in /assets/:"
        $missingAssets | ForEach-Object { Write-Warn "  - $_" }

        if ($Fix) {
            Write-Info "Creating placeholder assets..."
            # Create simple placeholder PNGs using .NET
            Add-Type -AssemblyName System.Drawing

            # Create icon.png (32x32)
            $icon = New-Object System.Drawing.Bitmap(32, 32)
            $g = [System.Drawing.Graphics]::FromImage($icon)
            $g.Clear([System.Drawing.Color]::FromArgb(217, 119, 87))  # Claude orange
            $g.Dispose()
            $icon.Save($iconPath, [System.Drawing.Imaging.ImageFormat]::Png)
            $icon.Dispose()
            Write-Success "Created placeholder icon.png"

            # Create preview.png (200x200)
            $preview = New-Object System.Drawing.Bitmap(200, 200)
            $g = [System.Drawing.Graphics]::FromImage($preview)
            $g.Clear([System.Drawing.Color]::FromArgb(245, 242, 237))  # Claude cream
            $brush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(217, 119, 87))
            $g.FillEllipse($brush, 50, 50, 100, 100)
            $brush.Dispose()
            $g.Dispose()
            $preview.Save($previewPath, [System.Drawing.Imaging.ImageFormat]::Png)
            $preview.Dispose()
            Write-Success "Created placeholder preview.png"
        }
        else {
            Write-Info "Run with -Fix to create placeholder assets"
            return $false
        }
    }
    else {
        Write-Success "All assets present"
    }

    return $true
}

# Restore NuGet packages
function Restore-Packages {
    Write-Info "Restoring NuGet packages..."

    $nuget = "nuget.exe"
    if (-not (Get-Command $nuget -ErrorAction SilentlyContinue)) {
        # Download nuget.exe if not found
        $nugetPath = Join-Path $SolutionRoot "tools\nuget.exe"
        if (-not (Test-Path $nugetPath)) {
            Write-Info "Downloading NuGet..."
            New-Item -ItemType Directory -Path (Join-Path $SolutionRoot "tools") -Force | Out-Null
            Invoke-WebRequest -Uri "https://dist.nuget.org/win-x86-commandline/latest/nuget.exe" -OutFile $nugetPath
        }
        $nuget = $nugetPath
    }

    & $nuget restore $SolutionFile
    if ($LASTEXITCODE -ne 0) {
        Write-Err "NuGet restore failed"
        return $false
    }

    Write-Success "Packages restored"
    return $true
}

# Build the solution
function Build-Solution {
    param([string]$Configuration = "Debug")

    Write-Info "Building solution ($Configuration)..."

    $msbuild = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" `
        -version "[17.0,18.0)" -requires Microsoft.Component.MSBuild -find "MSBuild\**\Bin\MSBuild.exe" -latest

    if (-not $msbuild) {
        Write-Err "MSBuild not found"
        return $false
    }

    & $msbuild $SolutionFile /p:Configuration=$Configuration /p:Platform="Any CPU" /v:minimal /m

    if ($LASTEXITCODE -ne 0) {
        Write-Err "Build failed"
        return $false
    }

    Write-Success "Build succeeded"
    return $true
}

# Clean build artifacts
function Clean-Build {
    Write-Info "Cleaning build artifacts..."

    $foldersToClean = @("bin", "obj", ".vs")
    foreach ($folder in $foldersToClean) {
        $path = Join-Path $SolutionRoot "src\$folder"
        if (Test-Path $path) {
            Remove-Item -Path $path -Recurse -Force
            Write-Info "  Removed $folder"
        }
    }

    Write-Success "Clean complete"
}

# Package VSIX
function New-Package {
    Write-Info "Packaging VSIX..."

    $vsixPath = Join-Path $SolutionRoot "src\bin\Release\ClaudeCodeVisualStudio.vsix"
    $outputPath = Join-Path $SolutionRoot "output"

    if (-not (Test-Path $vsixPath)) {
        Write-Err "VSIX not found. Run a Release build first."
        return $false
    }

    New-Item -ItemType Directory -Path $outputPath -Force | Out-Null
    Copy-Item $vsixPath $outputPath

    Write-Success "VSIX packaged to: $outputPath\ClaudeCodeVisualStudio.vsix"
    return $true
}

# Main execution
Write-Info "Starting build process..."

if (-not (Test-Prerequisites)) {
    Write-Err "Prerequisites check failed. See errors above."
    exit 1
}

if (-not (Test-Assets)) {
    if (-not $Fix) {
        Write-Err "Assets check failed. Run with -Fix to create placeholders."
        exit 1
    }
}

if ($Clean) {
    Clean-Build
}

if (-not (Restore-Packages)) {
    Write-Err "Package restore failed."
    exit 1
}

$config = if ($Release) { "Release" } else { "Debug" }
if (-not (Build-Solution -Configuration $config)) {
    Write-Err "Build failed. See errors above."
    Write-Info ""
    Write-Info "Common fixes:"
    Write-Info "  1. Missing using statements - check TROUBLESHOOTING.md"
    Write-Info "  2. SDK version mismatch - update NuGet packages"
    Write-Info "  3. XAML errors - check resource dictionary merges"
    exit 1
}

if ($Package -and $Release) {
    if (-not (New-Package)) {
        Write-Err "Packaging failed."
        exit 1
    }
}

Write-Host ""
Write-Success "Build completed successfully!"
Write-Host ""

if ($Debug) {
    Write-Info "To debug: Press F5 in Visual Studio to launch experimental instance"
}
if ($Release) {
    Write-Info "VSIX location: src\bin\Release\ClaudeCodeVisualStudio.vsix"
}
