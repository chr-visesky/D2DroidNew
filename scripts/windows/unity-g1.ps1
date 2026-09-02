param(
    [ValidateSet("Status", "Configure", "Test", "BuildAndroid", "Open")]
    [string]$Action = "Status",
    [string]$UnityInstallRoot = "E:\Programs\Unity",
    [string]$Proxy = "http://127.0.0.1:20808"
)

$ErrorActionPreference = "Stop"

$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$versionFile = Join-Path $projectRoot "ProjectSettings\ProjectVersion.txt"
$versionLine = Get-Content -LiteralPath $versionFile -Encoding UTF8 |
    Where-Object { $_ -like "m_EditorVersion:*" } |
    Select-Object -First 1

if (-not $versionLine) {
    throw "Unity version is missing from $versionFile"
}

$unityVersion = ($versionLine -split ":", 2)[1].Trim()
$unityExe = Join-Path $UnityInstallRoot "$unityVersion\Editor\Unity.exe"
$androidRoot = Join-Path $UnityInstallRoot "$unityVersion\Editor\Data\PlaybackEngines\AndroidPlayer"
$logRoot = Join-Path $projectRoot "build\unity-logs"
$reportRoot = Join-Path $projectRoot "build\unity-reports"
$cacheRoot = Join-Path $projectRoot "build\unity-upm-cache"

New-Item -ItemType Directory -Force -Path $logRoot, $reportRoot, $cacheRoot | Out-Null

$env:HTTP_PROXY = $Proxy
$env:HTTPS_PROXY = $Proxy
$env:UPM_NPM_CACHE_PATH = Join-Path $cacheRoot "npm"
$env:UPM_CACHE_PATH = Join-Path $cacheRoot "packages"

function Invoke-UnityBatch {
    param(
        [Parameter(Mandatory = $true)]
        [string[]]$Arguments,
        [Parameter(Mandatory = $true)]
        [string]$LogName
    )

    if (-not (Test-Path -LiteralPath $unityExe)) {
        throw "Pinned Unity Editor is not installed: $unityExe"
    }

    $logPath = Join-Path $logRoot $LogName
    $allArguments = @(
        "-batchmode",
        "-nographics",
        "-projectPath", $projectRoot,
        "-accept-apiupdate",
        "-logFile", $logPath
    ) + $Arguments

    $unityProcess = Start-Process -FilePath $unityExe -ArgumentList $allArguments -PassThru -WindowStyle Hidden
    $unityProcess.WaitForExit()
    if ($unityProcess.ExitCode -ne 0) {
        Get-Content -LiteralPath $logPath -Tail 160 -Encoding UTF8
        throw "Unity exited with code $($unityProcess.ExitCode). Log: $logPath"
    }

    Write-Host "Unity command passed. Log: $logPath"
}

switch ($Action) {
    "Status" {
        $checks = @(
            [pscustomobject]@{ Component = "Unity Editor"; Path = $unityExe; Exists = Test-Path -LiteralPath $unityExe },
            [pscustomobject]@{ Component = "Android Player"; Path = $androidRoot; Exists = Test-Path -LiteralPath $androidRoot },
            [pscustomobject]@{ Component = "Android SDK"; Path = (Join-Path $androidRoot "SDK"); Exists = Test-Path -LiteralPath (Join-Path $androidRoot "SDK") },
            [pscustomobject]@{ Component = "Android NDK"; Path = (Join-Path $androidRoot "NDK"); Exists = Test-Path -LiteralPath (Join-Path $androidRoot "NDK") },
            [pscustomobject]@{ Component = "OpenJDK"; Path = (Join-Path $androidRoot "OpenJDK"); Exists = Test-Path -LiteralPath (Join-Path $androidRoot "OpenJDK") },
            [pscustomobject]@{ Component = "ORK Framework 3"; Path = (Join-Path $projectRoot "Assets\Gaming Is Love\Makinom 2\DLL\ORKFramework3.dll"); Exists = Test-Path -LiteralPath (Join-Path $projectRoot "Assets\Gaming Is Love\Makinom 2\DLL\ORKFramework3.dll") }
        )

        $checks | Format-Table -AutoSize
        if ($checks.Exists -contains $false) {
            exit 2
        }
    }
    "Configure" {
        Invoke-UnityBatch -Arguments @("-quit", "-executeMethod", "D2droidNew.Editor.Build.G1ProjectSetup.Configure") -LogName "g1-configure.log"
    }
    "Test" {
        $resultPath = Join-Path $reportRoot "editmode-results.xml"
        Invoke-UnityBatch -Arguments @("-runTests", "-testPlatform", "EditMode", "-testResults", $resultPath) -LogName "g1-editmode.log"
    }
    "BuildAndroid" {
        Invoke-UnityBatch -Arguments @("-quit", "-executeMethod", "D2droidNew.Editor.Build.G1Build.BuildAndroidShell") -LogName "g1-android-build.log"
    }
    "Open" {
        if (-not (Test-Path -LiteralPath $unityExe)) {
            throw "Pinned Unity Editor is not installed: $unityExe"
        }

        Start-Process -FilePath $unityExe -ArgumentList @("-projectPath", $projectRoot)
    }
}
