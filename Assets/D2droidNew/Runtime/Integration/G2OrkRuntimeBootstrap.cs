using System.Collections;
using GamingIsLove.Makinom;
using GamingIsLove.ORKFramework;
using UnityEngine;

namespace D2droidNew.Integration
{
    /// <summary>
    /// Starts ORK after its project asset and referenced generic assets have
    /// completed their Awake-time initialization.
    /// </summary>
    [DefaultExecutionOrder(10000)]
    public sealed class G2OrkRuntimeBootstrap : MonoBehaviour
    {
        private IEnumerator Start()
        {
            yield return null;

            Debug.Log(
                "[D2DROID_G2_ORK_RUNTIME] " +
                $"MakiInitialized={Maki.Initialized} ORKInitialized={ORK.Initialized} " +
                $"Difficulties={ORK.Difficulties.Count} StatusValues={ORK.StatusValues.Count} Abilities={ORK.Abilities.Count} " +
                $"Combatants={ORK.Combatants.Count} Factions={ORK.Factions.Count}");

            if (!Maki.Initialized || !ORK.Initialized)
            {
                throw new System.InvalidOperationException("ORK project initialization did not complete.");
            }
            if (ORK.Difficulties.Count == 0 || ORK.Difficulties.Get(0) == null)
            {
                throw new System.InvalidOperationException("ORK has no runtime difficulty asset.");
            }
            if (ORK.StatusValues.Count < 2 || ORK.Abilities.Count < 1 ||
                ORK.Combatants.Count < 3 || ORK.Factions.Count < 2)
            {
                throw new System.InvalidOperationException("ORK G2 runtime asset lists are incomplete.");
            }

            if (!Maki.Game.Running)
            {
                Maki.Game.NewGame(true, true);
            }
        }
    }
}
