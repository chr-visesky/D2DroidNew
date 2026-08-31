$ErrorActionPreference = "Stop"

$repo = "chr-visesky/D2droidNew"
if (-not (Get-Command gh -ErrorAction SilentlyContinue)) {
    throw "GitHub CLI (gh) is required for this helper."
}

gh auth status

gh repo view $repo *> $null
if ($LASTEXITCODE -ne 0) {
    gh repo create $repo --private --description "Android offline ARPG: D2 build systems with Standard/Greater Rift progression" --source .
}

$origin = git remote get-url origin 2>$null
if ($LASTEXITCODE -ne 0) {
    git remote add origin "https://github.com/$repo.git"
}
elseif ($origin -ne "https://github.com/$repo.git") {
    git remote set-url origin "https://github.com/$repo.git"
}

git push -u origin main
