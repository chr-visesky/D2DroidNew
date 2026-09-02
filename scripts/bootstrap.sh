#!/usr/bin/env sh
set -eu

echo "Initializing the active pinned upstream dependency..."
git submodule sync -- third_party/libd2
git submodule update --init -- third_party/libd2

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

check_pin third_party/libd2 ac4d735e57fcab6a3c356f810bb256da95a93716

echo "Bootstrap complete."
