[CmdletBinding()]
param(
    [string]$WorkspaceRoot,
    [string]$UnityInstallRoot = 'E:\Programs\Unity',
    [string]$Serial,
    [string]$ApkPath
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($WorkspaceRoot)) {
    $WorkspaceRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
}
if ([string]::IsNullOrWhiteSpace($ApkPath)) {
    $ApkPath = Join-Path $WorkspaceRoot 'build\unity-artifacts\android\D2droidNew-G1.apk'
}
$ApkPath = (Resolve-Path $ApkPath).Path

$unityVersionLine = Get-Content -LiteralPath (Join-Path $WorkspaceRoot 'ProjectSettings\ProjectVersion.txt') -Encoding UTF8 |
    Where-Object { $_ -like 'm_EditorVersion:*' } |
    Select-Object -First 1
$unityVersion = ($unityVersionLine -split ':', 2)[1].Trim()
$adb = Join-Path $UnityInstallRoot "$unityVersion\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe"

$deviceLines = & $adb devices
$onlineDevices = @($deviceLines | ForEach-Object {
    if ($_ -match '^(\S+)\s+device(?:\s|$)') { $matches[1] }
})

if ([string]::IsNullOrWhiteSpace($Serial)) {
    if ($onlineDevices.Count -ne 1) {
        throw "Expected exactly one online Android device, found $($onlineDevices.Count). This script will not start or restart a device."
    }
    $Serial = $onlineDevices[0]
}
elseif ($onlineDevices -notcontains $Serial) {
    throw "Requested Android device is not online: $Serial"
}

& $adb -s $Serial install -r $ApkPath
if ($LASTEXITCODE -ne 0) {
    throw "APK installation failed on $Serial"
}

& $adb -s $Serial shell am force-stop org.d2droidnew.bootstrap
& $adb -s $Serial shell monkey -p org.d2droidnew.bootstrap -c android.intent.category.LAUNCHER 1 | Out-Null
if ($LASTEXITCODE -ne 0) {
    throw "Unable to launch D2droidNew on $Serial"
}

Start-Sleep -Seconds 6
$log = (& $adb -s $Serial logcat -d -v time -t 4000) -join "`n"
$passPattern = '\[D2DROID_NATIVE_PROBE\] PASS abi=2 platform=Android'
$failPattern = '\[D2DROID_NATIVE_PROBE\] FAIL'
$rulesPassPattern = '\[D2DROID_RULES_P4_PROBE\] PASS abi=1 item_stats=5 fireball=3838/1919 attack=40/29 platform=Android'
$rulesFailPattern = '\[D2DROID_RULES_P4_PROBE\] FAIL'
if ($log -match $failPattern) {
    throw "Android Native runtime probe emitted FAIL."
}
if ($log -notmatch $passPattern) {
    throw "Android Native runtime PASS marker was not found."
}
if ($log -match $rulesFailPattern) {
    throw 'Android d2rules P4 runtime probe emitted FAIL.'
}
if ($log -notmatch $rulesPassPattern) {
    throw 'Android d2rules P4 runtime PASS marker was not found.'
}

$result = [ordered]@{
    gate = 'G1.5-P3-P4-RUNTIME'
    result = 'PASS'
    abi = 2
    rules_abi = 1
    p4_golden = 'PASS'
    platform = 'Android'
    apk_sha256 = (Get-FileHash -LiteralPath $ApkPath -Algorithm SHA256).Hash.ToLowerInvariant()
    device_serial = $Serial
} | ConvertTo-Json
$resultPath = Join-Path $WorkspaceRoot 'build\native-g1.5\android\runtime-probe.json'
Set-Content -LiteralPath $resultPath -Value $result -Encoding UTF8
Write-Output $resultPath
Write-Output $result
