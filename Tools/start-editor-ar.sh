#!/bin/sh
set -eu

if [ "$#" -ne 2 ]; then
    echo "Usage: sh Tools/start-editor-ar.sh <iPhone device ID> <Mac IPv4 address>"
    exit 2
fi

project=$(CDPATH='' cd -- "$(dirname -- "$0")/.." && pwd)
pairing="$project/Library/TinyGarden/EditorARPairing.txt"
if [ ! -s "$pairing" ]; then
    echo "Open Play AR with iPhone AR Tracking enabled in the Unity Editor first."
    exit 1
fi

xcrun devicectl device process launch --device "$1" --terminate-existing --timeout 20 \
    com.tinygarden.ar -- --tiny-garden-editor-ar "$2" "$(cat "$pairing")"
