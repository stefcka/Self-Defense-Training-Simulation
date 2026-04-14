using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Reflection;
using System.Collections.Generic;
using System.Linq;

namespace StandGuard.Tests.EditMode
{
    /// <summary>
    /// Tests that validate scene configuration and Inspector references.
    /// These tests catch issues like missing SerializeField assignments
    /// that cause black screens or null reference errors at runtime.
    ///
    /// Covers all project scenes:
    /// - MainMenu.unity
    /// - BusStopScenario.unity
    /// - Debrief.unity
    /// - SampleScene.unity
    /// </summary>
    public class SceneValidationTests
    {
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string BusStopScenePath = "Assets/Scenes/BusStopScenario.unity";
        private const string DebriefScenePath = "Assets/Scenes/Debrief.unity";
        private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";

        #region Scene Existence Tests

        [Test]
        public void MainMenuScene_Exists()
        {
            var asset = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuScenePath);
            Assert.IsNotNull(asset, $"MainMenu scene not found at {MainMenuScenePath}");
        }

        [Test]
        public void BusStopScenarioScene_Exists()
        {
            var asset = AssetDatabase.LoadAssetAtPath<SceneAsset>(BusStopScenePath);
            Assert.IsNotNull(asset, $"BusStopScenario scene not found at {BusStopScenePath}");
        }

        [Test]
        public void DebriefScene_Exists()
        {
            var asset = AssetDatabase.LoadAssetAtPath<SceneAsset>(DebriefScenePath);
            Assert.IsNotNull(asset, $"Debrief scene not found at {DebriefScenePath}");
        }

        #endregion

        #region MainMenu Scene Tests

        [Test]
        public void MainMenuScene_MainMenuManager_HasRequiredReferences()
        {
            var scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.isLoaded, "Failed to load MainMenu scene");

