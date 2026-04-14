using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace StandGuard.Tests.PlayMode
{
    /// <summary>
    /// Play Mode tests for NPCManager.
    /// Tests NPC tracking and lifecycle.
    /// </summary>
    public class NPCManagerTests
    {
        private GameObject testObject;
        private NPCManager npcManager;

        [SetUp]
        public void SetUp()
        {
            // Clear any existing NPCManager
            var existing = Object.FindAnyObjectByType<NPCManager>();
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            // Create test NPCManager
            testObject = new GameObject("TestNPCManager");
            npcManager = testObject.AddComponent<NPCManager>();
        }

        [TearDown]
        public void TearDown()
        {
            if (testObject != null)
            {
                Object.DestroyImmediate(testObject);
            }
            EventBus.Clear();
        }

        [Test]
        public void Singleton_Instance_IsSet()
        {
            Assert.IsNotNull(NPCManager.Instance);
            Assert.AreEqual(npcManager, NPCManager.Instance);
        }

        [Test]
        public void ActiveNPCs_InitiallyEmpty()
        {
            Assert.IsNotNull(npcManager.ActiveNPCs);
            Assert.AreEqual(0, npcManager.ActiveNPCs.Count);
        }

        [UnityTest]
        public IEnumerator GetAllOfType_WithNoNPCs_ReturnsEmptyList()
        {
            // Act
            var pedestrians = npcManager.GetAllOfType(NPCType.Pedestrian);
            yield return null;

            // Assert
            Assert.IsNotNull(pedestrians);
            Assert.AreEqual(0, pedestrians.Count);
        }

        [UnityTest]
        public IEnumerator DespawnAll_WithNoNPCs_DoesNotThrow()
        {
            // Act & Assert - Should not throw
            Assert.DoesNotThrow(() => npcManager.DespawnAll());
            yield return null;
        }

        [UnityTest]
        public IEnumerator GetNPCsInRadius_WithNoNPCs_ReturnsEmptyList()
        {
            // Act
            var npcsInRadius = npcManager.GetNPCsInRadius(10f);
            yield return null;

            // Assert
            Assert.IsNotNull(npcsInRadius);
            Assert.AreEqual(0, npcsInRadius.Count);
        }

        [UnityTest]
        public IEnumerator FindSceneNPCs_WithNoNPCs_DoesNotThrow()
        {
            // Act & Assert - Should not throw
            Assert.DoesNotThrow(() => npcManager.FindSceneNPCs());
            yield return null;

            Assert.AreEqual(0, npcManager.ActiveNPCs.Count);
        }
    }
}
