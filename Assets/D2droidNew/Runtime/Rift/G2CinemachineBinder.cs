using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

namespace D2droidNew.Rift
{
    public sealed class G2CinemachineBinder : MonoBehaviour
    {
        [SerializeField] private CinemachineCamera virtualCamera;
        [SerializeField] private G2OrkCombatBridge combat;

        private IEnumerator Start()
        {
            float timeoutAt = Time.realtimeSinceStartup + 20f;
            while ((combat == null || combat.HeroObject == null) && Time.realtimeSinceStartup < timeoutAt)
            {
                yield return null;
            }

            if (virtualCamera != null && combat != null && combat.HeroObject != null)
            {
                virtualCamera.Follow = combat.HeroObject.transform;
                virtualCamera.LookAt = combat.HeroObject.transform;
            }
        }
    }
}
