using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace StandGuard.Tests.PlayMode
{
    /// <summary>
    /// Play Mode tests for GameManager.
    /// Tests singleton behavior, pause/resume functionality.
    /// </summary>
    public class GameManagerTests
    {
        private GameObject testObject;
        private GameManager gameManager;
        private float originalTimeScale;

        [SetUp]
        public void SetUp()
        {
            // Store original time scale
            originalTimeScale = Time.timeScale;

            // Clear any existing GameManager
            var existing = Object.FindAnyObjectByType<GameManager>();
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            // Create test GameManager
            testObject = new GameObject("TestGameManager");
            gameManager = testObject.AddComponent<GameManager>();
        }

        [TearDown]
        public void TearDown()
        {
            // Restore time scale
            Time.timeScale = originalTimeScale;

            if (testObject != null)
            {
                Object.DestroyImmediate(testObject);
            }
            EventBus.Clear();
        }

        [Test]
        public void Singleton_Instance_IsSet()
        {
            Assert.IsNotNull(GameManager.Instance);
            Assert.AreEqual(gameManager, GameManager.Instance);
        }

        [Test]
        public void Singleton_SecondInstance_IsDestroyed()
        {
            // Arrange
            var secondObject = new GameObject("SecondGameManager");
            var secondManager = secondObject.AddComponent<GameManager>();

            // Allow Awake to run
            // The second manager should destroy itself

            // Assert - should still have original instance
            Assert.AreEqual(gameManager, GameManager.Instance);

            // Cleanup
            if (secondObject != null)
                Object.DestroyImmediate(secondObject);
        }

        [UnityTest]
        public IEnumerator PauseGame_SetsTimeScaleToZero()
        {
            // Arrange
            Time.timeScale = 1f;

            // Act
            gameManager.PauseGame();
            yield return null;

            // Assert
            Assert.AreEqual(0f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator ResumeGame_RestoresTimeScale()
        {
            // Arrange
            Time.timeScale = 1f;
            gameManager.PauseGame();
            yield return null;

            // Act
            gameManager.ResumeGame();
            yield return null;

            // Assert
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator IsPaused_ReflectsState()
        {
            // Arrange
            Assert.IsFalse(gameManager.IsPaused);

            // Act & Assert
            gameManager.PauseGame();
            yield return null;
            Assert.IsTrue(gameManager.IsPaused);

            gameManager.ResumeGame();
            yield return null;
            Assert.IsFalse(gameManager.IsPaused);
        }

        [UnityTest]
        public IEnumerator PauseGame_PublishesEvent()
        {
            // Arrange
            bool eventReceived = false;
            EventBus.Subscribe<GamePausedEvent>(e => eventReceived = true);

            // Act
            gameManager.PauseGame();
            yield return null;

            // Assert
            Assert.IsTrue(eventReceived);
        }

        [UnityTest]
        public IEnumerator ResumeGame_PublishesEvent()
        {
            // Arrange
            gameManager.PauseGame();
            yield return null;

            bool eventReceived = false;
            EventBus.Subscribe<GameResumedEvent>(e => eventReceived = true);

            // Act
            gameManager.ResumeGame();
            yield return null;

            // Assert
            Assert.IsTrue(eventReceived);
        }

        [UnityTest]
        public IEnumerator TogglePause_TogglesPauseState()
        {
            // Arrange
            Assert.IsFalse(gameManager.IsPaused);

            // Act & Assert - First toggle pauses
            gameManager.TogglePause();
            yield return null;
            Assert.IsTrue(gameManager.IsPaused);

            // Second toggle resumes
            gameManager.TogglePause();
            yield return null;
            Assert.IsFalse(gameManager.IsPaused);
        }
    }
}
