#!/bin/sh
set -eu
cd "$(dirname "$0")/.."
mkdir -p Library/TinyGarden
swiftc -module-cache-path Library/TinyGarden/ModuleCache -O Tools/MacCameraCapture.swift \
  -Xlinker -sectcreate -Xlinker __TEXT -Xlinker __info_plist \
  -Xlinker Tools/MacCameraCapture-Info.plist -o Library/TinyGarden/MacCameraCapture
