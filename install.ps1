$ErrorActionPreference = "Stop"

Write-Host "============================================================" -ForegroundColor Cyan
Write-Host "    Installing ASP.NET Core AI Tutor MCP Server (.NET 10)"   -ForegroundColor Cyan
Write-Host "============================================================" -ForegroundColor Cyan

$dotnetToolsDir = Join-Path $HOME ".dotnet\tools"
if ((Test-Path $dotnetToolsDir) -and ($env:PATH -notlike "*$dotnetToolsDir*")) {
    $env:PATH += ";$dotnetToolsDir"
}

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Write-Error "Error: .NET SDK is not installed or not in PATH. Please download and install .NET 9 or 10 from https://dot.net"
    exit 1
}

$dotnetVer = dotnet --version
Write-Host "Found .NET SDK: $dotnetVer" -ForegroundColor Green

Write-Host "Installing / Updating AspNetCoreAiTutor global tool..." -ForegroundColor Yellow
try {
    dotnet tool update -g AspNetCoreAiTutor
} catch {
    dotnet tool install -g AspNetCoreAiTutor
}

$globalTool = Join-Path $HOME ".dotnet\tools\aspnetcore-ai-tutor.exe"
if (-not (Test-Path $globalTool)) {
    $globalTool = "aspnetcore-ai-tutor"
}

Write-Host "`nConfiguring IDE in current directory..." -ForegroundColor Yellow
& $globalTool init $args

Write-Host "`n============================================================" -ForegroundColor Cyan
Write-Host "Installation complete! Open Rider, Cursor, or VS Code."       -ForegroundColor Green
Write-Host "============================================================" -ForegroundColor Cyan
