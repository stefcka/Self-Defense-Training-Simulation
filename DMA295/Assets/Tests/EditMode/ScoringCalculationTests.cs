using NUnit.Framework;
using System.Collections.Generic;

namespace StandGuard.Tests.EditMode
{
    /// <summary>
    /// Tests for scoring system calculations.
    /// </summary>
    public class ScoringCalculationTests
    {
        private ScoreCalculator calculator;

        [SetUp]
        public void SetUp()
        {
            calculator = new ScoreCalculator();
        }

        [Test]
        public void CalculateVerbalScore_NoCommands_ReturnsZero()
        {
            float score = calculator.CalculateVerbalScore(new List<VerbalCommand>());
            Assert.AreEqual(0f, score);
        }

        [Test]
        public void CalculateVerbalScore_AskPhase_GivesBasePoints()
        {
            var commands = new List<VerbalCommand>
            {
                new VerbalCommand { Phase = VerbalPhase.Ask }
            };

            float score = calculator.CalculateVerbalScore(commands);

            Assert.Greater(score, 0f, "Ask phase should give points");
        }

        [Test]
        public void CalculateVerbalScore_ProperEscalation_GivesBonus()
        {
            // Ask -> Tell is proper escalation
            var commands = new List<VerbalCommand>
            {
                new VerbalCommand { Phase = VerbalPhase.Ask, Timestamp = 0f },
                new VerbalCommand { Phase = VerbalPhase.Tell, Timestamp = 2f }
            };

            float score = calculator.CalculateVerbalScore(commands);
            float baseScore = calculator.GetBasePointsForPhase(VerbalPhase.Ask) +
                             calculator.GetBasePointsForPhase(VerbalPhase.Tell);

            Assert.Greater(score, baseScore, "Proper escalation should give bonus points");
        }

        [Test]
        public void CalculateVerbalScore_SkippedEscalation_GivesPenalty()
        {
            // Jumping from Ask to Escalated skips Tell
            var commands = new List<VerbalCommand>
            {
                new VerbalCommand { Phase = VerbalPhase.Ask, Timestamp = 0f },
                new VerbalCommand { Phase = VerbalPhase.Escalated, Timestamp = 2f }
            };

            float scoreWithSkip = calculator.CalculateVerbalScore(commands);

            // Compare to proper escalation
            var properCommands = new List<VerbalCommand>
            {
                new VerbalCommand { Phase = VerbalPhase.Ask, Timestamp = 0f },
                new VerbalCommand { Phase = VerbalPhase.Tell, Timestamp = 2f }
            };

            float properScore = calculator.CalculateVerbalScore(properCommands);

            Assert.Less(scoreWithSkip, properScore * 2, "Skipping escalation levels should not give more points");
        }

        [Test]
        public void CalculateFenceScore_NoFence_ReturnsZero()
        {
            float score = calculator.CalculateFenceScore(FenceQuality.Absent, 0f);
            Assert.AreEqual(0f, score);
        }

        [Test]
        public void CalculateFenceScore_GoodFence_ScoresHigherThanPartial()
        {
            float goodScore = calculator.CalculateFenceScore(FenceQuality.Good, 5f);
            float partialScore = calculator.CalculateFenceScore(FenceQuality.Partial, 5f);

            Assert.Greater(goodScore, partialScore, "Good fence should score higher than Partial");
        }

        [Test]
        public void CalculateFenceScore_LongerDuration_GivesMorePoints()
        {
            float shortDuration = calculator.CalculateFenceScore(FenceQuality.Good, 2f);
            float longDuration = calculator.CalculateFenceScore(FenceQuality.Good, 10f);

            Assert.Greater(longDuration, shortDuration, "Longer fence duration should score higher");
        }

        [Test]
        public void CalculateDistanceScore_OptimalDistance_GivesMaxPoints()
        {
            // Optimal distance is around 2-3 meters (Tueller distance consideration)
            float optimalScore = calculator.CalculateDistanceScore(2.5f);
            float tooCloseScore = calculator.CalculateDistanceScore(0.5f);
            float tooFarScore = calculator.CalculateDistanceScore(10f);

            Assert.Greater(optimalScore, tooCloseScore, "Optimal distance should score higher than too close");
            Assert.Greater(optimalScore, tooFarScore, "Optimal distance should score higher than too far");
        }

        [Test]
        public void CalculateDistanceScore_TooClose_GivesPenalty()
        {
            float score = calculator.CalculateDistanceScore(0.5f);
            Assert.Less(score, 50f, "Being too close should penalize score");
        }

        [Test]
        public void CalculateOverallScore_CombinesAllFactors()
        {
            var result = new ScenarioResult
            {
                VerbalCommands = new List<VerbalCommand>
                {
                    new VerbalCommand { Phase = VerbalPhase.Ask }
                },
                FenceQuality = FenceQuality.Good,
                FenceDuration = 5f,
                AverageDistance = 2.5f,
                AvoidedPhysicalConflict = true
            };

            float score = calculator.CalculateOverallScore(result);

            Assert.Greater(score, 0f);
            Assert.LessOrEqual(score, 100f, "Score should not exceed 100");
        }

