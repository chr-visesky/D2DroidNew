$ErrorActionPreference = "Stop"

Write-Host "Initializing the active pinned upstream dependency..."
git submodule sync -- third_party/libd2
git submodule update --init -- third_party/libd2

Write-Host "Verifying pins..."
$expected = @{
    "third_party/libd2" = "ac4d735e57fcab6a3c356f810bb256da95a93716"
}

foreach ($path in $expected.Keys) {
    $actual = (git -C $path rev-parse HEAD).Trim()
    if ($actual -ne $expected[$path]) {
        throw "Pin mismatch for $path. Expected $($expected[$path]), got $actual"
    }
    Write-Host "  OK $path @ $actual"
}

Write-Host "Bootstrap complete."