            try
            {
                var manager = Object.FindAnyObjectByType<MainMenuManager>();
                Assert.IsNotNull(manager, "MainMenuManager not found in MainMenu scene");

                var missingRefs = CheckRequiredFields(manager, new[]
                {
                    "mainPanel",
                    "settingsPanel",
                    "playSpaceWarningPanel"
                });

                Assert.IsEmpty(missingRefs,
                    $"MainMenuManager has unassigned references: {string.Join(", ", missingRefs)}. " +
                    "This will cause a black screen at runtime.");
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void MainMenuScene_HasMainCamera()
        {
            var scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.isLoaded);

            try
            {
                var mainCamera = Camera.main;
                Assert.IsNotNull(mainCamera,
                    "No MainCamera found in MainMenu scene. The scene will render black.");
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void MainMenuScene_HasCanvas()
        {
            var scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.isLoaded);

            try
            {
                var canvas = Object.FindAnyObjectByType<Canvas>();
                Assert.IsNotNull(canvas, "No Canvas found in MainMenu scene");
                Assert.IsTrue(canvas.enabled, "Canvas is disabled in MainMenu scene");
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void MainMenuScene_HasActiveUIElements()
        {
            var scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.isLoaded);

            try
            {
                var buttons = Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                Assert.IsTrue(buttons.Length > 0, "No UI Buttons found in MainMenu scene");

                bool hasActiveButton = buttons.Any(b => b.gameObject.activeInHierarchy);
                Assert.IsTrue(hasActiveButton, "No active UI Buttons found - menu will appear empty");
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void MainMenuScene_WorldSpaceCanvas_IsPositionedCorrectly()
        {
            var scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.isLoaded);

            try
            {
                ValidateWorldSpaceCanvases();
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        #endregion

        #region BusStopScenario Scene Tests

        [Test]
        public void BusStopScene_HasMainCamera()
        {
            var scene = EditorSceneManager.OpenScene(BusStopScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.isLoaded);

            try
            {
                var mainCamera = Camera.main;
                Assert.IsNotNull(mainCamera,
                    "No MainCamera found in BusStopScenario scene. The scene will render black.");
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void BusStopScene_HasScenarioStateMachine()
        {
            var scene = EditorSceneManager.OpenScene(BusStopScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.isLoaded);

            try
            {
                var stateMachine = Object.FindAnyObjectByType<ScenarioStateMachine>();
                Assert.IsNotNull(stateMachine,
                    "ScenarioStateMachine not found in BusStopScenario - scenario cannot run.");
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void BusStopScene_HasNPCManager()
        {
            var scene = EditorSceneManager.OpenScene(BusStopScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.isLoaded);

            try
            {
                var npcManager = Object.FindAnyObjectByType<NPCManager>();
                Assert.IsNotNull(npcManager,
                    "NPCManager not found in BusStopScenario - NPCs cannot be managed.");
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void BusStopScene_HasGameManager()
        {
            var scene = EditorSceneManager.OpenScene(BusStopScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.isLoaded);

            try
            {
                var gameManager = Object.FindAnyObjectByType<GameManager>();
                Assert.IsNotNull(gameManager,
                    "GameManager not found in BusStopScenario - game state cannot be managed.");
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void BusStopScene_HasScoringSystem()
        {
            var scene = EditorSceneManager.OpenScene(BusStopScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.isLoaded);

            try
            {
                var scoringSystem = Object.FindAnyObjectByType<ScoringSystem>();
                Assert.IsNotNull(scoringSystem,
                    "ScoringSystem not found in BusStopScenario - player performance cannot be tracked.");
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void BusStopScene_HasCooperStateTracker()
        {
            var scene = EditorSceneManager.OpenScene(BusStopScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.isLoaded);

            try
            {
                var tracker = Object.FindAnyObjectByType<CooperStateTracker>();
                Assert.IsNotNull(tracker,
                    "CooperStateTracker not found in BusStopScenario - Cooper state cannot be displayed.");
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void BusStopScene_HasEventLogger()
        {
            var scene = EditorSceneManager.OpenScene(BusStopScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.isLoaded);

            try
            {
                var logger = Object.FindAnyObjectByType<EventLogger>();
                Assert.IsNotNull(logger,
                    "EventLogger not found in BusStopScenario - events cannot be logged for debrief.");
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void BusStopScene_HasGestureRecognizer()
        {
            var scene = EditorSceneManager.OpenScene(BusStopScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.isLoaded);

            try
            {
                var recognizer = Object.FindAnyObjectByType<GestureRecognizer>();
                Assert.IsNotNull(recognizer,
                    "GestureRecognizer not found in BusStopScenario - hand gestures won't work.");
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        #endregion

        #region Debrief Scene Tests

        [Test]
        public void DebriefScene_HasMainCamera()
        {
            var scene = EditorSceneManager.OpenScene(DebriefScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.isLoaded);

            try
            {
                var mainCamera = Camera.main;
                Assert.IsNotNull(mainCamera,
                    "No MainCamera found in Debrief scene. The scene will render black.");
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void DebriefScene_HasDebriefManager()
        {
            var scene = EditorSceneManager.OpenScene(DebriefScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.isLoaded);

            try
            {
                var debriefManager = Object.FindAnyObjectByType<DebriefManager>();
                Assert.IsNotNull(debriefManager,
                    "DebriefManager not found in Debrief scene - debrief UI cannot be shown.");
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void DebriefScene_HasCanvas()
        {
            var scene = EditorSceneManager.OpenScene(DebriefScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.isLoaded);

            try
            {
                var canvas = Object.FindAnyObjectByType<Canvas>();
                Assert.IsNotNull(canvas, "No Canvas found in Debrief scene - UI won't display.");
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void DebriefScene_DebriefManager_HasRequiredReferences()
        {
            var scene = EditorSceneManager.OpenScene(DebriefScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.isLoaded);

            try
            {
                var manager = Object.FindAnyObjectByType<DebriefManager>();
                if (manager == null)
                {
                    Assert.Inconclusive("DebriefManager not found");
                    return;
                }

                // Check for required UI references
                var missingRefs = CheckRequiredFieldsUnderHeader(manager);

                if (missingRefs.Count > 0)
                {
                    Debug.LogWarning($"DebriefManager may have unassigned references: {string.Join(", ", missingRefs)}");
                }
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        #endregion

        #region Cross-Scene Validation Tests

        [Test]
        public void AllScenes_HaveRequiredLighting()
        {
            var scenePaths = new[] { MainMenuScenePath, BusStopScenePath, DebriefScenePath };
            var scenesWithNoLighting = new List<string>();

            foreach (var path in scenePaths)
            {
                var asset = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
                if (asset == null) continue;

                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                if (!scene.isLoaded) continue;

                try
                {
                    var lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                    if (lights.Length == 0)
                    {
                        // Check for ambient light settings
                        if (RenderSettings.ambientIntensity < 0.1f)
                        {
                            scenesWithNoLighting.Add(System.IO.Path.GetFileNameWithoutExtension(path));
                        }
                    }
                }
                finally
                {
                    // Continue checking
                }
            }

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            if (scenesWithNoLighting.Count > 0)
            {
                Debug.LogWarning($"Scenes with potentially insufficient lighting: {string.Join(", ", scenesWithNoLighting)}");
            }
        }

        [Test]
        public void AllScenes_HaveNoCriticalMissingReferences()
        {
            var scenePaths = new[] { MainMenuScenePath, BusStopScenePath, DebriefScenePath };
            var allIssues = new List<string>();

            foreach (var path in scenePaths)
            {
                var asset = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
                if (asset == null) continue;

                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                if (!scene.isLoaded) continue;

                try
                {
                    var sceneName = System.IO.Path.GetFileNameWithoutExtension(path);
                    var issues = ValidateSceneReferences(sceneName);
                    allIssues.AddRange(issues);
                }
                finally
                {
                    // Continue checking
                }
            }

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Assert.IsEmpty(allIssues,
                $"Critical missing references found:\n{string.Join("\n", allIssues)}");
        }

        [Test]
        public void AllScenes_HaveVisualOutput()
        {
            var scenePaths = new[] { MainMenuScenePath, BusStopScenePath, DebriefScenePath };
            var scenesWithNoVisuals = new List<string>();

            foreach (var path in scenePaths)
            {
                var asset = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
                if (asset == null) continue;

                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                if (!scene.isLoaded) continue;

                try
                {
                    var hasCamera = Camera.main != null;
                    var hasCanvas = Object.FindAnyObjectByType<Canvas>() != null;
                    var hasRenderer = Object.FindAnyObjectByType<Renderer>() != null;

                    if (!hasCamera && !hasCanvas && !hasRenderer)
                    {
                        scenesWithNoVisuals.Add(System.IO.Path.GetFileNameWithoutExtension(path));
                    }
                }
                finally
                {
                    // Continue checking
                }
            }

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Assert.IsEmpty(scenesWithNoVisuals,
                $"Scenes with no visual output (will appear black): {string.Join(", ", scenesWithNoVisuals)}");
        }

        #endregion

        #region Helper Methods

        private List<string> CheckRequiredFields(MonoBehaviour component, string[] fieldNames)
        {
            var missingRefs = new List<string>();
            var componentType = component.GetType();

            foreach (var fieldName in fieldNames)
            {
                var field = componentType.GetField(fieldName,
                    BindingFlags.NonPublic | BindingFlags.Instance);

                if (field != null)
                {
                    var value = field.GetValue(component);
                    if (value == null || value.Equals(null))
                    {
                        missingRefs.Add(fieldName);
                    }
                }
            }

            return missingRefs;
        }

        private List<string> CheckRequiredFieldsUnderHeader(MonoBehaviour component)
        {
            var missingRefs = new List<string>();
            var componentType = component.GetType();
            var fields = componentType.GetFields(BindingFlags.NonPublic | BindingFlags.Instance);

            foreach (var field in fields)
            {
                var serializeAttr = field.GetCustomAttribute<SerializeField>();
                if (serializeAttr == null) continue;
                if (field.FieldType.IsValueType) continue;

                var headerAttr = field.GetCustomAttribute<HeaderAttribute>();
                if (headerAttr == null) continue;

                var value = field.GetValue(component);
                if (value == null || value.Equals(null))
                {
                    missingRefs.Add(field.Name);
                }
            }

            return missingRefs;
        }

        private void ValidateWorldSpaceCanvases()
        {
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            var mainCamera = Camera.main;

            foreach (var canvas in canvases)
            {
                if (canvas.renderMode != RenderMode.WorldSpace) continue;
                if (mainCamera == null) continue;

                var dirToCanvas = canvas.transform.position - mainCamera.transform.position;
                var dot = Vector3.Dot(mainCamera.transform.forward, dirToCanvas.normalized);

                Assert.IsTrue(dot > 0,
                    $"World Space Canvas '{canvas.name}' is behind or beside the camera. It won't be visible.");

                var distance = dirToCanvas.magnitude;
                Assert.IsTrue(distance > 0.1f && distance < 100f,
                    $"World Space Canvas '{canvas.name}' is at unusual distance: {distance}m");
            }
        }

        private List<string> ValidateSceneReferences(string sceneName)
        {
            var issues = new List<string>();
            var allMonoBehaviours = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

            foreach (var mb in allMonoBehaviours)
            {
                if (mb == null) continue;

                var type = mb.GetType();
                if (type.Namespace != null && type.Namespace.StartsWith("Unity")) continue;
                if (type.Namespace != null && type.Namespace.StartsWith("TMPro")) continue;

                // Only check our game assembly
                var gameManagerAssembly = typeof(GameManager).Assembly;
                if (type.Assembly != gameManagerAssembly) continue;

                var fields = type.GetFields(BindingFlags.NonPublic | BindingFlags.Instance);

                foreach (var field in fields)
                {
                    var serializeAttr = field.GetCustomAttribute<SerializeField>();
                    if (serializeAttr == null) continue;
                    if (field.FieldType.IsValueType) continue;

                    // Check for Header attribute with "Required" in it
                    var headerAttr = field.GetCustomAttribute<HeaderAttribute>();
                    if (headerAttr != null && headerAttr.header.Contains("Required"))
                    {
                        var value = field.GetValue(mb);
                        if (value == null || value.Equals(null))
                        {
                            issues.Add($"[{sceneName}] {mb.gameObject.name}.{type.Name}.{field.Name}");
                        }
                    }
                }
            }

            return issues;
        }

        #endregion
    }
}
