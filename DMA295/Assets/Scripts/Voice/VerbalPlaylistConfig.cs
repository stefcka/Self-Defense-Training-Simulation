using UnityEngine;

/// <summary>
/// Configuration for verbal playlist phrases used in de-escalation training.
/// Create via Assets > Create > StandGuard > Verbal Playlist Config
/// </summary>
[CreateAssetMenu(fileName = "VerbalPlaylistConfig", menuName = "StandGuard/Verbal Playlist Config")]
public class VerbalPlaylistConfig : ScriptableObject
{
    [Header("Ask Phase")]
    [Tooltip("Polite requests for space or compliance")]
    public string[] askPhrases = {
        "excuse me",
        "please step back",
        "can you give me some space",
        "i need some personal space"
    };

    [Header("Tell Phase")]
    [Tooltip("Direct commands without threats")]
    public string[] tellPhrases = {
        "step back",
        "stop",
        "back off",
        "you need to leave"
    };

    [Header("Qualified Cooperation")]
    [Tooltip("Conditional statements offering alternatives")]
    public string[] qualifiedPhrases = {
        "if you stay back we can talk",
        "i don't want any trouble",
        "let's keep this civil",
        "i don't have any money"
    };

    [Header("Escalated Phase")]
    [Tooltip("Final warnings before physical response")]
    public string[] escalatedPhrases = {
        "stay back",
        "final warning",
        "i will defend myself",
        "don't come any closer"
    };

    [Header("Crisis De-Escalation")]
    [Tooltip("Distraction and redirection techniques")]
    public string[] crisisDeEscalationPhrases = {
        "let's all calm down",
        "hey what time is it",
        "excuse me do you have the time",
        "is that your bus"
    };

    [Header("Intervention Phrases")]
    [Tooltip("Bystander intervention and help-seeking")]
    public string[] interventionPhrases = {
        "leave her alone",
        "that's enough",
        "i'm calling the police",
        "security",
        "help"
    };
}
