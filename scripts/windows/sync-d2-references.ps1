[CmdletBinding()]
param(
    [string]$Proxy = 'http://127.0.0.1:20808'
)

$ErrorActionPreference = 'Stop'

$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$referenceRoot = Join-Path $projectRoot 'third_party\reference-sources'
New-Item -ItemType Directory -Force -Path $referenceRoot | Out-Null

# Public reference fetches must remain independent from the user's global Git/SSH setup.
$env:GIT_CONFIG_GLOBAL = 'NUL'

$references = @(
    [pscustomobject]@{
        Name = 'opendiablo2-old'
        Repository = 'https://github.com/OpenDiablo2/OpenDiablo2.git'
        Commit = '7f92c571bf04057a7fbdfb5d25a486f7d775e3c3'
    },
    [pscustomobject]@{
        Name = 'abyssengine'
        Repository = 'https://github.com/AbyssEngine/AbyssEngine.git'
        Commit = '885eea067f0d41a4fb75de2e88b3704215859a58'
    }
)

foreach ($reference in $references) {
    $target = Join-Path $referenceRoot $reference.Name
    if (-not (Test-Path -LiteralPath (Join-Path $target '.git'))) {
        New-Item -ItemType Directory -Force -Path $target | Out-Null
        & git -C $target init --quiet
        & git -C $target remote add origin $reference.Repository
    }

    & git -C $target remote set-url origin $reference.Repository
    & git -C $target -c "http.proxy=$Proxy" fetch --quiet --depth 1 origin $reference.Commit
    & git -C $target checkout --quiet --detach FETCH_HEAD
    $actual = (& git -C $target rev-parse HEAD).Trim()
    if ($LASTEXITCODE -ne 0 -or $actual -ne $reference.Commit) {
        throw "Reference pin mismatch for $($reference.Name): expected $($reference.Commit), got $actual"
    }

    [pscustomobject]@{
        Name = $reference.Name
        Commit = $actual
        Path = $target
    }
}
