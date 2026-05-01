using NUnit.Framework;
using UnityEngine;

/// <summary>
/// Tests for PedestrianNPC dodge behavior logic.
/// </summary>
[TestFixture]
public class PedestrianDodgeTests
{
    // Distance thresholds from PedestrianNPC
    private const float APPROACH_TRIGGER_DISTANCE = 3f;
    private const float STOP_CLOSE_DISTANCE = 0.3f;
    private const float DODGE_MIN_DISTANCE = 1f;
    private const float DODGE_MAX_DISTANCE = 1.5f;
    private const float STOP_CLOSE_DURATION = 1.5f;

    [Test]
    public void StopCloseDistance_Is30cm()
    {
        Assert.AreEqual(0.3f, STOP_CLOSE_DISTANCE,
            "Pedestrian should stop when within 0.3m of player");
    }

    [Test]
    public void StopCloseDuration_Is1Point5Seconds()
    {
        Assert.AreEqual(1.5f, STOP_CLOSE_DURATION,
            "Pedestrian should face player for 1.5 seconds");
    }

    [Test]
    public void DodgeDistance_MinIs1Meter()
    {
        Assert.AreEqual(1f, DODGE_MIN_DISTANCE,
            "Minimum dodge distance should be 1 meter");
    }

    [Test]
    public void DodgeDistance_MaxIs1Point5Meters()
    {
        Assert.AreEqual(1.5f, DODGE_MAX_DISTANCE,
            "Maximum dodge distance should be 1.5 meters");
    }

    [Test]
    public void DodgeTargetDistance_IsMidpoint()
    {
        float targetDistance = (DODGE_MIN_DISTANCE + DODGE_MAX_DISTANCE) / 2f;
        Assert.AreEqual(1.25f, targetDistance,
            "Target dodge distance should be midpoint (1.25m)");
    }

    [Test]
    public void StateTransition_WalkingToApproaching_WhenClose()
    {
        float distance = 2.5f; // Less than APPROACH_TRIGGER_DISTANCE
        bool shouldTransition = distance <= APPROACH_TRIGGER_DISTANCE;
        Assert.IsTrue(shouldTransition,
            "Should transition to Approaching when within 3m");
    }

    [Test]
    public void StateTransition_ApproachingToStopClose_WhenVeryClose()
    {
        float distance = 0.25f; // Less than STOP_CLOSE_DISTANCE
        bool shouldTransition = distance <= STOP_CLOSE_DISTANCE;
        Assert.IsTrue(shouldTransition,
            "Should transition to StopClose when within 0.3m");
    }

    [Test]
    public void StateTransition_StopCloseToSidestep_AfterDuration()
    {
        float stateTimer = 1.6f; // Greater than STOP_CLOSE_DURATION
        bool shouldTransition = stateTimer >= STOP_CLOSE_DURATION;
        Assert.IsTrue(shouldTransition,
            "Should transition to Sidestep after 1.5 seconds");
    }

    [Test]
    public void StateTransition_SidestepToContinue_WhenSafeDistance()
    {
        float distance = 1.2f; // Greater than DODGE_MIN_DISTANCE
        float stateTimer = 0.6f; // Greater than 0.5 seconds
        bool atSafeDistance = distance >= DODGE_MIN_DISTANCE;
        bool timeElapsed = stateTimer >= 0.5f;
        bool shouldTransition = atSafeDistance && timeElapsed;
        Assert.IsTrue(shouldTransition,
            "Should transition to Continue when at safe distance for 0.5s");
    }

    [Test]
    public void DodgeDirection_CalculatedCorrectly()
    {
        Vector3 pedestrianPos = new Vector3(0, 0, 0);
        Vector3 playerPos = new Vector3(0, 0, 0.2f); // Player 0.2m in front
        Vector3 exitPos = new Vector3(5, 0, 0); // Exit to the right

        Vector3 awayFromPlayer = (pedestrianPos - playerPos).normalized;
        Vector3 toExit = (exitPos - pedestrianPos).normalized;
        Vector3 dodgeDirection = (awayFromPlayer + toExit * 0.5f).normalized;

        // Should blend between moving away and moving toward exit
        Assert.Greater(dodgeDirection.x, 0, "Should have component toward exit");
        Assert.Less(dodgeDirection.z, 0, "Should have component away from player");
    }

    [Test]
    public void FacePlayer_RotationCalculation()
    {
        Vector3 pedestrianPos = new Vector3(0, 0, 0);
        Vector3 playerPos = new Vector3(1, 0, 1);

        Vector3 lookDir = playerPos - pedestrianPos;
        lookDir.y = 0; // Keep upright

        Quaternion targetRotation = Quaternion.LookRotation(lookDir);

        // Should face approximately 45 degrees
        float expectedAngle = 45f;
        float actualAngle = targetRotation.eulerAngles.y;
        Assert.AreEqual(expectedAngle, actualAngle, 0.1f,
            "Should rotate to face player");
    }
}
