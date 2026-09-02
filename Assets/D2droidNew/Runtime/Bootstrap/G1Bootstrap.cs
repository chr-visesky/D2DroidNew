using D2droidNew.Native;
using UnityEngine;

namespace D2droidNew.Bootstrap
{
    [DisallowMultipleComponent]
    public sealed class G1Bootstrap : MonoBehaviour
    {
        public const string Gate = "G1";
        public const string ProductLine = "Unity 6 LTS + ORK Framework 3";
        public const string ArtLine = "Synty POLYGON Fantasy · URP 3D";

        private float elapsedSeconds;
        private bool nativeAvailable;
        private uint nativeAbiVersion;
        private string nativeError = string.Empty;
        private bool rulesAvailable;
        private uint rulesAbiVersion;
        private string rulesError = string.Empty;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            nativeAvailable = D2ItemNative.TryGetAbiVersion(out nativeAbiVersion, out nativeError);
            if (nativeAvailable)
            {
                Debug.Log($"[D2DROID_NATIVE_PROBE] PASS abi={nativeAbiVersion} platform={Application.platform}");
            }
            else
            {
                Debug.LogError($"[D2DROID_NATIVE_PROBE] FAIL platform={Application.platform} error={nativeError}");
            }

            D2RulesP4Golden golden = default;
            rulesAvailable = D2RulesNative.TryGetAbiVersion(out rulesAbiVersion, out rulesError) &&
                             D2RulesNative.TryRunP4Golden(out golden, out rulesError);
            if (rulesAvailable)
            {
                Debug.Log(
                    $"[D2DROID_RULES_P4_PROBE] PASS abi={rulesAbiVersion} " +
                    $"item_stats={golden.ItemStats.Length} fireball={golden.Fireball.RolledDamage}/{golden.Fireball.AppliedDamage} " +
                    $"attack={golden.Attack.RawDamage}/{golden.Attack.AppliedDamage} platform={Application.platform}");
            }
            else
            {
                Debug.LogError($"[D2DROID_RULES_P4_PROBE] FAIL platform={Application.platform} error={rulesError}");
            }
        }

        private void Update()
        {
            elapsedSeconds += Time.unscaledDeltaTime;
        }

        private void OnGUI()
        {
            float scale = Mathf.Max(1f, Screen.height / 720f);
            Matrix4x4 previousMatrix = GUI.matrix;
            Color previousColor = GUI.color;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            Rect panel = new Rect(36f, 36f, 610f, 350f);
            GUI.color = new Color(0.07f, 0.06f, 0.08f, 0.94f);
            GUI.Box(panel, GUIContent.none);

            GUI.color = new Color(0.93f, 0.76f, 0.35f);
            GUI.Label(new Rect(64f, 62f, 560f, 30f), "D2droidNew — G1 Bootstrap");

            GUI.color = Color.white;
            GUI.Label(new Rect(64f, 104f, 560f, 24f), ProductLine);
            GUI.Label(
                new Rect(64f, 138f, 560f, 24f),
                $"ORK {OrkAssemblyProbe.ExpectedPackageVersion}: " +
                (OrkAssemblyProbe.IsAvailable() ? "assembly loaded" : "waiting for Unity import"));
            GUI.Label(new Rect(64f, 172f, 560f, 24f), ArtLine);
            GUI.Label(
                new Rect(64f, 206f, 560f, 24f),
                nativeAvailable
                    ? $"Native d2item ABI {nativeAbiVersion}: loaded"
                    : $"Native d2item: unavailable ({nativeError})");
            GUI.Label(
                new Rect(64f, 240f, 560f, 24f),
                rulesAvailable
                    ? $"Native d2rules ABI {rulesAbiVersion}: P4 Golden loaded"
                    : $"Native d2rules: unavailable ({rulesError})");
            GUI.Label(new Rect(64f, 274f, 560f, 24f), "Runtime authority: Unity/ORK host + evidence-gated Native rules");
            GUI.Label(new Rect(64f, 308f, 560f, 24f), $"Session: {elapsedSeconds:0.0}s · Target: {Application.platform}");

            GUI.color = previousColor;
            GUI.matrix = previousMatrix;
        }
    }
}
