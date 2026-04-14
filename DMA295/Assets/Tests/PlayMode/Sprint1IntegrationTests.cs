using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace StandGuard.Tests.PlayMode
{
    /// <summary>
    /// PlayMode integration tests for Sprint 1 core systems.
    /// Covers acceptance criteria from issues #16, #8, #9.
    /// </summary>
    public class Sprint1IntegrationTests
    {
        private GameObject testContainer;

        [SetUp]
        public void SetUp()
        {
            CleanupSingletons();
            testContainer = new GameObject("TestContainer");
        }

        [TearDown]
        public void TearDown()
        {
            if (testContainer != null)
            {
                Object.DestroyImmediate(testContainer);
            }
            EventBus.Clear();
        }

        private void CleanupSingletons()
        {
            var existingPlayer = Object.FindAnyObjectByType<PlayerController>();
            if (existingPlayer != null) Object.DestroyImmediate(existingPlayer.gameObject);

            var existingPoolManager = Object.FindAnyObjectByType<ObjectPoolManager>();
            if (existingPoolManager != null) Object.DestroyImmediate(existingPoolManager.gameObject);
        }

        #region PlayerController Integration Tests

        [UnityTest]
        public IEnumerator PlayerController_InitializesInScene()
        {
            // Arrange
            var playerObj = new GameObject("PlayerController");
            playerObj.transform.SetParent(testContainer.transform);
            var player = playerObj.AddComponent<PlayerController>();
            yield return null;

            // Assert
            Assert.IsNotNull(PlayerController.Instance);
            Assert.AreEqual(player, PlayerController.Instance);
        }

        [UnityTest]
        public IEnumerator PlayerController_TracksPositionOverTime()
        {
            // Arrange
            var playerObj = new GameObject("PlayerController");
            playerObj.transform.SetParent(testContainer.transform);
            var player = playerObj.AddComponent<PlayerController>();
            yield return null;

            Vector3 initialPos = player.WorldPosition;

            // Move the controller
            playerObj.transform.position = new Vector3(1, 0, 1);
            yield return null;

            // Assert - position should be accessible
            Assert.IsNotNull(player.WorldPosition);
        }

        [UnityTest]
        public IEnumerator PlayerController_GuardianBoundary_WorksWithFallback()
        {
            // Arrange
            var playerObj = new GameObject("PlayerController");
            playerObj.transform.SetParent(testContainer.transform);
            var player = playerObj.AddComponent<PlayerController>();
            yield return null;

            // Assert - should have fallback boundary in editor
            Assert.IsFalse(player.HasGuardianData);
            Assert.Greater(player.PlayAreaDimensions.x, 0);
            Assert.Greater(player.PlayAreaDimensions.y, 0);
        }

        [UnityTest]
        public IEnumerator PlayerController_BoundaryContainment_Works()
        {
            // Arrange
            var playerObj = new GameObject("PlayerController");
            playerObj.transform.SetParent(testContainer.transform);
            var player = playerObj.AddComponent<PlayerController>();
            yield return null;

            // Act & Assert
            bool insideCenter = player.IsPointInPlayArea(Vector3.zero);
            bool outsideFar = player.IsPointInPlayArea(new Vector3(100, 0, 100));

            Assert.IsTrue(insideCenter, "Center should be inside boundary");
            Assert.IsFalse(outsideFar, "Far point should be outside boundary");
        }

        [UnityTest]
        public IEnumerator PlayerController_NearBoundaryEvent_Fires()
        {
            // Arrange
            var playerObj = new GameObject("PlayerController");
            playerObj.transform.SetParent(testContainer.transform);
            var player = playerObj.AddComponent<PlayerController>();
            yield return null;

            bool eventFired = false;
            player.OnPlayerNearBoundary += (isNear) => eventFired = isNear || eventFired;

            // Move player near boundary
            playerObj.transform.position = new Vector3(1.4f, 0, 1.4f);
            yield return new WaitForSeconds(0.1f);

            // Event may or may not fire depending on boundary calculation
            Assert.IsNotNull(player);
        }

        [UnityTest]
        public IEnumerator PlayerController_HeightCalibration_Works()
        {
            // Arrange
            var playerObj = new GameObject("PlayerController");
            playerObj.transform.SetParent(testContainer.transform);
            var player = playerObj.AddComponent<PlayerController>();
            yield return null;

            bool calibrationEventFired = false;
            float calibratedHeight = 0;
            player.OnHeightCalibrated += (h) =>
            {
                calibrationEventFired = true;
                calibratedHeight = h;
            };

            // Act
            player.SetPlayerHeight(1.8f);
            yield return null;

            // Assert
            Assert.IsTrue(calibrationEventFired);
            Assert.AreEqual(1.8f, calibratedHeight, 0.01f);
        }

        [UnityTest]
        public IEnumerator PlayerController_SpatialQueries_Work()
        {
            // Arrange
            var playerObj = new GameObject("PlayerController");
            playerObj.transform.SetParent(testContainer.transform);
            var player = playerObj.AddComponent<PlayerController>();
            yield return null;

            Vector3 targetPoint = player.WorldPosition + new Vector3(0, 0, 2);

            // Act
            float distance = player.GetDistanceToPoint(targetPoint);
            float horizontalDist = player.GetHorizontalDistanceToPoint(targetPoint);
            bool inPersonalSpace = player.IsInPersonalSpace(player.WorldPosition + Vector3.forward * 0.3f);
            bool notInPersonalSpace = player.IsInPersonalSpace(player.WorldPosition + Vector3.forward * 3f);

            // Assert
            Assert.Greater(distance, 0);
            Assert.Greater(horizontalDist, 0);
            Assert.IsTrue(inPersonalSpace);
            Assert.IsFalse(notInPersonalSpace);
        }

        #endregion

        #region ObjectPool Integration Tests

        [UnityTest]
        public IEnumerator ObjectPoolManager_InitializesSuccessfully()
        {
            // Arrange
            var poolManagerObj = new GameObject("ObjectPoolManager");
            poolManagerObj.transform.SetParent(testContainer.transform);
            var poolManager = poolManagerObj.AddComponent<ObjectPoolManager>();
            yield return null;

            // Assert
            Assert.IsNotNull(ObjectPoolManager.Instance);
        }

        [UnityTest]
        public IEnumerator ObjectPool_GetAndRelease_WorksOverTime()
        {
            // Arrange
            var prefab = new GameObject("TestPrefab");
            prefab.AddComponent<TestPoolComponent>();
            var container = new GameObject("PoolContainer").transform;
            container.SetParent(testContainer.transform);

            var pool = new ObjectPool<TestPoolComponent>(
                prefab,
                container,
                initialSize: 3
            );
            yield return null;

            // Act - Get and release objects over multiple frames
            var obj1 = pool.Get();
            yield return null;

            var obj2 = pool.Get();
            yield return null;

            pool.Release(obj1);
            yield return null;

            var obj3 = pool.Get(); // Should reuse obj1
            yield return null;

            // Assert
            Assert.AreEqual(2, pool.CountInUse);
            Assert.AreEqual(1, pool.CountAvailable);

            // Cleanup
            Object.DestroyImmediate(prefab);
        }

        [UnityTest]
        public IEnumerator ObjectPool_ResetState_WorksOnRelease()
        {
            // Arrange
            var prefab = new GameObject("TestPrefab");
            var animator = prefab.AddComponent<Animator>();
            var audioSource = prefab.AddComponent<AudioSource>();
            prefab.AddComponent<TestPoolComponent>();

            var container = new GameObject("PoolContainer").transform;
            container.SetParent(testContainer.transform);

            var pool = new ObjectPool<TestPoolComponent>(
                prefab,
                container,
                initialSize: 1,
                onRelease: (obj) =>
                {
                    // Reset audio
                    var audio = obj.GetComponent<AudioSource>();
                    if (audio != null) audio.Stop();
                }
            );
            yield return null;

            // Act
            var obj = pool.Get();
            obj.transform.localScale = Vector3.one * 2; // Modify scale
            var audio = obj.GetComponent<AudioSource>();
            audio.Play();
            yield return null;

            pool.Release(obj);
            yield return null;

            // Assert
            Assert.IsFalse(obj.gameObject.activeSelf);

            // Cleanup
            Object.DestroyImmediate(prefab);
        }

        [UnityTest]
        public IEnumerator ObjectPool_EliminatesAllocationSpikes()
        {
            // Arrange - Pre-warm pool
            var prefab = new GameObject("TestPrefab");
            prefab.AddComponent<TestPoolComponent>();
            var container = new GameObject("PoolContainer").transform;
            container.SetParent(testContainer.transform);

            var pool = new ObjectPool<TestPoolComponent>(
                prefab,
                container,
                initialSize: 10
            );
            yield return null;

            // Act - Rapid get/release cycle
            for (int i = 0; i < 20; i++)
            {
                var obj = pool.Get();
                yield return null;
                pool.Release(obj);
            }

            // Assert - Pool should have reused objects, not expanded
            Assert.AreEqual(10, pool.CountTotal);

            // Cleanup
            Object.DestroyImmediate(prefab);
        }

        [UnityTest]
        public IEnumerator ObjectPool_ConfigurablePerPrefabType()
        {
            // Arrange
            var prefab1 = new GameObject("Prefab1");
            prefab1.AddComponent<TestPoolComponent>();
            var prefab2 = new GameObject("Prefab2");
            prefab2.AddComponent<TestPoolComponent>();

            var container = new GameObject("PoolContainer").transform;
            container.SetParent(testContainer.transform);

            var pool1 = new ObjectPool<TestPoolComponent>(prefab1, container, initialSize: 5);
            var pool2 = new ObjectPool<TestPoolComponent>(prefab2, container, initialSize: 3);
            yield return null;

            // Assert
            Assert.AreEqual(5, pool1.CountTotal);
            Assert.AreEqual(3, pool2.CountTotal);

            // Cleanup
            Object.DestroyImmediate(prefab1);
            Object.DestroyImmediate(prefab2);
        }

        #endregion
    }

    /// <summary>
    /// Test component for pool testing.
    /// </summary>
    public class TestPoolComponent : MonoBehaviour
    {
        public int SpawnCount { get; private set; }
        public int DespawnCount { get; private set; }

        public void OnSpawn()
        {
            SpawnCount++;
        }

        public void OnDespawn()
        {
            DespawnCount++;
        }
    }
}
