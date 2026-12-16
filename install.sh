#!/usr/bin/env bash
set -euo pipefail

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
    echo "Please download and install .NET 10 SDK from: https://dot.net"
    exit 1
fi

DOTNET_VERSION=$(dotnet --version)
DOTNET_MAJOR=$(echo "$DOTNET_VERSION" | cut -d. -f1)
echo "Found .NET SDK: $DOTNET_VERSION"

if [ "$DOTNET_MAJOR" -lt 9 ] 2>/dev/null; then
    echo "Error: .NET 9 or .NET 10 SDK is required (found $DOTNET_VERSION). Download from https://dot.net"
    exit 1
fi

echo "Installing / Updating AspNetCoreAiTutor global tool..."
if dotnet tool list -g | grep -qi "aspnetcoreaitutor"; then
    dotnet tool update -g AspNetCoreAiTutor
else
    dotnet tool install -g AspNetCoreAiTutor
fi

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
echo "Open Rider, Visual Studio, Cursor, VS Code, or Claude Desktop."
echo "============================================================"
