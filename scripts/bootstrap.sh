#!/usr/bin/env sh
set -eu

echo "Initializing pinned upstream submodules..."
git submodule sync --recursive
git submodule update --init --recursive

check_pin() {
    path="$1"
    expected="$2"
    actual="$(git -C "$path" rev-parse HEAD)"
    if [ "$actual" != "$expected" ]; then
        echo "Pin mismatch for $path. Expected $expected, got $actual" >&2
        exit 1
    fi
    echo "  OK $path @ $actual"
}

check_pin third_party/flare-engine 620a9e026ab159c5c209f441e49306b2e50b3c7a
check_pin third_party/flare-game af6eee6d339ac98011864bfe89da837fe7769c28
check_pin third_party/libd2 ac4d735e57fcab6a3c356f810bb256da95a93716

echo "Bootstrap complete."
