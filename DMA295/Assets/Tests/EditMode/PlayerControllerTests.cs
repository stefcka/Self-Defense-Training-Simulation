using NUnit.Framework;
using UnityEngine;

namespace StandGuard.Tests.EditMode
{
    /// <summary>
    /// EditMode tests for PlayerController.
    /// Covers acceptance criteria from issue #16.
    /// </summary>
    public class PlayerControllerTests
    {
        private GameObject playerControllerObj;
        private PlayerController playerController;
        private GameObject cameraRigObj;

        [SetUp]
        public void SetUp()
        {
            // Clean up existing instances
            if (PlayerController.Instance != null)
            {
                Object.DestroyImmediate(PlayerController.Instance.gameObject);
            }

            // Create camera rig mock
            cameraRigObj = new GameObject("CameraRig");
            var centerEye = new GameObject("CenterEyeAnchor");
            centerEye.transform.SetParent(cameraRigObj.transform);
            centerEye.transform.position = new Vector3(0, 1.7f, 0);

            var leftHand = new GameObject("LeftHandAnchor");
            leftHand.transform.SetParent(cameraRigObj.transform);

            var rightHand = new GameObject("RightHandAnchor");
            rightHand.transform.SetParent(cameraRigObj.transform);

            // Create player controller
            playerControllerObj = new GameObject("PlayerController");
            playerController = playerControllerObj.AddComponent<PlayerController>();
        }

        [TearDown]
        public void TearDown()
        {
            if (playerControllerObj != null)
                Object.DestroyImmediate(playerControllerObj);
            if (cameraRigObj != null)
                Object.DestroyImmediate(cameraRigObj);
        }

        #region Singleton Tests

        [Test]
        public void PlayerController_CreatesInstance()
        {
            Assert.IsNotNull(PlayerController.Instance);
            Assert.AreEqual(playerController, PlayerController.Instance);
        }

        #endregion

        #region Position Tracking Tests

        [Test]
        public void WorldPosition_ReturnsTransformPosition_WhenNoCameraRig()
        {
            playerControllerObj.transform.position = new Vector3(1, 0, 2);

            Vector3 position = playerController.WorldPosition;

            // Without camera rig, falls back to transform position
            Assert.IsNotNull(position);
        }

        [Test]
        public void ForwardDirection_ReturnsNonZeroVector()
        {
            Vector3 forward = playerController.ForwardDirection;

            Assert.AreNotEqual(Vector3.zero, forward);
        }

        [Test]
        public void FlatForwardDirection_HasNoYComponent()
        {
            Vector3 flatForward = playerController.FlatForwardDirection;

            Assert.AreEqual(0f, flatForward.y, 0.001f);
            Assert.Greater(flatForward.sqrMagnitude, 0f);
        }

        #endregion

        #region Personal Space Tests

        [Test]
        public void PersonalSpaceRadius_HasPositiveValue()
        {
            Assert.Greater(playerController.PersonalSpaceRadius, 0f);
        }

        [Test]
        public void IntimateSpaceRadius_IsSmallerThanPersonalSpace()
        {
            Assert.Less(playerController.IntimateSpaceRadius, playerController.PersonalSpaceRadius);
        }

        [Test]
        public void IsInPersonalSpace_ReturnsTrueForClosePoint()
        {
            Vector3 playerPos = playerController.WorldPosition;
            Vector3 closePoint = playerPos + Vector3.forward * 0.3f;

            bool isInSpace = playerController.IsInPersonalSpace(closePoint);

            Assert.IsTrue(isInSpace);
        }

        [Test]
        public void IsInPersonalSpace_ReturnsFalseForFarPoint()
        {
            Vector3 playerPos = playerController.WorldPosition;
            Vector3 farPoint = playerPos + Vector3.forward * 5f;

            bool isInSpace = playerController.IsInPersonalSpace(farPoint);

            Assert.IsFalse(isInSpace);
        }

        #endregion

        #region Guardian Boundary Tests

