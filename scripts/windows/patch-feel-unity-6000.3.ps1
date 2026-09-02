$ErrorActionPreference = "Stop"

$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$replacements = @(
    @(
        "Assets\Feel\MMFeedbacks\MMFeedbacks\Core\ObjectPool\MMMiniObjectPooler.cs",
        "FindObjectsByType<MMMiniObjectPool>()",
        "FindObjectsByType<MMMiniObjectPool>(FindObjectsSortMode.None)"
    ),
    @(
        "Assets\Feel\MMTools\Accessories\MMCinemachine\MMCinemachineZone\MMCinemachineZone.cs",
        "FindObjectsByType<MMCinemachineZone>()",
        "FindObjectsByType<MMCinemachineZone>(FindObjectsSortMode.None)"
    ),
    @(
        "Assets\Feel\MMTools\Accessories\MMDebugMenu\Scripts\UIClasses\MMDebugMenuRadioButton.cs",
        "FindObjectsByType(typeof(MMDebugMenuRadioButton)) as MMDebugMenuRadioButton[]",
        "FindObjectsByType<MMDebugMenuRadioButton>(FindObjectsSortMode.None)"
    ),
    @(
        "Assets\Feel\MMTools\Core\MMAudio\MMAudioListener\MMAudioListener.cs",
        "FindObjectsByType(typeof(AudioListener)) as AudioListener[]",
        "FindObjectsByType<AudioListener>(FindObjectsSortMode.None)"
    ),
    @(
        "Assets\Feel\MMTools\Core\MMAudio\MMSoundManager\MMForceDestroyInPlayMode.cs",
        "FindObjectsByType<MMForceDestroyInPlayMode>(FindObjectsInactive.Include)",
        "FindObjectsByType<MMForceDestroyInPlayMode>(FindObjectsInactive.Include, FindObjectsSortMode.None)"
    ),
    @(
        "Assets\Feel\MMTools\Core\MMObjectPool\MMObjectPooler.cs",
        "FindObjectsByType<MMObjectPool>()",
        "FindObjectsByType<MMObjectPool>(FindObjectsSortMode.None)"
    ),
    @(
        "Assets\Feel\MMTools\Core\MMSaveLoad\MMPersistenceManager.cs",
        "FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include).OfType<IMMPersistent>().ToArray()",
        "FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None).OfType<IMMPersistent>().ToArray()"
    ),
    @(
        "Assets\Feel\MMTools\Core\MMSingletons\MMPersistentHumbleSingleton.cs",
        "FindObjectsByType<T>()",
        "FindObjectsByType<T>(FindObjectsSortMode.None)"
    ),
    @(
        "Assets\Feel\MMFeedbacks\Editor\Core\MMF_PlayerCopy.cs",
        "Object.FindObjectsByType<MMF_Player>(FindObjectsInactive.Include)",
        "Object.FindObjectsByType<MMF_Player>(FindObjectsInactive.Include, FindObjectsSortMode.None)"
    )
)

foreach ($replacement in $replacements) {
    $path = Join-Path $projectRoot $replacement[0]
    $before = $replacement[1]
    $after = $replacement[2]

    if (-not (Test-Path -LiteralPath $path)) {
        throw "FEEL source file is missing: $path"
    }

    $content = [System.IO.File]::ReadAllText($path)
    if ($content.Contains($after)) {
        Write-Host "Already patched: $($replacement[0])"
        continue
    }

    if (-not $content.Contains($before)) {
        throw "Expected FEEL 6.0 source signature was not found: $($replacement[0])"
    }

    [System.IO.File]::WriteAllText($path, $content.Replace($before, $after))
    Write-Host "Patched: $($replacement[0])"
}
