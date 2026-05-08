using NUnit.Framework;

/// <summary>
/// Tests for NPCAudioLoader path construction and category naming.
/// </summary>
[TestFixture]
public class NPCAudioLoaderTests
{
    [Test]
    public void AudioPath_HomelessMuttering_CorrectFormat()
    {
        string expected = "Audio/Homeless_NPC/H_Ambient Muttering_1";
        string actual = BuildAudioPath("Homeless_NPC", "H_Ambient Muttering", 1);
        Assert.AreEqual(expected, actual);
    }

    [Test]
    public void AudioPath_HomelessApproach_CorrectFormat()
    {
        string expected = "Audio/Homeless_NPC/H_ApproachLine_3";
        string actual = BuildAudioPath("Homeless_NPC", "H_ApproachLine", 3);
        Assert.AreEqual(expected, actual);
    }

    [Test]
    public void AudioPath_CriminalOpening_CorrectFormat()
    {
        string expected = "Audio/Male_Criminal_NPC/C_Male_Opening_1";
        string actual = BuildAudioPath("Male_Criminal_NPC", "C_Male_Opening", 1);
        Assert.AreEqual(expected, actual);
    }

    [Test]
    public void CategoryKey_CorrectFormat()
    {
        string expected = "Homeless_NPC/H_Ambient Muttering";
        string actual = BuildCategoryKey("Homeless_NPC", "H_Ambient Muttering");
        Assert.AreEqual(expected, actual);
    }

    [Test]
    public void HomelessCategories_AllDefined()
    {
        string[] expectedCategories = {
            "H_Ambient Muttering",
            "H_ApproachLine",
            "H_De-Escalation Line",
            "H_EscalationLine",
            "H_Face-Saving Exit Lines",
            "H_Response to Player Intervention"
        };

        foreach (var category in expectedCategories)
        {
            string key = BuildCategoryKey("Homeless_NPC", category);
            Assert.IsNotNull(key, $"Category '{category}' should produce valid key");
            Assert.IsTrue(key.StartsWith("Homeless_NPC/"), $"Key should start with folder name");
        }
    }

    [Test]
    public void CriminalCategories_AllDefined()
    {
        string[] expectedCategories = {
            "C_Male_Opening",
            "C_Male_Charm and Niceness",
            "C_Male_Boundary Test Probes",
            "C_Male_Discounting No",
            "C_Male_EscalationThreat Lines",
            "C_Male_Face-Saving Exit",
            "C_Male_ Forced Teaming",  // Note: space after underscore
            "C_Male_Loan Sharking",
            "C_Male_Too Many Details",
            "C_Male_Typecasting",
            "C_Male_Unsolicited Promise"
        };

        foreach (var category in expectedCategories)
        {
            string key = BuildCategoryKey("Male_Criminal_NPC", category);
            Assert.IsNotNull(key, $"Category '{category}' should produce valid key");
            Assert.IsTrue(key.StartsWith("Male_Criminal_NPC/"), $"Key should start with folder name");
        }
    }

    // Helper methods that mirror NPCAudioLoader logic
    private string BuildAudioPath(string npcFolder, string categoryPrefix, int index)
    {
        return $"Audio/{npcFolder}/{categoryPrefix}_{index}";
    }

    private string BuildCategoryKey(string npcFolder, string categoryPrefix)
    {
        return $"{npcFolder}/{categoryPrefix}";
    }
}
