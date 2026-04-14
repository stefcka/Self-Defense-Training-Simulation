using NUnit.Framework;
using UnityEngine;

namespace StandGuard.Tests.EditMode
{
    /// <summary>
    /// EditMode tests for scenario flow components.
    /// Covers acceptance criteria from issues #55, #56, #97.
    /// </summary>
    public class ScenarioFlowTests
    {
        #region PostIncidentFlowManager Tests

        [Test]
        public void PostIncidentFlowManager_CreatesInstance()
        {
            var obj = new GameObject("PostIncidentFlowManager");
            var manager = obj.AddComponent<PostIncidentFlowManager>();

            Assert.IsNotNull(PostIncidentFlowManager.Instance);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void PostIncidentFlowManager_CurrentPhase_DefaultsToNone()
        {
            var obj = new GameObject("PostIncidentFlowManager");
            var manager = obj.AddComponent<PostIncidentFlowManager>();

            Assert.AreEqual(PostIncidentFlowManager.PostIncidentPhase.None, manager.CurrentPhase);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void PostIncidentFlowManager_IsActive_DefaultsToFalse()
        {
            var obj = new GameObject("PostIncidentFlowManager");
            var manager = obj.AddComponent<PostIncidentFlowManager>();

            Assert.IsFalse(manager.IsActive);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void PostIncidentFlowManager_RecordSupportInteraction_DoesNotThrow()
        {
            var obj = new GameObject("PostIncidentFlowManager");
            var manager = obj.AddComponent<PostIncidentFlowManager>();

            Assert.DoesNotThrow(() => manager.RecordSupportInteraction("TestInteraction"));

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void PostIncidentPhase_HasExpectedValues()
        {
            // Verify enum has all expected phases
            Assert.IsTrue(System.Enum.IsDefined(typeof(PostIncidentFlowManager.PostIncidentPhase), "None"));
            Assert.IsTrue(System.Enum.IsDefined(typeof(PostIncidentFlowManager.PostIncidentPhase), "Aftermath"));
            Assert.IsTrue(System.Enum.IsDefined(typeof(PostIncidentFlowManager.PostIncidentPhase), "Recovery"));
            Assert.IsTrue(System.Enum.IsDefined(typeof(PostIncidentFlowManager.PostIncidentPhase), "Resolution"));
        }

        [Test]
        public void IncidentOutcome_HasExpectedValues()
        {
            // Verify enum has all expected outcomes
            Assert.IsTrue(System.Enum.IsDefined(typeof(PostIncidentFlowManager.IncidentOutcome), "Unknown"));
            Assert.IsTrue(System.Enum.IsDefined(typeof(PostIncidentFlowManager.IncidentOutcome), "PhysicalConfrontation"));
            Assert.IsTrue(System.Enum.IsDefined(typeof(PostIncidentFlowManager.IncidentOutcome), "VerbalDeEscalation"));
            Assert.IsTrue(System.Enum.IsDefined(typeof(PostIncidentFlowManager.IncidentOutcome), "CriminalFled"));
            Assert.IsTrue(System.Enum.IsDefined(typeof(PostIncidentFlowManager.IncidentOutcome), "PlayerFled"));
        }

        #endregion

        #region BusArrivalManager Tests

        [Test]
        public void BusArrivalManager_CreatesInstance()
        {
            var obj = new GameObject("BusArrivalManager");
            var manager = obj.AddComponent<BusArrivalManager>();

            Assert.IsNotNull(BusArrivalManager.Instance);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void BusArrivalManager_CurrentPhase_DefaultsToNone()
        {
            var obj = new GameObject("BusArrivalManager");
            var manager = obj.AddComponent<BusArrivalManager>();

            Assert.AreEqual(BusArrivalManager.BusArrivalPhase.None, manager.CurrentPhase);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void BusArrivalManager_HasPlayerBoarded_DefaultsToFalse()
        {
            var obj = new GameObject("BusArrivalManager");
            var manager = obj.AddComponent<BusArrivalManager>();

            Assert.IsFalse(manager.HasPlayerBoarded);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void BusArrivalManager_TimeWaiting_DefaultsToZero()
        {
            var obj = new GameObject("BusArrivalManager");
            var manager = obj.AddComponent<BusArrivalManager>();

            Assert.AreEqual(0f, manager.TimeWaiting, 0.01f);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void BusArrivalPhase_HasExpectedValues()
        {
            // Verify enum has all expected phases
            Assert.IsTrue(System.Enum.IsDefined(typeof(BusArrivalManager.BusArrivalPhase), "None"));
            Assert.IsTrue(System.Enum.IsDefined(typeof(BusArrivalManager.BusArrivalPhase), "Approaching"));
            Assert.IsTrue(System.Enum.IsDefined(typeof(BusArrivalManager.BusArrivalPhase), "Stopped"));
            Assert.IsTrue(System.Enum.IsDefined(typeof(BusArrivalManager.BusArrivalPhase), "DoorsOpen"));
            Assert.IsTrue(System.Enum.IsDefined(typeof(BusArrivalManager.BusArrivalPhase), "Waiting"));
            Assert.IsTrue(System.Enum.IsDefined(typeof(BusArrivalManager.BusArrivalPhase), "Departing"));
            Assert.IsTrue(System.Enum.IsDefined(typeof(BusArrivalManager.BusArrivalPhase), "Complete"));
        }

        #endregion

        #region GuardianFloorBorder Tests

        [Test]
        public void GuardianFloorBorder_CreatesInstance()
        {
            var obj = new GameObject("GuardianFloorBorder");
            var border = obj.AddComponent<GuardianFloorBorder>();

            Assert.IsNotNull(GuardianFloorBorder.Instance);

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void GuardianFloorBorder_GetBoundaryDimensions_ReturnsValidVector()
        {
            var obj = new GameObject("GuardianFloorBorder");
            var border = obj.AddComponent<GuardianFloorBorder>();

            Vector2 dimensions = border.GetBoundaryDimensions();

            Assert.Greater(dimensions.x, 0, "Width should be positive");
            Assert.Greater(dimensions.y, 0, "Depth should be positive");

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void GuardianFloorBorder_IsPointInBoundary_Works()
        {
            var obj = new GameObject("GuardianFloorBorder");
            var border = obj.AddComponent<GuardianFloorBorder>();

            // Center point should be inside fallback boundary
            bool isInside = border.IsPointInBoundary(Vector3.zero);
            Assert.IsTrue(isInside, "Origin should be inside default boundary");

            // Far point should be outside
            bool isFarOutside = border.IsPointInBoundary(new Vector3(100, 0, 100));
            Assert.IsFalse(isFarOutside, "Far point should be outside boundary");

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void GuardianFloorBorder_ShowHide_Works()
        {
            var obj = new GameObject("GuardianFloorBorder");
            var border = obj.AddComponent<GuardianFloorBorder>();

            Assert.DoesNotThrow(() => border.Show());
            Assert.DoesNotThrow(() => border.Hide());

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void GuardianFloorBorder_SetColor_Works()
        {
            var obj = new GameObject("GuardianFloorBorder");
            var border = obj.AddComponent<GuardianFloorBorder>();

            Assert.DoesNotThrow(() => border.SetColor(Color.red));

            Object.DestroyImmediate(obj);
        }

        [Test]
        public void GuardianFloorBorder_HasRealGuardianData_DefaultsToFalse()
        {
            var obj = new GameObject("GuardianFloorBorder");
            var border = obj.AddComponent<GuardianFloorBorder>();

            // In editor, should use fallback
            Assert.IsFalse(border.HasRealGuardianData);

            Object.DestroyImmediate(obj);
        }

        #endregion
    }
}
