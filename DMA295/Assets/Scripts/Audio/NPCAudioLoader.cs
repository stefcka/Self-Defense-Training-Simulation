using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Loads audio clips from Resources and assigns them to NPCs at runtime.
/// Audio files are organized in Resources/Audio/{NPC_Type}/{Category}_{Number}.mp3
/// </summary>
public class NPCAudioLoader : MonoBehaviour
{
    public static NPCAudioLoader Instance { get; private set; }

    // Cached audio clips by category
    private Dictionary<string, AudioClip[]> audioCache = new Dictionary<string, AudioClip[]>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        LoadAllAudio();
    }

    private void LoadAllAudio()
    {
        // Load Homeless NPC audio
        LoadCategory("Homeless_NPC", "H_Ambient Muttering", 5);
        LoadCategory("Homeless_NPC", "H_ApproachLine", 3);
        LoadCategory("Homeless_NPC", "H_De-Escalation Line", 3);
        LoadCategory("Homeless_NPC", "H_EscalationLine", 4);
        LoadCategory("Homeless_NPC", "H_Face-Saving Exit Lines", 3);
        LoadCategory("Homeless_NPC", "H_Response to Player Intervention", 3);

        // Load Male Criminal NPC audio
        LoadCategory("Male_Criminal_NPC", "C_Male_Opening", 5);
        LoadCategory("Male_Criminal_NPC", "C_Male_Charm and Niceness", 3);
        LoadCategory("Male_Criminal_NPC", "C_Male_Boundary Test Probes", 5);
        LoadCategory("Male_Criminal_NPC", "C_Male_Discounting No", 3);
        LoadCategory("Male_Criminal_NPC", "C_Male_EscalationThreat Lines", 4);
        LoadCategory("Male_Criminal_NPC", "C_Male_Face-Saving Exit", 4);
        LoadCategory("Male_Criminal_NPC", "C_Male_ Forced Teaming", 3);
        LoadCategory("Male_Criminal_NPC", "C_Male_Loan Sharking", 3);
        LoadCategory("Male_Criminal_NPC", "C_Male_Too Many Details", 3);
        LoadCategory("Male_Criminal_NPC", "C_Male_Typecasting", 3);
        LoadCategory("Male_Criminal_NPC", "C_Male_Unsolicited Promise", 3);

        Debug.Log($"[NPCAudioLoader] Loaded {audioCache.Count} audio categories");
    }

    private void LoadCategory(string npcFolder, string categoryPrefix, int count)
    {
        List<AudioClip> clips = new List<AudioClip>();

        for (int i = 1; i <= count; i++)
        {
            string path = $"Audio/{npcFolder}/{categoryPrefix}_{i}";
            AudioClip clip = Resources.Load<AudioClip>(path);
            if (clip != null)
            {
                clips.Add(clip);
            }
            else
            {
                Debug.LogWarning($"[NPCAudioLoader] Could not load: {path}");
            }
        }

        string key = $"{npcFolder}/{categoryPrefix}";
        audioCache[key] = clips.ToArray();

        if (clips.Count > 0)
        {
            Debug.Log($"[NPCAudioLoader] Loaded {clips.Count} clips for {key}");
        }
    }

    /// <summary>
    /// Gets all audio clips for a category.
    /// </summary>
    public AudioClip[] GetClips(string npcFolder, string categoryPrefix)
    {
        string key = $"{npcFolder}/{categoryPrefix}";
        if (audioCache.TryGetValue(key, out AudioClip[] clips))
        {
            return clips;
        }
        return new AudioClip[0];
    }

    /// <summary>
    /// Gets a random clip from a category.
    /// </summary>
    public AudioClip GetRandomClip(string npcFolder, string categoryPrefix)
    {
        AudioClip[] clips = GetClips(npcFolder, categoryPrefix);
        if (clips.Length > 0)
        {
            return clips[Random.Range(0, clips.Length)];
        }
        return null;
    }

    #region Homeless NPC Audio

    public AudioClip[] GetHomelessMuttering() => GetClips("Homeless_NPC", "H_Ambient Muttering");
    public AudioClip[] GetHomelessApproach() => GetClips("Homeless_NPC", "H_ApproachLine");
    public AudioClip[] GetHomelessDeEscalation() => GetClips("Homeless_NPC", "H_De-Escalation Line");
    public AudioClip[] GetHomelessEscalation() => GetClips("Homeless_NPC", "H_EscalationLine");
    public AudioClip[] GetHomelessFaceSaving() => GetClips("Homeless_NPC", "H_Face-Saving Exit Lines");
    public AudioClip[] GetHomelessResponseToIntervention() => GetClips("Homeless_NPC", "H_Response to Player Intervention");

    #endregion

    #region Criminal NPC Audio

    public AudioClip[] GetCriminalOpening() => GetClips("Male_Criminal_NPC", "C_Male_Opening");
    public AudioClip[] GetCriminalCharm() => GetClips("Male_Criminal_NPC", "C_Male_Charm and Niceness");
    public AudioClip[] GetCriminalBoundaryTest() => GetClips("Male_Criminal_NPC", "C_Male_Boundary Test Probes");
    public AudioClip[] GetCriminalDiscountingNo() => GetClips("Male_Criminal_NPC", "C_Male_Discounting No");
    public AudioClip[] GetCriminalThreat() => GetClips("Male_Criminal_NPC", "C_Male_EscalationThreat Lines");
    public AudioClip[] GetCriminalFaceSaving() => GetClips("Male_Criminal_NPC", "C_Male_Face-Saving Exit");
    public AudioClip[] GetCriminalForcedTeaming() => GetClips("Male_Criminal_NPC", "C_Male_ Forced Teaming");
    public AudioClip[] GetCriminalLoanSharking() => GetClips("Male_Criminal_NPC", "C_Male_Loan Sharking");
    public AudioClip[] GetCriminalTooManyDetails() => GetClips("Male_Criminal_NPC", "C_Male_Too Many Details");
    public AudioClip[] GetCriminalTypecasting() => GetClips("Male_Criminal_NPC", "C_Male_Typecasting");
    public AudioClip[] GetCriminalUnsolicitedPromise() => GetClips("Male_Criminal_NPC", "C_Male_Unsolicited Promise");

    #endregion
}