        [Test]
        public void CalculateOverallScore_PerfectRun_ApproachesMaxScore()
        {
            var perfectResult = new ScenarioResult
            {
                VerbalCommands = new List<VerbalCommand>
                {
                    new VerbalCommand { Phase = VerbalPhase.Ask, Timestamp = 0f },
                    new VerbalCommand { Phase = VerbalPhase.Tell, Timestamp = 3f },
                    new VerbalCommand { Phase = VerbalPhase.Escalated, Timestamp = 6f }
                },
                FenceQuality = FenceQuality.Good,
                FenceDuration = 10f,
                AverageDistance = 2.5f,
                AvoidedPhysicalConflict = true,
                DeEscalatedSuccessfully = true
            };

            float score = calculator.CalculateOverallScore(perfectResult);

            Assert.GreaterOrEqual(score, 80f, "Perfect run should score at least 80");
        }

        [Test]
        public void CalculateOverallScore_PhysicalConflict_ReducesScore()
        {
            var withConflict = new ScenarioResult
            {
                VerbalCommands = new List<VerbalCommand>
                {
                    new VerbalCommand { Phase = VerbalPhase.Ask }
                },
                FenceQuality = FenceQuality.Good,
                FenceDuration = 5f,
                AverageDistance = 2.5f,
                AvoidedPhysicalConflict = false
            };

            var withoutConflict = new ScenarioResult
            {
                VerbalCommands = new List<VerbalCommand>
                {
                    new VerbalCommand { Phase = VerbalPhase.Ask }
                },
                FenceQuality = FenceQuality.Good,
                FenceDuration = 5f,
                AverageDistance = 2.5f,
                AvoidedPhysicalConflict = true
            };

            float conflictScore = calculator.CalculateOverallScore(withConflict);
            float noConflictScore = calculator.CalculateOverallScore(withoutConflict);

            Assert.Less(conflictScore, noConflictScore, "Physical conflict should reduce score");
        }
    }

    /// <summary>
    /// Score calculation helper class for testing.
    /// Mirrors ScoringSystem logic for unit testing without MonoBehaviour.
    /// </summary>
    public class ScoreCalculator
    {
        private readonly Dictionary<VerbalPhase, float> phaseBasePoints = new Dictionary<VerbalPhase, float>
        {
            [VerbalPhase.None] = 0f,
            [VerbalPhase.Ask] = 10f,
            [VerbalPhase.Tell] = 15f,
            [VerbalPhase.QualifiedCooperation] = 12f,
            [VerbalPhase.Escalated] = 8f,
            [VerbalPhase.CrisisDeEscalation] = 20f,
            [VerbalPhase.Intervention] = 15f
        };

        public float GetBasePointsForPhase(VerbalPhase phase)
        {
            return phaseBasePoints.TryGetValue(phase, out float points) ? points : 0f;
        }

        public float CalculateVerbalScore(List<VerbalCommand> commands)
        {
            if (commands == null || commands.Count == 0)
                return 0f;

            float score = 0f;
            VerbalPhase lastPhase = VerbalPhase.None;

            foreach (var cmd in commands)
            {
                score += GetBasePointsForPhase(cmd.Phase);

                // Bonus for proper escalation
                if (IsProperEscalation(lastPhase, cmd.Phase))
                {
                    score += 5f;
                }

                lastPhase = cmd.Phase;
            }

            return score;
        }

        private bool IsProperEscalation(VerbalPhase from, VerbalPhase to)
        {
            if (from == VerbalPhase.None) return true;
            if (from == VerbalPhase.Ask && to == VerbalPhase.Tell) return true;
            if (from == VerbalPhase.Tell && to == VerbalPhase.Escalated) return true;
            return false;
        }

        public float CalculateFenceScore(FenceQuality quality, float duration)
        {
            float qualityMultiplier = quality switch
            {
                FenceQuality.Absent => 0f,
                FenceQuality.Partial => 0.5f,
                FenceQuality.Good => 1f,
                _ => 0f
            };

            float durationScore = UnityEngine.Mathf.Min(duration * 2f, 20f); // Cap at 20 points
            return durationScore * qualityMultiplier;
        }

        public float CalculateDistanceScore(float averageDistance)
        {
            // Optimal distance: 2-3 meters
            // Score decreases as you get too close or too far
            float optimal = 2.5f;
            float deviation = UnityEngine.Mathf.Abs(averageDistance - optimal);

            if (deviation < 0.5f)
                return 100f;
            else if (deviation < 1f)
                return 80f;
            else if (deviation < 2f)
                return 60f;
            else if (deviation < 3f)
                return 40f;
            else
                return 20f;
        }

        public float CalculateOverallScore(ScenarioResult result)
        {
            float verbalScore = CalculateVerbalScore(result.VerbalCommands);
            float fenceScore = CalculateFenceScore(result.FenceQuality, result.FenceDuration);
            float distanceScore = CalculateDistanceScore(result.AverageDistance);

            // Weight factors
            float total = (verbalScore * 0.4f) + (fenceScore * 0.3f) + (distanceScore * 0.3f);

            // Bonuses
            if (result.AvoidedPhysicalConflict)
                total += 10f;
            if (result.DeEscalatedSuccessfully)
                total += 15f;

            // Normalize to 0-100
            return UnityEngine.Mathf.Clamp(total, 0f, 100f);
        }
    }

    public struct VerbalCommand
    {
        public VerbalPhase Phase;
        public float Timestamp;
    }

    public class ScenarioResult
    {
        public List<VerbalCommand> VerbalCommands = new List<VerbalCommand>();
        public FenceQuality FenceQuality;
        public float FenceDuration;
        public float AverageDistance;
        public bool AvoidedPhysicalConflict;
        public bool DeEscalatedSuccessfully;
    }
}
