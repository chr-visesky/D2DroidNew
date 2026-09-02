using D2droidNew.Bootstrap;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace D2droidNew.Tests.EditMode
{
    public sealed class G1BootstrapTests
    {
        [Test]
        public void ProductLineMatchesFrozenArchitecture()
        {
            Assert.That(G1Bootstrap.Gate, Is.EqualTo("G1"));
            Assert.That(G1Bootstrap.ProductLine, Does.Contain("Unity 6 LTS"));
            Assert.That(G1Bootstrap.ProductLine, Does.Contain("ORK Framework 3"));
            Assert.That(G1Bootstrap.ArtLine, Does.Contain("Synty POLYGON Fantasy"));
        }

        [Test]
        public void OrkFrameworkAssemblyIsInstalled()
        {
            Assert.That(OrkAssemblyProbe.ExpectedPackageVersion, Is.EqualTo("3.24.0"));
            Assert.That(OrkAssemblyProbe.IsAvailable(), Is.True, "ORKFramework3 assembly was not loaded.");
        }

        [TestCase("Assets/Synty/PolygonFantasyKingdom/Prefabs/Generic/SM_Generic_Ground_01.prefab")]
        [TestCase("Assets/Synty/PolygonDungeonRealms/Prefabs/Buildings/SM_Bld_Ruin_Arch_01.prefab")]
        [TestCase("Assets/Synty/PolygonFantasyHeroCharacters/Prefabs/FixedScale/ModularCharacter_01.prefab")]
        public void SyntyBaselinePrefabIsInstalled(string assetPath)
        {
            Assert.That(AssetDatabase.LoadAssetAtPath<GameObject>(assetPath), Is.Not.Null, assetPath);
        }

        [TestCase("Assets/MageAnimationPack/Animation/FBX/01_Idle/02_Idle_Combat/Idle_Combat.fbx")]
        [TestCase("Assets/Epic Toon FX/Prefabs/Combat/Blood/Red/BloodExplosion.prefab")]
        [TestCase("Assets/Piloto Studio/Elemental VFX Mega Bundle/Arcane/ArcaneAura.prefab")]
        [TestCase("Assets/Synty/PolygonNatureBiomes/PNB_Arid_Desert/FX/FX_Prefabs/FX_Dust_Blowing_01.prefab")]
        [TestCase("Assets/Synty/PolygonNatureBiomes/PNB_Swamp_Marshland/FX/FX_Prefabs/FX_Fireflies_01.prefab")]
        [TestCase("Assets/Universal Sound FX/8BIT/Beeps/8BIT_RETRO_Beep_1_Short_mono.wav")]
        [TestCase("Assets/Feel/MMTools/Core/MoreMountains.Tools.asmdef")]
        [TestCase("Assets/Plugins/Demigiant/DOTween/DOTween.dll")]
        public void LicensedGameplayPresentationAssetIsInstalled(string assetPath)
        {
            Assert.That(AssetDatabase.LoadMainAssetAtPath(assetPath), Is.Not.Null, assetPath);
        }
    }
}
