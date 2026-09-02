using System.Collections;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace D2droidNew.Rift
{
    public sealed class G2CampController : MonoBehaviour
    {
        [SerializeField] private Transform obelisk;
        [SerializeField] private Transform playerAnchor;
        [SerializeField] private Button enterRiftButton;
        [SerializeField] private Text hintText;
        [SerializeField] private GameObject feedbackHost;
        [SerializeField] private NavMeshSurface navMeshSurface;
        [SerializeField] private G2OrkCombatBridge combat;

        private void Awake()
        {
            _ = G2Session.Instance;
            if (navMeshSurface != null && navMeshSurface.navMeshData == null)
            {
                Debug.LogError(
                    "G2 fixed Hub has no editor-baked NavMesh. Regenerate it through the Gaia/GeNa production pipeline.",
                    navMeshSurface);
            }
            if (enterRiftButton != null)
            {
                enterRiftButton.onClick.AddListener(EnterStandardRift);
            }
            if (hintText != null)
            {
                hintText.text = "罗格营地 · 点击方尖碑进入标准秘境";
            }
        }

        private IEnumerator Start()
        {
            yield return null;
            RiftRunState savedRun = G2Session.Instance.State;
            if (savedRun != null && savedRun.rewardCacheSettled)
            {
                float timeoutAt = Time.realtimeSinceStartup + 20f;
                while (combat != null && !combat.Ready && Time.realtimeSinceStartup < timeoutAt)
                {
                    yield return null;
                }
                string error = string.Empty;
                bool recovered = combat != null && G2OrkRewardInventoryAdapter.TryEnsure(
                    combat.Hero, savedRun, out _, out error);
                if (!recovered)
                {
                    if (combat == null)
                    {
                        error = "The ORK combat bridge is not bound.";
                    }
                    Debug.LogError($"[D2DROID_G2_REWARD_RECOVERY] Camp inventory recovery failed: {error}");
                }
                else
                {
                    Debug.Log(
                        $"[D2DROID_G2_REWARD_RECOVERY] PASS Run={savedRun.runUid} " +
                        $"Code={savedRun.rewardItem.itemCode}");
                }
            }
            if (feedbackHost != null)
            {
                feedbackHost.SendMessage("PlayFeedbacks", SendMessageOptions.DontRequireReceiver);
            }
        }

        public void EnterStandardRift()
        {
            G2Session.Instance.StartOrResumeStandardRun();
            G2Session.Instance.Save();
            if (feedbackHost != null)
            {
                feedbackHost.SendMessage("PlayFeedbacks", SendMessageOptions.DontRequireReceiver);
            }
            SceneManager.LoadScene(G2Session.RiftSceneName);
        }

        public float DistanceToObelisk()
        {
            return obelisk != null && playerAnchor != null
                ? Vector3.Distance(obelisk.position, playerAnchor.position)
                : float.PositiveInfinity;
        }
    }
}