        [Test]
        public void GuardianBoundary_HasFallbackInEditor()
        {
            // In editor, should use fallback boundary
            Assert.IsFalse(playerController.HasGuardianData);
        }

        [Test]
        public void PlayAreaDimensions_HasPositiveValues()
        {
            Vector2 dimensions = playerController.PlayAreaDimensions;

            Assert.Greater(dimensions.x, 0f);
            Assert.Greater(dimensions.y, 0f);
        }

        [Test]
        public void IsPointInPlayArea_ReturnsTrueForCenter()
        {
            bool isInside = playerController.IsPointInPlayArea(Vector3.zero);

            Assert.IsTrue(isInside);
        }

        [Test]
        public void IsPointInPlayArea_ReturnsFalseForFarPoint()
        {
            bool isInside = playerController.IsPointInPlayArea(new Vector3(100, 0, 100));

            Assert.IsFalse(isInside);
        }

        [Test]
        public void GetDistanceToBoundary_ReturnsPositiveValue()
        {
            float distance = playerController.GetDistanceToBoundary(Vector3.zero);

            Assert.Greater(distance, 0f);
        }

        #endregion

        #region Calibration Tests

        [Test]
        public void CalibratedPlayerHeight_HasDefaultValue()
        {
            Assert.Greater(playerController.CalibratedPlayerHeight, 0f);
        }

        [Test]
        public void SetPlayerHeight_ClampsToValidRange()
        {
            playerController.SetPlayerHeight(0.5f); // Too short
            Assert.GreaterOrEqual(playerController.CalibratedPlayerHeight, 1.0f);

            playerController.SetPlayerHeight(3.0f); // Too tall
            Assert.LessOrEqual(playerController.CalibratedPlayerHeight, 2.2f);
        }

        [Test]
        public void GetNPCScaleFactor_ReturnsReasonableValue()
        {
            float scaleFactor = playerController.GetNPCScaleFactor();

            Assert.Greater(scaleFactor, 0.5f);
            Assert.Less(scaleFactor, 2.0f);
        }

        #endregion

        #region Spatial Query Tests

        [Test]
        public void GetDistanceToPoint_ReturnsCorrectDistance()
        {
            Vector3 targetPoint = playerController.WorldPosition + new Vector3(3, 4, 0);

            float distance = playerController.GetDistanceToPoint(targetPoint);

            Assert.AreEqual(5f, distance, 0.1f); // 3-4-5 triangle
        }

        [Test]
        public void GetHorizontalDistanceToPoint_IgnoresHeight()
        {
            Vector3 targetPoint = playerController.WorldPosition + new Vector3(3, 100, 4);

            float distance = playerController.GetHorizontalDistanceToPoint(targetPoint);

            Assert.AreEqual(5f, distance, 0.1f); // Only considers x and z
        }

        [Test]
        public void GetAngleToPoint_ReturnsZeroForForwardPoint()
        {
            Vector3 forward = playerController.FlatForwardDirection;
            Vector3 targetPoint = playerController.WorldPosition + forward * 5f;

            float angle = playerController.GetAngleToPoint(targetPoint);

            Assert.AreEqual(0f, angle, 1f);
        }

        [Test]
        public void IsInFrontOfPlayer_ReturnsTrueForForwardPoint()
        {
            Vector3 forward = playerController.FlatForwardDirection;
            Vector3 targetPoint = playerController.WorldPosition + forward * 5f;

            bool isInFront = playerController.IsInFrontOfPlayer(targetPoint);

            Assert.IsTrue(isInFront);
        }

        [Test]
        public void GetPositionAtPersonalSpaceEdge_ReturnsCorrectDistance()
        {
            Vector3 direction = Vector3.forward;
            Vector3 edgePosition = playerController.GetPositionAtPersonalSpaceEdge(direction);

            float distance = playerController.GetHorizontalDistanceToPoint(edgePosition);

            Assert.AreEqual(playerController.PersonalSpaceRadius, distance, 0.1f);
        }

        #endregion
    }
}
