#!/bin/bash

# FakeLynx - Build and Distribution Script
# This script builds the application and creates a distributable package

set -e  # Exit on any error

echo "=== FakeLynx - Build & Distribution ==="
echo

# Colors for output
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m' # No Color

print_status() {
    echo -e "${BLUE}[INFO]${NC} $1"
}

print_success() {
    echo -e "${GREEN}[SUCCESS]${NC} $1"
}

print_warning() {
    echo -e "${YELLOW}[WARNING]${NC} $1"
}

print_error() {
    echo -e "${RED}[ERROR]${NC} $1"
}

if [ ! -f "FakeLynx.sln" ]; then
    print_error "Please run this script from the project root directory (where FakeLynx.sln is located)"
    exit 1
fi

print_status "Cleaning previous builds..."
if [ -d "dist" ]; then
    rm -rf dist
fi
print_success "Previous builds cleaned"

print_status "Building solution..."
dotnet build --configuration Release
print_success "Solution built successfully"

print_status "Creating distribution directory..."
mkdir -p dist/deployment
print_success "Distribution directory created"

print_status "Building Windows GUI (self-contained)..."
dotnet publish src/FakeLynx.Desktop/FakeLynx.Desktop.csproj \
    -c Release \
    -r win-x64 \
    --self-contained true \
    -p:PublishSingleFile=true \
    -o dist/win-x64-no-trim

print_success "Windows executable built successfully"

print_status "Creating deployment package..."
cp dist/win-x64-no-trim/FakeLynx.exe dist/deployment/

mkdir -p dist/deployment/sample-presets
cp presets/*.json dist/deployment/sample-presets/ 2>/dev/null || true

cp etc/README-Windows.md dist/deployment/README.md

if [ -f "VERSION.txt" ]; then
    cp VERSION.txt dist/deployment/
    print_success "VERSION.txt copied to deployment package"
else
    print_warning "VERSION.txt not found - skipping"
fi

print_status "Creating zip file..."
cd dist/deployment
zip -r ../../FakeLynx-win-x64.zip .
cd ../..
print_success "Zip file created: FakeLynx-win-x64.zip"

EXE_SIZE=$(ls -lh dist/deployment/FakeLynx.exe | awk '{print $5}')
ZIP_SIZE=$(ls -lh FakeLynx-win-x64.zip | awk '{print $5}')

echo
print_success "=== BUILD COMPLETE ==="
echo
echo "Distribution package created in: dist/deployment/"
echo "  • FakeLynx.exe ($EXE_SIZE)"
echo "  • sample-presets/ (optional JSON presets to import into %AppData%\\FakeLynx\\Presets)"
echo "  • README.md (Windows instructions)"
if [ -f "VERSION.txt" ]; then
    echo "  • VERSION.txt (version information)"
fi
echo
echo "Zip file created: FakeLynx-win-x64.zip ($ZIP_SIZE)"
echo
print_success "Ready for deployment!"
