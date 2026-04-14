using NUnit.Framework;

namespace StandGuard.Tests.EditMode
{
    /// <summary>
    /// Tests for Cooper Color Code state definitions and transitions.
    /// </summary>
    public class CooperStateTests
    {
        [Test]
        public void CooperState_HasAllFiveStates()
        {
            // Assert all states exist
            Assert.AreEqual(0, (int)CooperState.White);
            Assert.AreEqual(1, (int)CooperState.Yellow);
            Assert.AreEqual(2, (int)CooperState.Orange);
            Assert.AreEqual(3, (int)CooperState.Red);
            Assert.AreEqual(4, (int)CooperState.Black);
        }

        [Test]
        public void CooperState_White_IsLowestAlertLevel()
        {
            Assert.Less((int)CooperState.White, (int)CooperState.Yellow);
            Assert.Less((int)CooperState.White, (int)CooperState.Orange);
            Assert.Less((int)CooperState.White, (int)CooperState.Red);
            Assert.Less((int)CooperState.White, (int)CooperState.Black);
        }

        [Test]
        public void CooperState_Black_IsHighestAlertLevel()
        {
            Assert.Greater((int)CooperState.Black, (int)CooperState.White);
            Assert.Greater((int)CooperState.Black, (int)CooperState.Yellow);
            Assert.Greater((int)CooperState.Black, (int)CooperState.Orange);
            Assert.Greater((int)CooperState.Black, (int)CooperState.Red);
        }

        [Test]
        public void CooperState_CanCompareAlertLevels()
        {
            // Test that we can compare states numerically for alert escalation
            CooperState current = CooperState.Yellow;
            CooperState threat = CooperState.Orange;

            Assert.IsTrue(threat > current, "Orange should be higher alert than Yellow");
        }

        [Test]
        public void VerbalPhase_HasNoneAsDefault()
        {
            Assert.AreEqual(0, (int)VerbalPhase.None);
        }

        [Test]
        public void VerbalPhase_HasAllRequiredPhases()
        {
            // Verify all verbal playlist phases exist
            Assert.IsTrue(System.Enum.IsDefined(typeof(VerbalPhase), VerbalPhase.None));
            Assert.IsTrue(System.Enum.IsDefined(typeof(VerbalPhase), VerbalPhase.Ask));
            Assert.IsTrue(System.Enum.IsDefined(typeof(VerbalPhase), VerbalPhase.Tell));
            Assert.IsTrue(System.Enum.IsDefined(typeof(VerbalPhase), VerbalPhase.QualifiedCooperation));
            Assert.IsTrue(System.Enum.IsDefined(typeof(VerbalPhase), VerbalPhase.Escalated));
            Assert.IsTrue(System.Enum.IsDefined(typeof(VerbalPhase), VerbalPhase.CrisisDeEscalation));
            Assert.IsTrue(System.Enum.IsDefined(typeof(VerbalPhase), VerbalPhase.Intervention));
        }

        [Test]
        public void VerbalPhase_AskIsLeastAssertive()
        {
            // Ask phase should be the first assertive phase after None
            Assert.AreEqual(1, (int)VerbalPhase.Ask);
        }

        [Test]
        public void ScenarioState_HasCorrectProgression()
        {
            // Verify scenario states exist in logical order
            Assert.IsTrue((int)ScenarioState.None < (int)ScenarioState.Arrival);
            Assert.IsTrue((int)ScenarioState.Arrival < (int)ScenarioState.Scanning);
        }

        [Test]
        public void FenceQuality_AbsentIsLowest()
        {
            // FenceQuality enum: Absent=0, Partial=1, Good=2
            Assert.AreEqual(0, (int)FenceQuality.Absent);
            Assert.Less((int)FenceQuality.Absent, (int)FenceQuality.Partial);
            Assert.Less((int)FenceQuality.Partial, (int)FenceQuality.Good);
        }
    }
}
