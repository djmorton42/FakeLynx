#!/bin/bash

# FakeLynx - Run Script
# Builds (if needed) and launches the Avalonia desktop application

set -e

RED='\033[0;31m'
GREEN='\033[0;32m'
BLUE='\033[0;34m'
NC='\033[0m'

print_status() { echo -e "${BLUE}[INFO]${NC} $1"; }
print_success() { echo -e "${GREEN}[SUCCESS]${NC} $1"; }
print_error() { echo -e "${RED}[ERROR]${NC} $1"; }

DESKTOP_PROJECT="src/FakeLynx.Desktop/FakeLynx.Desktop.csproj"

if [ ! -f "FakeLynx.sln" ]; then
    print_error "Run this script from the project root (where FakeLynx.sln is located)"
    exit 1
fi

if ! command -v dotnet &> /dev/null; then
    print_error ".NET SDK is not installed or not in PATH (https://dotnet.microsoft.com/download)"
    exit 1
fi

print_status "Starting FakeLynx (desktop)..."
echo

dotnet run --project "$DESKTOP_PROJECT" --configuration Release

if [ $? -eq 0 ]; then
    print_success "Application exited normally"
else
    print_error "Application exited with an error"
    exit 1
fi