using NUnit.Framework;
using UnityEngine;

namespace StandGuard.Tests.EditMode
{
    /// <summary>
    /// Tests for tutorial progress tracking logic.
    /// </summary>
    public class TutorialProgressTests
    {
        private const string TestSaveKey = "StandGuard_TutorialProgress_Test";

        [SetUp]
        public void SetUp()
        {
            // Clear test data before each test
            PlayerPrefs.DeleteKey(TestSaveKey);
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey(TestSaveKey);
        }

        [Test]
        public void TutorialProgress_NewPlayer_HasNoCompletedModules()
        {
            var progress = new TutorialProgressData();

            Assert.IsFalse(progress.IsModuleCompleted(0));
            Assert.IsFalse(progress.IsModuleCompleted(1));
            Assert.IsFalse(progress.IsModuleCompleted(2));
            Assert.IsFalse(progress.IsModuleCompleted(3));
            Assert.IsFalse(progress.IsModuleCompleted(4));
        }

        [Test]
        public void TutorialProgress_CompleteModule_MarksAsCompleted()
        {
            var progress = new TutorialProgressData();

            progress.CompleteModule(0, 85f);

            Assert.IsTrue(progress.IsModuleCompleted(0));
            Assert.IsFalse(progress.IsModuleCompleted(1));
        }

        [Test]
        public void TutorialProgress_Score_CalculatesStarsCorrectly()
        {
            var progress = new TutorialProgressData();

            // Test star thresholds: 1 star = 50%+, 2 stars = 75%+, 3 stars = 90%+
            progress.CompleteModule(0, 45f);  // 0 stars (below 50%)
            progress.CompleteModule(1, 55f);  // 1 star
            progress.CompleteModule(2, 80f);  // 2 stars
            progress.CompleteModule(3, 95f);  // 3 stars

            Assert.AreEqual(0, progress.GetModuleStars(0));
            Assert.AreEqual(1, progress.GetModuleStars(1));
            Assert.AreEqual(2, progress.GetModuleStars(2));
            Assert.AreEqual(3, progress.GetModuleStars(3));
        }

        [Test]
        public void TutorialProgress_Prerequisites_Module1And3RequiredForScenario()
        {
            var progress = new TutorialProgressData();

            // Initially can't access scenario
            Assert.IsFalse(progress.CanAccessScenario());

            // Complete only module 1
            progress.CompleteModule(0, 75f);
            Assert.IsFalse(progress.CanAccessScenario(), "Should need both modules 1 and 3");

            // Complete module 3
            progress.CompleteModule(2, 75f);
            Assert.IsTrue(progress.CanAccessScenario(), "Should be able to access after modules 1 and 3");
        }

        [Test]
        public void TutorialProgress_Serialization_RoundTrips()
        {
            var original = new TutorialProgressData();
            original.CompleteModule(0, 85f);
            original.CompleteModule(2, 92f);

            // Serialize
            string json = JsonUtility.ToJson(original);

            // Deserialize
            var restored = JsonUtility.FromJson<TutorialProgressData>(json);

            Assert.IsTrue(restored.IsModuleCompleted(0));
            Assert.IsFalse(restored.IsModuleCompleted(1));
            Assert.IsTrue(restored.IsModuleCompleted(2));
            Assert.AreEqual(2, restored.GetModuleStars(0));
            Assert.AreEqual(3, restored.GetModuleStars(2));
        }

        [Test]
        public void TutorialProgress_InvalidModuleIndex_HandlesGracefully()
        {
            var progress = new TutorialProgressData();

            // Should not throw for invalid indices
            Assert.DoesNotThrow(() => progress.IsModuleCompleted(-1));
            Assert.DoesNotThrow(() => progress.IsModuleCompleted(99));
            Assert.DoesNotThrow(() => progress.GetModuleStars(-1));

            Assert.IsFalse(progress.IsModuleCompleted(-1));
            Assert.IsFalse(progress.IsModuleCompleted(99));
            Assert.AreEqual(0, progress.GetModuleStars(-1));
        }

        [Test]
        public void TutorialProgress_HigherScore_UpdatesStars()
        {
            var progress = new TutorialProgressData();

            // First attempt: 1 star
            progress.CompleteModule(0, 55f);
            Assert.AreEqual(1, progress.GetModuleStars(0));

            // Better attempt: 3 stars
            progress.CompleteModule(0, 95f);
            Assert.AreEqual(3, progress.GetModuleStars(0));
        }

        [Test]
        public void TutorialProgress_LowerScore_DoesNotReduceStars()
        {
            var progress = new TutorialProgressData();

            // First attempt: 3 stars
            progress.CompleteModule(0, 95f);
            Assert.AreEqual(3, progress.GetModuleStars(0));

            // Worse attempt: should keep 3 stars
            progress.CompleteModule(0, 55f);
            Assert.AreEqual(3, progress.GetModuleStars(0), "Stars should not decrease on lower score");
        }
    }

    /// <summary>
    /// Data class for tutorial progress (mirrors TutorialManager's internal data).
    /// Used for isolated unit testing without MonoBehaviour dependencies.
    /// </summary>
    [System.Serializable]
    public class TutorialProgressData
    {
        public bool[] modulesCompleted = new bool[5];
        public float[] moduleScores = new float[5];
        public int[] moduleStars = new int[5];

        public bool IsModuleCompleted(int moduleIndex)
        {
            if (moduleIndex < 0 || moduleIndex >= modulesCompleted.Length)
                return false;
            return modulesCompleted[moduleIndex];
        }

        public void CompleteModule(int moduleIndex, float score)
        {
            if (moduleIndex < 0 || moduleIndex >= modulesCompleted.Length)
                return;

            modulesCompleted[moduleIndex] = true;

            // Only update if better score
            if (score > moduleScores[moduleIndex])
            {
                moduleScores[moduleIndex] = score;
                moduleStars[moduleIndex] = CalculateStars(score);
            }
        }

        public int GetModuleStars(int moduleIndex)
        {
            if (moduleIndex < 0 || moduleIndex >= moduleStars.Length)
                return 0;
            return moduleStars[moduleIndex];
        }

        public bool CanAccessScenario()
        {
            // Requires modules 1 (index 0) and 3 (index 2)
            return IsModuleCompleted(0) && IsModuleCompleted(2);
        }

        private int CalculateStars(float score)
        {
            if (score >= 90f) return 3;
            if (score >= 75f) return 2;
            if (score >= 50f) return 1;
            return 0;
        }
    }
}
