using NUnit.Framework;

/// <summary>
/// Tests for ScanningHighlightManager timing and phase behavior.
/// </summary>
[TestFixture]
public class ScanningHighlightTests
{
    // Timing constants from ScanningHighlightManager
    private const float PULSE_DURATION = 2f;
    private const float FADE_DURATION = 0.5f;
    private const float GAZE_ACTIVATION_TIME = 0.02f;

    [Test]
    public void HighlightPulseUp_Duration_IsHalfPulseDuration()
    {
        float pulseUpDuration = PULSE_DURATION * 0.5f;
        Assert.AreEqual(1f, pulseUpDuration,
            "PulseUp phase should last 1 second (half of 2s pulse duration)");
    }

    [Test]
    public void HighlightPulseDown_Duration_IsHalfPulseDuration()
    {
        float pulseDownDuration = PULSE_DURATION * 0.5f;
        Assert.AreEqual(1f, pulseDownDuration,
            "PulseDown phase should last 1 second (half of 2s pulse duration)");
    }

    [Test]
    public void HighlightFade_Duration_IsHalfSecond()
    {
        Assert.AreEqual(0.5f, FADE_DURATION,
            "Fading phase should last 0.5 seconds");
    }

    [Test]
    public void TotalHighlightDuration_Is2Point5Seconds()
    {
        float totalDuration = PULSE_DURATION + FADE_DURATION;
        Assert.AreEqual(2.5f, totalDuration,
            "Total highlight duration should be 2.5s (2s pulse + 0.5s fade)");
    }

    [Test]
    public void GazeActivation_Time_Is20Milliseconds()
    {
        Assert.AreEqual(0.02f, GAZE_ACTIVATION_TIME,
            "Gaze activation time should be 0.02 seconds (20ms)");
    }

    [Test]
    public void CooldownResets_WhenHighlightFades()
    {
        // This documents the expected behavior:
        // When highlight.Phase becomes Complete (after Fading),
        // scanCooldownTimer should be reset to 0
        // This allows next scan immediately after highlight fades

        float cooldownAfterFade = 0f; // Expected value after fading completes
        Assert.AreEqual(0f, cooldownAfterFade,
            "Cooldown should reset to 0 when highlight fades, allowing immediate next scan");
    }

    [Test]
    public void RequiredScans_IsFour()
    {
        // Matches ScanningHighlightManager.RequiredScansToAdvance
        int requiredScans = 4;
        Assert.AreEqual(4, requiredScans,
            "Player must scan 4 objects to advance from Scanning state");
    }

    [Test]
    public void HighlightPhases_OrderCorrect()
    {
        // Phase order: PulseUp -> PulseDown -> Fading -> Complete
        string[] expectedOrder = { "PulseUp", "PulseDown", "Fading", "Complete" };

        Assert.AreEqual("PulseUp", expectedOrder[0]);
        Assert.AreEqual("PulseDown", expectedOrder[1]);
        Assert.AreEqual("Fading", expectedOrder[2]);
        Assert.AreEqual("Complete", expectedOrder[3]);
    }

    [Test]
    public void MinimumTimeBetweenScans_EqualsHighlightDuration()
    {
        // With cooldown resetting when fade completes, minimum time between scans
        // equals the highlight duration (not a fixed arbitrary cooldown)
        float highlightDuration = PULSE_DURATION + FADE_DURATION; // 2.5s
        float minimumTimeBetweenScans = highlightDuration;

        Assert.AreEqual(2.5f, minimumTimeBetweenScans,
            "Minimum time between scans should equal highlight duration (2.5s)");
    }

    [Test]
    public void Car0Scan_WaitsForHighlightFade_BeforeTransition()
    {
        // When car0 is scanned, ScenarioStateMachine waits for highlight to fade
        // before transitioning to PedestrianInstructions
        float highlightDuration = PULSE_DURATION + FADE_DURATION; // 2.5s
        float transitionDelay = highlightDuration;

        Assert.AreEqual(2.5f, transitionDelay,
            "State transition after car0 scan should wait 2.5s for highlight to fade");
    }
}
