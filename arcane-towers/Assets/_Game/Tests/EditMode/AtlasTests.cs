// ============================================================
// Клас: AtlasTests
// Відповідальність: перевіряє E4-T9/E8-T2: Sprite Packer Mode = Sprite Atlas V2; кожен атлас з AtlasBuilder існує, запакований (spriteCount > 0),
//   світові атласи з mipmap і padding 8, UI — без mipmap і padding 4; включений у білд; Units містить кадр Warrior_Blue_0_0, World — кадр піни,
//   UI — іконку карти; тайли землі й води НЕ в атласі (тайлмап бере їх з аркушів з mipmap).
// Хто викликає / від чого залежить: Unity Test Runner (EditMode). Читає AssetDatabase і EditorSettings, нічого не змінює.
// Ключові правила GDD: §Р9 — атласи.
// ============================================================
using ArcaneTowers.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine.U2D;

namespace ArcaneTowers.Tests
{
    public class AtlasTests
    {
        [Test]
        public void SpritePackerMode_IsAtlasV2()
        {
            Assert.AreEqual(SpritePackerMode.SpriteAtlasV2, EditorSettings.spritePackerMode);
        }

        [Test]
        public void EveryAtlas_Exists_Packed_MipmapsAndPaddingBySpec_InBuild()
        {
            foreach (string name in AtlasBuilder.Names)
            {
                var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(AtlasBuilder.PathOf(name));
                Assert.IsNotNull(atlas, name + ": немає атласа — Tools → Arcane Towers → Build Atlases");
                Assert.Greater(atlas.spriteCount, 0, name + ": порожній");
                bool mips = AtlasBuilder.HasMipmaps(name);
                Assert.AreEqual(mips ? 8 : 4, atlas.GetPackingSettings().padding, name + " padding");
                Assert.IsFalse(atlas.GetPackingSettings().enableRotation, name + " rotation");
                Assert.AreEqual(mips, atlas.GetTextureSettings().generateMipMaps, name + " mipmaps");
                Assert.IsTrue(atlas.IsIncludeInBuild(), name + " includeInBuild");
            }
        }

        [Test]
        public void Atlases_ContainExpectedSprites()
        {
            Assert.IsNotNull(Load("Units").GetSprite("Warrior_Blue_0_0"), "Units: Warrior_Blue_0_0");
            Assert.IsNotNull(Load("Units").GetSprite("Drone_Blue_1"), "Units: Drone_Blue_1 (E8-T9: піксельний Дрон)");
            Assert.IsNotNull(Load("Units").GetSprite("Golem_Blue_0_0"), "Units: Golem_Blue_0_0 (E8-T9: кам'яний Голем)");
            Assert.IsNotNull(Load("Buildings").GetSprite("Tower_Destroyed"), "Buildings: Tower_Destroyed");
            Assert.IsNotNull(Load("World").GetSprite("Foam_0_0"), "World: Foam_0_0");
            Assert.IsNull(Load("World").GetSprite("Water"), "World: вода не в атласі");
            Assert.IsNull(Load("World").GetSprite("Flat_1_1"), "World: тайл трави не в атласі");
            Assert.IsNotNull(Load("UI").GetSprite("warrior"), "UI: іконка warrior");
            Assert.IsNotNull(Load("Vfx").GetSprite("Explosion_0_0"), "Vfx: Explosion_0_0");
        }

        private static SpriteAtlas Load(string name)
        {
            return AssetDatabase.LoadAssetAtPath<SpriteAtlas>(AtlasBuilder.PathOf(name));
        }
    }
}
