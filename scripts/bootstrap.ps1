$ErrorActionPreference = "Stop"

Write-Host "Initializing pinned upstream submodules..."
git submodule sync --recursive
git submodule update --init --recursive

Write-Host "Verifying pins..."
$expected = @{
    "third_party/flare-engine" = "620a9e026ab159c5c209f441e49306b2e50b3c7a"
    "third_party/flare-game"   = "af6eee6d339ac98011864bfe89da837fe7769c28"
    "third_party/libd2"        = "ac4d735e57fcab6a3c356f810bb256da95a93716"
}

foreach ($path in $expected.Keys) {
    $actual = (git -C $path rev-parse HEAD).Trim()
    if ($actual -ne $expected[$path]) {
        throw "Pin mismatch for $path. Expected $($expected[$path]), got $actual"
    }
    Write-Host "  OK $path @ $actual"
}

Write-Host "Bootstrap complete."
