using NUnit.Framework;
using UnityEngine;

namespace StandGuard.Tests.EditMode
{
    /// <summary>
    /// EditMode tests for UI managers.
    /// Covers acceptance criteria from issues #58, #61, #63.
    /// </summary>
    public class UIManagerTests
    {
        #region SubtitleManager Tests

        private GameObject subtitleManagerObject;
        private SubtitleManager subtitleManager;

        [SetUp]
        public void SetUp()
        {
            // Clean up any existing instances
            CleanupInstances();

            // Create settings manager first (dependency)
            var settingsObj = new GameObject("SettingsManager");
            settingsObj.AddComponent<SettingsManager>();
        }

        [TearDown]
        public void TearDown()
        {
            CleanupInstances();
        }

        private void CleanupInstances()
        {
            if (SubtitleManager.Instance != null)
                Object.DestroyImmediate(SubtitleManager.Instance.gameObject);
            if (SettingsManager.Instance != null)
                Object.DestroyImmediate(SettingsManager.Instance.gameObject);
            if (subtitleManagerObject != null)
                Object.DestroyImmediate(subtitleManagerObject);
        }

        [Test]
        public void SubtitleManager_CreatesInstance()
        {
            subtitleManagerObject = new GameObject("SubtitleManager");
            subtitleManager = subtitleManagerObject.AddComponent<SubtitleManager>();

            Assert.IsNotNull(SubtitleManager.Instance);
        }

        [Test]
        public void SubtitleManager_RegisterSpeakerColor_Works()
        {
            subtitleManagerObject = new GameObject("SubtitleManager");
            subtitleManager = subtitleManagerObject.AddComponent<SubtitleManager>();

            Color testColor = Color.cyan;
            Assert.DoesNotThrow(() => subtitleManager.RegisterSpeakerColor("TestSpeaker", testColor));
        }

        [Test]
        public void SubtitleManager_ShowSubtitle_DoesNotThrow()
        {
            subtitleManagerObject = new GameObject("SubtitleManager");
            subtitleManager = subtitleManagerObject.AddComponent<SubtitleManager>();

            Assert.DoesNotThrow(() =>
                subtitleManager.ShowSubtitle("TestSpeaker", "Test Name", "Test text", 2f));
        }

        [Test]
        public void SubtitleManager_HideSubtitle_DoesNotThrow()
        {
            subtitleManagerObject = new GameObject("SubtitleManager");
            subtitleManager = subtitleManagerObject.AddComponent<SubtitleManager>();

            Assert.DoesNotThrow(() => subtitleManager.HideSubtitle());
        }

        [Test]
        public void SubtitleManager_ClearQueue_DoesNotThrow()
        {
            subtitleManagerObject = new GameObject("SubtitleManager");
            subtitleManager = subtitleManagerObject.AddComponent<SubtitleManager>();

            Assert.DoesNotThrow(() => subtitleManager.ClearQueue());
        }

        #endregion

        #region ScanningHighlightManager Tests

        [Test]
        public void ScanningHighlightManager_CreatesInstance()
        {
            var obj = new GameObject("ScanningHighlightManager");
            var manager = obj.AddComponent<ScanningHighlightManager>();

            Assert.IsNotNull(ScanningHighlightManager.Instance);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void ScanningHighlightManager_ActivateDeactivate_Works()
        {
            var obj = new GameObject("ScanningHighlightManager");
            var manager = obj.AddComponent<ScanningHighlightManager>();

            Assert.DoesNotThrow(() => manager.Activate());
            Assert.DoesNotThrow(() => manager.Deactivate());

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void ScanningHighlightManager_ClearAllHighlights_Works()
        {
            var obj = new GameObject("ScanningHighlightManager");
            var manager = obj.AddComponent<ScanningHighlightManager>();

            Assert.DoesNotThrow(() => manager.ClearAllHighlights());

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void ScanHighlightData_CanBeAttached()
        {
            var obj = new GameObject("TestObject");
            var data = obj.AddComponent<ScanHighlightData>();

            data.Label = "Test Label";
            data.TacticalRelevance = "Test Relevance";

            Assert.AreEqual("Test Label", data.Label);
            Assert.AreEqual("Test Relevance", data.TacticalRelevance);

            Object.DestroyImmediate(obj);
        }

        #endregion

        #region PhoneUIManager Tests

        [Test]
        public void PhoneUIManager_CreatesInstance()
        {
            var obj = new GameObject("PhoneUIManager");
            var manager = obj.AddComponent<PhoneUIManager>();

            Assert.IsNotNull(PhoneUIManager.Instance);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void PhoneUIManager_Has911BeenCalled_DefaultsFalse()
        {
            var obj = new GameObject("PhoneUIManager");
            var manager = obj.AddComponent<PhoneUIManager>();

            Assert.IsFalse(manager.Has911BeenCalled);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void PhoneUIManager_IsInCall_DefaultsFalse()
        {
            var obj = new GameObject("PhoneUIManager");
            var manager = obj.AddComponent<PhoneUIManager>();

            Assert.IsFalse(manager.IsInCall);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void PhoneUIManager_ShowHidePhone_Works()
        {
            var obj = new GameObject("PhoneUIManager");
            var manager = obj.AddComponent<PhoneUIManager>();

            Assert.DoesNotThrow(() => manager.ShowPhone());
            Assert.DoesNotThrow(() => manager.HidePhone());

            Object.DestroyImmediate(obj);
        }

        #endregion
    }
}
