// ============================================================
// Клас: AIProfileTests
// Відповідальність: перевіряє асети рівнів Data/AI/{Easy,Normal,Hard}: існують; Hard реагує швидше за Easy і думає частіше; Easy — RandomBrain (useScoreBrain = false),
//   Normal/Hard — ScoreBrain; MatchSettings.Select бере UseScoreBrain з профілю, Clear скидає.
// Хто викликає / від чого залежить: Unity Test Runner; AssetDatabase (EditMode), MatchSettings.
// Ключові правила GDD: рівні складності ШІ; базовий ШІ лишається в грі (Easy).
// ============================================================
using ArcaneTowers.AI;
using ArcaneTowers.Match;
using NUnit.Framework;
using UnityEditor;

namespace ArcaneTowers.Tests
{
    public class AIProfileTests
    {
        private static AIProfile Load(string name) => AssetDatabase.LoadAssetAtPath<AIProfile>("Assets/_Game/Data/AI/" + name + ".asset");

        [TearDown]
        public void TearDown() => MatchSettings.Clear();

        [Test]
        public void AllThreeLevelsExist()
        {
            Assert.IsNotNull(Load("Easy"));
            Assert.IsNotNull(Load("Normal"));
            Assert.IsNotNull(Load("Hard"));
        }

        [Test]
        public void Hard_ReactsFaster_ThinksMoreOften_ThanEasy()
        {
            AIProfile easy = Load("Easy");
            AIProfile hard = Load("Hard");
            Assert.Less(hard.reactionDelay, easy.reactionDelay);
            Assert.Less(hard.thinkInterval, easy.thinkInterval);
            Assert.Less(hard.randomNoise, easy.randomNoise);
        }

        [Test]
        public void Easy_IsRandomBrain_Others_ScoreBrain()
        {
            Assert.IsFalse(Load("Easy").useScoreBrain);
            Assert.IsTrue(Load("Normal").useScoreBrain);
            Assert.IsTrue(Load("Hard").useScoreBrain);
        }

        [Test]
        public void MatchSettings_Select_TakesBrainFromProfile_Clear_Resets()
        {
            MatchSettings.Select(Load("Hard"));
            Assert.IsTrue(MatchSettings.UseScoreBrain);
            Assert.AreEqual("Складно", MatchSettings.SelectedProfile.displayName);
            MatchSettings.Select(Load("Easy"));
            Assert.IsFalse(MatchSettings.UseScoreBrain);
            MatchSettings.Clear();
            Assert.IsNull(MatchSettings.SelectedProfile);
        }
    }
}
