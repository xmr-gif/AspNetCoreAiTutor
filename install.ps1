$ErrorActionPreference = "Stop"

Write-Host "============================================================" -ForegroundColor Cyan
Write-Host "    Installing ASP.NET Core AI Tutor MCP Server (.NET 10)"   -ForegroundColor Cyan
Write-Host "============================================================" -ForegroundColor Cyan

$dotnetToolsDir = Join-Path $HOME ".dotnet\tools"
if ((Test-Path $dotnetToolsDir) -and ($env:PATH -notlike "*$dotnetToolsDir*")) {
    $env:PATH += ";$dotnetToolsDir"
}

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Write-Error "Error: .NET SDK is not installed or not in PATH. Install .NET 10 SDK from https://dot.net"
    exit 1
}

$dotnetVer = (& dotnet --version).Trim()
$majorVer = [int]($dotnetVer.Split('.')[0])
Write-Host "Found .NET SDK: $dotnetVer" -ForegroundColor Green

if ($majorVer -lt 9) {
    Write-Error "Error: .NET 9 or .NET 10 SDK is required (found $dotnetVer). Download from https://dot.net"
    exit 1
}

Write-Host "Installing / Updating AspNetCoreAiTutor global tool..." -ForegroundColor Yellow
$existingTool = (& dotnet tool list -g | Select-String -Pattern "aspnetcoreaitutor")
if ($existingTool) {
    & dotnet tool update -g AspNetCoreAiTutor
} else {
    & dotnet tool install -g AspNetCoreAiTutor
}

if ($LASTEXITCODE -ne 0) {
    Write-Error "Error: Failed to install or update AspNetCoreAiTutor global tool."
    exit $LASTEXITCODE
}

$globalTool = Join-Path $HOME ".dotnet\tools\aspnetcore-ai-tutor.exe"
if (-not (Test-Path $globalTool)) {
    $globalTool = "aspnetcore-ai-tutor"
}

Write-Host "`nConfiguring IDE in current directory..." -ForegroundColor Yellow
& $globalTool init @args
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

Write-Host "`n============================================================" -ForegroundColor Cyan
Write-Host "Installation complete! Open Rider, Visual Studio, Cursor, or VS Code." -ForegroundColor Green
Write-Host "============================================================" -ForegroundColor Cyan
