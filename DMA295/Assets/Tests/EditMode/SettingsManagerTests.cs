using NUnit.Framework;
using UnityEngine;

namespace StandGuard.Tests.EditMode
{
    /// <summary>
    /// EditMode tests for SettingsManager.
    /// Covers acceptance criteria from issue #67.
    /// </summary>
    public class SettingsManagerTests
    {
        private GameObject settingsManagerObject;
        private SettingsManager settingsManager;

        [SetUp]
        public void SetUp()
        {
            // Clear any existing instance
            if (SettingsManager.Instance != null)
            {
                Object.DestroyImmediate(SettingsManager.Instance.gameObject);
            }

            // Clear PlayerPrefs for clean test state
            PlayerPrefs.DeleteAll();

            settingsManagerObject = new GameObject("SettingsManager");
            settingsManager = settingsManagerObject.AddComponent<SettingsManager>();

            // In EditMode, Awake() is not automatically called, so we need to manually initialize
            // Use reflection to reset the _initialized flag and call Initialize()
            var initializedField = typeof(SettingsManager).GetField("_initialized",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (initializedField != null)
            {
                initializedField.SetValue(settingsManager, false);
            }
            settingsManager.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            if (settingsManagerObject != null)
            {
                Object.DestroyImmediate(settingsManagerObject);
            }
            PlayerPrefs.DeleteAll();
        }

        #region Singleton Tests

        [Test]
        public void Instance_IsNotNull_AfterCreation()
        {
            Assert.IsNotNull(SettingsManager.Instance);
        }

        [Test]
        public void Instance_IsSameAsCreatedObject()
        {
            Assert.AreEqual(settingsManager, SettingsManager.Instance);
        }

        #endregion

        #region Volume Settings Tests

        [Test]
        public void MasterVolume_DefaultsToOne()
        {
            Assert.AreEqual(1f, settingsManager.MasterVolume, 0.01f);
        }

        [Test]
        public void MasterVolume_ClampsToValidRange()
        {
            settingsManager.MasterVolume = 1.5f;
            Assert.AreEqual(1f, settingsManager.MasterVolume, 0.01f);

            settingsManager.MasterVolume = -0.5f;
            Assert.AreEqual(0f, settingsManager.MasterVolume, 0.01f);
        }

        [Test]
        public void MasterVolume_FiresEvent_OnChange()
        {
            float receivedValue = -1f;
            settingsManager.OnMasterVolumeChanged += (v) => receivedValue = v;

            settingsManager.MasterVolume = 0.5f;

            Assert.AreEqual(0.5f, receivedValue, 0.01f);
        }

        [Test]
        public void DialogueVolume_DefaultsCorrectly()
        {
            Assert.AreEqual(1f, settingsManager.DialogueVolume, 0.01f);
        }

        [Test]
        public void AmbientVolume_DefaultsCorrectly()
        {
            // Default is 0.7f per the implementation
            Assert.AreEqual(0.7f, settingsManager.AmbientVolume, 0.01f);
        }

        #endregion

        #region Subtitle Settings Tests

        [Test]
        public void SubtitlesEnabled_DefaultsToTrue()
        {
            Assert.IsTrue(settingsManager.SubtitlesEnabled);
        }

        [Test]
        public void SubtitlesEnabled_FiresEvent_OnChange()
        {
            bool receivedValue = true;
            settingsManager.OnSubtitlesEnabledChanged += (v) => receivedValue = v;

            settingsManager.SubtitlesEnabled = false;

            Assert.IsFalse(receivedValue);
        }

        [Test]
        public void SubtitleSize_DefaultsToMedium()
        {
            Assert.AreEqual(1, settingsManager.SubtitleSize); // 1 = Medium
        }

        [Test]
        public void SubtitleSize_ClampsToValidRange()
        {
            settingsManager.SubtitleSize = 5;
            Assert.AreEqual(2, settingsManager.SubtitleSize); // Max is 2 (Large)

            settingsManager.SubtitleSize = -1;
            Assert.AreEqual(0, settingsManager.SubtitleSize); // Min is 0 (Small)
        }

        [Test]
        public void GetSubtitleFontSize_ReturnsCorrectSizes()
        {
            settingsManager.SubtitleSize = 0; // Small
            Assert.AreEqual(24f, settingsManager.GetSubtitleFontSize());

            settingsManager.SubtitleSize = 1; // Medium
            Assert.AreEqual(32f, settingsManager.GetSubtitleFontSize());

            settingsManager.SubtitleSize = 2; // Large
            Assert.AreEqual(42f, settingsManager.GetSubtitleFontSize());
        }

        [Test]
        public void GetSubtitleSizeName_ReturnsCorrectNames()
        {
            settingsManager.SubtitleSize = 0;
            Assert.AreEqual("Small", settingsManager.GetSubtitleSizeName());

            settingsManager.SubtitleSize = 1;
            Assert.AreEqual("Medium", settingsManager.GetSubtitleSizeName());

            settingsManager.SubtitleSize = 2;
            Assert.AreEqual("Large", settingsManager.GetSubtitleSizeName());
        }

        #endregion

        #region Hand Dominance Tests

        [Test]
        public void HandDominance_DefaultsToRight()
        {
            Assert.AreEqual(1, settingsManager.HandDominance); // 1 = Right
        }

        [Test]
        public void IsRightHanded_ReturnsCorrectValue()
        {
            settingsManager.HandDominance = 1;
            Assert.IsTrue(settingsManager.IsRightHanded);
            Assert.IsFalse(settingsManager.IsLeftHanded);

            settingsManager.HandDominance = 0;
            Assert.IsFalse(settingsManager.IsRightHanded);
            Assert.IsTrue(settingsManager.IsLeftHanded);
        }

        #endregion

        #region Content Settings Tests

        [Test]
        public void RacialContentEnabled_DefaultsToTrue()
        {
            Assert.IsTrue(settingsManager.RacialContentEnabled);
        }

        [Test]
        public void GetRacialContentExplanation_ReturnsNonEmptyString()
        {
            string explanation = settingsManager.GetRacialContentExplanation();
            Assert.IsNotNull(explanation);
            Assert.IsTrue(explanation.Length > 100, "Explanation should be substantial");
            Assert.IsTrue(explanation.Contains("educational"), "Should mention educational purpose");
        }

        [Test]
        public void ComfortVignetteEnabled_DefaultsToFalse()
        {
            Assert.IsFalse(settingsManager.ComfortVignetteEnabled);
        }

        #endregion

        #region Persistence Tests

        [Test]
        public void SaveSettings_PersistsToPlayerPrefs()
        {
            settingsManager.MasterVolume = 0.75f;
            settingsManager.SubtitlesEnabled = false;
            settingsManager.SubtitleSize = 2;

            settingsManager.SaveSettings();

            Assert.AreEqual(0.75f, PlayerPrefs.GetFloat("MasterVolume"), 0.01f);
            Assert.AreEqual(0, PlayerPrefs.GetInt("SubtitlesEnabled"));
            Assert.AreEqual(2, PlayerPrefs.GetInt("SubtitleSize"));
        }

        [Test]
        public void LoadSettings_RestoresFromPlayerPrefs()
        {
            // Set up PlayerPrefs
            PlayerPrefs.SetFloat("MasterVolume", 0.5f);
            PlayerPrefs.SetInt("SubtitlesEnabled", 0);
            PlayerPrefs.SetInt("SubtitleSize", 0);
            PlayerPrefs.Save();

            settingsManager.LoadSettings();

            Assert.AreEqual(0.5f, settingsManager.MasterVolume, 0.01f);
            Assert.IsFalse(settingsManager.SubtitlesEnabled);
            Assert.AreEqual(0, settingsManager.SubtitleSize);
        }

        [Test]
        public void ResetToDefaults_RestoresAllDefaults()
        {
            // Change all settings
            settingsManager.MasterVolume = 0.1f;
            settingsManager.DialogueVolume = 0.2f;
            settingsManager.SubtitlesEnabled = false;
            settingsManager.SubtitleSize = 2;
            settingsManager.HandDominance = 0;
            settingsManager.RacialContentEnabled = false;
            settingsManager.ComfortVignetteEnabled = true;

            settingsManager.ResetToDefaults();

            Assert.AreEqual(1f, settingsManager.MasterVolume, 0.01f);
            Assert.AreEqual(1f, settingsManager.DialogueVolume, 0.01f);
            Assert.IsTrue(settingsManager.SubtitlesEnabled);
            Assert.AreEqual(1, settingsManager.SubtitleSize);
            Assert.AreEqual(1, settingsManager.HandDominance);
            Assert.IsTrue(settingsManager.RacialContentEnabled);
            Assert.IsFalse(settingsManager.ComfortVignetteEnabled);
        }

        #endregion
    }
}
