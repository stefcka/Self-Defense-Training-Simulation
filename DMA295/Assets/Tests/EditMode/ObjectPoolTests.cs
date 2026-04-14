using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;

namespace StandGuard.Tests.EditMode
{
    /// <summary>
    /// EditMode tests for ObjectPool system.
    /// Covers acceptance criteria from issue #9.
    /// </summary>
    public class ObjectPoolTests
    {
        private GameObject testPrefab;
        private Transform poolContainer;

        [SetUp]
        public void SetUp()
        {
            // Create a test prefab
            testPrefab = new GameObject("TestPrefab");
            testPrefab.AddComponent<TestPoolableComponent>();

            // Create container
            poolContainer = new GameObject("PoolContainer").transform;
        }

        [TearDown]
        public void TearDown()
        {
            if (testPrefab != null)
                Object.DestroyImmediate(testPrefab);
            if (poolContainer != null)
                Object.DestroyImmediate(poolContainer.gameObject);
        }

        #region Pool Creation Tests

        [Test]
        public void ObjectPool_CreatesWithInitialSize()
        {
            var pool = new ObjectPool<TestPoolableComponent>(
                testPrefab,
                poolContainer,
                initialSize: 5
            );

            Assert.AreEqual(5, pool.CountAvailable);
            Assert.AreEqual(0, pool.CountInUse);
            Assert.AreEqual(5, pool.CountTotal);
        }

        [Test]
        public void ObjectPool_PreWarm_IncreasesPoolSize()
        {
            var pool = new ObjectPool<TestPoolableComponent>(
                testPrefab,
                poolContainer,
                initialSize: 2
            );

            pool.PreWarm(3);

            Assert.AreEqual(5, pool.CountAvailable);
        }

        #endregion

        #region Get/Release Tests

        [Test]
        public void ObjectPool_Get_ReturnsObject()
        {
            var pool = new ObjectPool<TestPoolableComponent>(
                testPrefab,
                poolContainer,
                initialSize: 1
            );

            var obj = pool.Get();

            Assert.IsNotNull(obj);
            Assert.IsTrue(obj.gameObject.activeSelf);
            Assert.AreEqual(1, pool.CountInUse);
            Assert.AreEqual(0, pool.CountAvailable);
        }

        [Test]
        public void ObjectPool_Get_SetsPositionAndRotation()
        {
            var pool = new ObjectPool<TestPoolableComponent>(
                testPrefab,
                poolContainer,
                initialSize: 1
            );

            Vector3 expectedPos = new Vector3(1, 2, 3);
            Quaternion expectedRot = Quaternion.Euler(0, 90, 0);

            var obj = pool.Get(expectedPos, expectedRot);

            Assert.AreEqual(expectedPos, obj.transform.position);
            Assert.AreEqual(expectedRot.eulerAngles.y, obj.transform.rotation.eulerAngles.y, 0.1f);
        }

        [Test]
        public void ObjectPool_Release_ReturnsObjectToPool()
        {
            var pool = new ObjectPool<TestPoolableComponent>(
                testPrefab,
                poolContainer,
                initialSize: 1
            );

            var obj = pool.Get();
            pool.Release(obj);

            Assert.IsFalse(obj.gameObject.activeSelf);
            Assert.AreEqual(0, pool.CountInUse);
            Assert.AreEqual(1, pool.CountAvailable);
        }

        [Test]
        public void ObjectPool_ReleaseAll_ReturnsAllObjects()
        {
            var pool = new ObjectPool<TestPoolableComponent>(
                testPrefab,
                poolContainer,
                initialSize: 5
            );

            // Get all objects
            var objects = new List<TestPoolableComponent>();
            for (int i = 0; i < 5; i++)
            {
                objects.Add(pool.Get());
            }

            Assert.AreEqual(5, pool.CountInUse);

            pool.ReleaseAll();

            Assert.AreEqual(0, pool.CountInUse);
            Assert.AreEqual(5, pool.CountAvailable);
        }

        #endregion

        #region Auto-Expansion Tests

