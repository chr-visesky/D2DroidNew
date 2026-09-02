using DungeonArchitect;
using UnityEngine;
using UnityEngine.Scripting;

namespace D2droidNew.Rift
{
    /// <summary>
    /// Dungeon Architect theme extension: sparsely selects Synty room dressing from the
    /// builder-owned deterministic random stream.  Layout ownership remains in DA.
    /// </summary>
    [Preserve]
    public sealed class G2DungeonDecorSelector : SelectorRule
    {
        public override bool CanSelect(
            PropSocket socket,
            Matrix4x4 propTransform,
            DungeonModel model,
            System.Random random)
        {
            return random.NextDouble() < 0.09d;
        }
    }

    /// <summary>
    /// Keeps repeated dressing from forming obvious rows while preserving seed determinism.
    /// </summary>
    [Preserve]
    public sealed class G2DungeonDecorTransform : TransformationRule
    {
        public override void GetTransform(
            PropSocket socket,
            DungeonModel model,
            Matrix4x4 propTransform,
            System.Random random,
            out Vector3 outPosition,
            out Quaternion outRotation,
            out Vector3 outScale)
        {
            outPosition = new Vector3(
                (float)(random.NextDouble() - 0.5d) * 1.25f,
                0f,
                (float)(random.NextDouble() - 0.5d) * 1.25f);
            outRotation = Quaternion.Euler(0f, random.Next(0, 4) * 90f, 0f);
            float scale = 0.85f + (float)random.NextDouble() * 0.25f;
            outScale = Vector3.one * scale;
        }
    }
}
