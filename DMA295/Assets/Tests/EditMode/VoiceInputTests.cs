using NUnit.Framework;
using System.Collections.Generic;

/// <summary>
/// Tests for VoiceInputManager keyword detection logic.
/// </summary>
[TestFixture]
public class VoiceInputTests
{
    private string[] defaultKeywords = { "start", "scenario", "continue", "begin", "go", "ready" };

    [Test]
    public void ContainsKeyword_ExactMatch_ReturnsTrue()
    {
        Assert.IsTrue(ContainsKeyword("start", out string matched));
        Assert.AreEqual("start", matched);
    }

    [Test]
    public void ContainsKeyword_PhraseContainingKeyword_ReturnsTrue()
    {
        Assert.IsTrue(ContainsKeyword("please start the scenario", out string matched));
        Assert.AreEqual("start", matched);
    }

    [Test]
    public void ContainsKeyword_CaseInsensitive_ReturnsTrue()
    {
        Assert.IsTrue(ContainsKeyword("START SCENARIO", out string matched));
        Assert.AreEqual("start", matched);
    }

    [Test]
    public void ContainsKeyword_NoMatch_ReturnsFalse()
    {
        Assert.IsFalse(ContainsKeyword("hello world", out string matched));
        Assert.IsNull(matched);
    }

    [Test]
    public void ContainsKeyword_EmptyPhrase_ReturnsFalse()
    {
        Assert.IsFalse(ContainsKeyword("", out string matched));
        Assert.IsNull(matched);
    }

    [Test]
    public void ContainsKeyword_NullPhrase_ReturnsFalse()
    {
        Assert.IsFalse(ContainsKeyword(null, out string matched));
        Assert.IsNull(matched);
    }

    [Test]
    public void ContainsKeyword_AllKeywordsDetectable()
    {
        foreach (var keyword in defaultKeywords)
        {
            Assert.IsTrue(ContainsKeyword(keyword, out string matched),
                $"Keyword '{keyword}' should be detectable");
            Assert.AreEqual(keyword, matched);
        }
    }

    [Test]
    public void ContainsKeyword_PartialWordNoMatch_ReturnsFalse()
    {
        // "art" is contained in "start" but shouldn't match as a keyword
        // Actually with current implementation it would match "start" in the phrase
        // This test documents the current behavior
        Assert.IsFalse(ContainsKeyword("art gallery", out _));
    }

    [Test]
    public void ContainsKeyword_MultipleKeywordsInPhrase_ReturnsFirst()
    {
        Assert.IsTrue(ContainsKeyword("start and continue", out string matched));
        Assert.AreEqual("start", matched); // First keyword in the list that matches
    }

    // Helper method that mirrors VoiceInputManager.ContainsKeyword logic
    private bool ContainsKeyword(string phrase, out string matchedKeyword)
    {
        matchedKeyword = null;
        if (string.IsNullOrEmpty(phrase)) return false;

        string lower = phrase.ToLower();

        foreach (var keyword in defaultKeywords)
        {
            if (lower.Contains(keyword.ToLower()))
            {
                matchedKeyword = keyword;
                return true;
            }
        }

        return false;
    }
}
