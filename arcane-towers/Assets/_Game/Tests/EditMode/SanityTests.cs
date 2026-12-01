// ============================================================
// Клас: SanityTests
// Відповідальність: найпростіший EditMode-тест, що доводить: збірка _Game.Tests бачить _Game і NUnit працює.
// Хто викликає / від чого залежить: Unity Test Runner; залежить від ArcaneTowers.Core.GameVersion.
// Ключові правила GDD: —
// ============================================================
using ArcaneTowers.Core;
using NUnit.Framework;

namespace ArcaneTowers.Tests
{
    public class SanityTests
    {
        [Test]
        public void GameVersion_Is_0_0_1()
        {
            Assert.AreEqual("0.0.1", GameVersion.Version);
        }
    }
}
