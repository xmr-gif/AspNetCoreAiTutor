#!/usr/bin/env bash
set -e

echo "============================================================"
echo "    Installing ASP.NET Core AI Tutor MCP Server (.NET 10)"
echo "============================================================"

# Ensure ~/.dotnet/tools is in PATH for this session
if [ -d "$HOME/.dotnet/tools" ] && [[ ":$PATH:" != *":$HOME/.dotnet/tools:"* ]]; then
    export PATH="$PATH:$HOME/.dotnet/tools"
fi

# Check dotnet installation
if ! command -v dotnet >/dev/null 2>&1; then
    echo "Error: .NET SDK is not installed or not in PATH."
    echo "Please download and install .NET 9 or 10 from: https://dot.net"
    exit 1
fi

DOTNET_VERSION=$(dotnet --version)
echo "Found .NET SDK: $DOTNET_VERSION"

echo "Installing / Updating AspNetCoreAiTutor global tool..."
dotnet tool update -g AspNetCoreAiTutor 2>/dev/null || dotnet tool install -g AspNetCoreAiTutor

# Resolve tool path
TOOL_PATH="$HOME/.dotnet/tools/aspnetcore-ai-tutor"
if [ ! -f "$TOOL_PATH" ]; then
    TOOL_PATH="aspnetcore-ai-tutor"
fi

echo ""
echo "Configuring IDE in current directory..."
"$TOOL_PATH" init "$@"

echo ""
echo "============================================================"
echo "Installation complete!"
echo "Open JetBrains Rider, Cursor, or VS Code to begin learning."
echo "============================================================"
