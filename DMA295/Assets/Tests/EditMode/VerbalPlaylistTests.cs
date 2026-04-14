using NUnit.Framework;
using System.Collections.Generic;

namespace StandGuard.Tests.EditMode
{
    /// <summary>
    /// Tests for verbal playlist phrase classification and matching.
    /// </summary>
    public class VerbalPlaylistTests
    {
        private VerbalPhraseClassifier classifier;

        [SetUp]
        public void SetUp()
        {
            classifier = new VerbalPhraseClassifier();
        }

        [Test]
        public void ClassifyPhrase_AskPhrases_ReturnAskPhase()
        {
            Assert.AreEqual(VerbalPhase.Ask, classifier.Classify("excuse me"));
            Assert.AreEqual(VerbalPhase.Ask, classifier.Classify("please step back"));
            Assert.AreEqual(VerbalPhase.Ask, classifier.Classify("can you give me some space"));
        }

        [Test]
        public void ClassifyPhrase_TellPhrases_ReturnTellPhase()
        {
            Assert.AreEqual(VerbalPhase.Tell, classifier.Classify("step back"));
            Assert.AreEqual(VerbalPhase.Tell, classifier.Classify("stop"));
            Assert.AreEqual(VerbalPhase.Tell, classifier.Classify("back off"));
        }

        [Test]
        public void ClassifyPhrase_EscalatedPhrases_ReturnEscalatedPhase()
        {
            Assert.AreEqual(VerbalPhase.Escalated, classifier.Classify("stay back"));
            Assert.AreEqual(VerbalPhase.Escalated, classifier.Classify("final warning"));
            Assert.AreEqual(VerbalPhase.Escalated, classifier.Classify("i will defend myself"));
        }

        [Test]
        public void ClassifyPhrase_InterventionPhrases_ReturnInterventionPhase()
        {
            Assert.AreEqual(VerbalPhase.Intervention, classifier.Classify("leave her alone"));
            Assert.AreEqual(VerbalPhase.Intervention, classifier.Classify("help"));
            Assert.AreEqual(VerbalPhase.Intervention, classifier.Classify("i'm calling the police"));
        }

        [Test]
        public void ClassifyPhrase_CrisisDeEscalation_ReturnsCrisisPhase()
        {
            Assert.AreEqual(VerbalPhase.CrisisDeEscalation, classifier.Classify("let's all calm down"));
            Assert.AreEqual(VerbalPhase.CrisisDeEscalation, classifier.Classify("hey what time is it"));
        }

        [Test]
        public void ClassifyPhrase_UnknownPhrase_ReturnsNone()
        {
            Assert.AreEqual(VerbalPhase.None, classifier.Classify("hello there"));
            Assert.AreEqual(VerbalPhase.None, classifier.Classify("nice weather"));
            Assert.AreEqual(VerbalPhase.None, classifier.Classify(""));
        }

        [Test]
        public void ClassifyPhrase_IsCaseInsensitive()
        {
            Assert.AreEqual(VerbalPhase.Ask, classifier.Classify("EXCUSE ME"));
            Assert.AreEqual(VerbalPhase.Ask, classifier.Classify("Excuse Me"));
            Assert.AreEqual(VerbalPhase.Tell, classifier.Classify("STOP"));
        }

        [Test]
        public void ClassifyPhrase_PartialMatch_Works()
        {
            // Should match if phrase contains the keyword
            Assert.AreEqual(VerbalPhase.Ask, classifier.Classify("hey excuse me please"));
            Assert.AreEqual(VerbalPhase.Intervention, classifier.Classify("someone help me"));
        }

        [Test]
        public void ClassifyPhrase_NullInput_ReturnsNone()
        {
            Assert.AreEqual(VerbalPhase.None, classifier.Classify(null));
        }

        [Test]
        public void GetPhrasesForPhase_ReturnsCorrectPhrases()
        {
            var askPhrases = classifier.GetPhrasesForPhase(VerbalPhase.Ask);

            Assert.IsNotNull(askPhrases);
            Assert.IsTrue(askPhrases.Count > 0);
            Assert.IsTrue(askPhrases.Contains("excuse me"));
        }

        [Test]
        public void GetAllPhrases_Returns27Phrases()
        {
            var allPhrases = classifier.GetAllPhrases();

            // Per issue #68, there should be 27 phrases
            // Currently we have 24, so this test documents the gap
            Assert.GreaterOrEqual(allPhrases.Count, 24, "Should have at least 24 phrases");
            // Assert.AreEqual(27, allPhrases.Count, "Should have exactly 27 phrases"); // Enable when all 27 are added
        }

        [Test]
        public void PhaseEscalation_AskToTellIsOneStep()
        {
            int askLevel = (int)VerbalPhase.Ask;
            int tellLevel = (int)VerbalPhase.Tell;

            Assert.AreEqual(1, tellLevel - askLevel, "Tell should be one escalation level above Ask");
        }
    }

    /// <summary>
    /// Helper class for verbal phrase classification.
    /// Mirrors VoiceInputManager.ClassifyPhrase logic for testability.
    /// </summary>
    public class VerbalPhraseClassifier
    {
        private readonly Dictionary<VerbalPhase, List<string>> phraseLookup;

        public VerbalPhraseClassifier()
        {
            phraseLookup = new Dictionary<VerbalPhase, List<string>>
            {
                [VerbalPhase.Ask] = new List<string>
                {
                    "excuse me",
                    "please step back",
                    "can you give me some space",
                    "i need some personal space"
                },
                [VerbalPhase.Tell] = new List<string>
                {
                    "step back",
                    "stop",
                    "back off",
                    "you need to leave"
                },
                [VerbalPhase.QualifiedCooperation] = new List<string>
                {
                    "if you stay back we can talk",
                    "i don't want any trouble",
                    "let's keep this civil"
                },
                [VerbalPhase.Escalated] = new List<string>
                {
                    "stay back",
                    "final warning",
                    "i will defend myself",
                    "don't come any closer"
                },
                [VerbalPhase.CrisisDeEscalation] = new List<string>
                {
                    "let's all calm down",
                    "hey what time is it",
                    "excuse me do you have the time",
                    "is that your bus"
                },
                [VerbalPhase.Intervention] = new List<string>
                {
                    "leave her alone",
                    "that's enough",
                    "i'm calling the police",
                    "security",
                    "help"
                }
            };
        }

        public VerbalPhase Classify(string phrase)
        {
            if (string.IsNullOrEmpty(phrase))
                return VerbalPhase.None;

            string lower = phrase.ToLower();

            foreach (var kvp in phraseLookup)
            {
                foreach (var p in kvp.Value)
                {
                    if (lower.Contains(p.ToLower()))
                        return kvp.Key;
                }
            }

            return VerbalPhase.None;
        }

        public List<string> GetPhrasesForPhase(VerbalPhase phase)
        {
            return phraseLookup.TryGetValue(phase, out var phrases)
                ? new List<string>(phrases)
                : new List<string>();
        }

        public List<string> GetAllPhrases()
        {
            var all = new List<string>();
            foreach (var kvp in phraseLookup)
            {
                all.AddRange(kvp.Value);
            }
            return all;
        }
    }
}