        [Test]
        public void ObjectPool_AutoExpands_WhenEmpty()
        {
            var pool = new ObjectPool<TestPoolableComponent>(
                testPrefab,
                poolContainer,
                initialSize: 1,
                autoExpand: true
            );

            var obj1 = pool.Get();
            var obj2 = pool.Get(); // Should auto-expand

            Assert.IsNotNull(obj2);
            Assert.AreEqual(2, pool.CountInUse);
        }

        [Test]
        public void ObjectPool_RespectsMaxSize()
        {
            var pool = new ObjectPool<TestPoolableComponent>(
                testPrefab,
                poolContainer,
                initialSize: 1,
                maxSize: 2,
                autoExpand: true
            );

            var obj1 = pool.Get();
            var obj2 = pool.Get();
            var obj3 = pool.Get(); // Should return null

            Assert.IsNotNull(obj1);
            Assert.IsNotNull(obj2);
            Assert.IsNull(obj3);
        }

        [Test]
        public void ObjectPool_NoAutoExpand_ReturnsNull()
        {
            var pool = new ObjectPool<TestPoolableComponent>(
                testPrefab,
                poolContainer,
                initialSize: 1,
                autoExpand: false
            );

            var obj1 = pool.Get();
            var obj2 = pool.Get();

            Assert.IsNotNull(obj1);
            Assert.IsNull(obj2);
        }

        #endregion

        #region Callback Tests

        [Test]
        public void ObjectPool_OnGet_CallbackInvoked()
        {
            int getCallCount = 0;

            var pool = new ObjectPool<TestPoolableComponent>(
                testPrefab,
                poolContainer,
                initialSize: 1,
                onGet: (obj) => getCallCount++
            );

            pool.Get();

            Assert.AreEqual(1, getCallCount);
        }

        [Test]
        public void ObjectPool_OnRelease_CallbackInvoked()
        {
            int releaseCallCount = 0;

            var pool = new ObjectPool<TestPoolableComponent>(
                testPrefab,
                poolContainer,
                initialSize: 1,
                onRelease: (obj) => releaseCallCount++
            );

            var obj = pool.Get();
            pool.Release(obj);

            Assert.AreEqual(1, releaseCallCount);
        }

        #endregion

        #region Clear Tests

        [Test]
        public void ObjectPool_Clear_DestroysAllObjects()
        {
            var pool = new ObjectPool<TestPoolableComponent>(
                testPrefab,
                poolContainer,
                initialSize: 3
            );

            var obj = pool.Get();

            pool.Clear();

            Assert.AreEqual(0, pool.CountTotal);
            Assert.AreEqual(0, pool.CountAvailable);
            Assert.AreEqual(0, pool.CountInUse);
        }

        #endregion

        #region IPoolable Tests

        [Test]
        public void ObjectPool_IPoolable_OnSpawnCalled()
        {
            var pool = new ObjectPool<TestPoolableComponent>(
                testPrefab,
                poolContainer,
                initialSize: 1,
                onGet: (obj) => obj.OnSpawn()
            );

            var obj = pool.Get();

            Assert.IsTrue(obj.WasSpawned);
        }

        [Test]
        public void ObjectPool_IPoolable_OnDespawnCalled()
        {
            var pool = new ObjectPool<TestPoolableComponent>(
                testPrefab,
                poolContainer,
                initialSize: 1,
                onRelease: (obj) => obj.OnDespawn()
            );

            var obj = pool.Get();
            pool.Release(obj);

            Assert.IsTrue(obj.WasDespawned);
        }

        #endregion
    }

    /// <summary>
    /// Test component that implements IPoolable.
    /// </summary>
    public class TestPoolableComponent : MonoBehaviour, IPoolable
    {
        public bool WasSpawned { get; private set; }
        public bool WasDespawned { get; private set; }

        public void OnSpawn()
        {
            WasSpawned = true;
            WasDespawned = false;
        }

        public void OnDespawn()
        {
            WasDespawned = true;
        }

        public void ResetFlags()
        {
            WasSpawned = false;
            WasDespawned = false;
        }
    }
}
