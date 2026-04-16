using UnityEngine;

/// <summary>
/// Component attached to objects that can be scanned during the scanning phase.
/// Contains label and tactical relevance information for training feedback.
/// </summary>
public class ScanHighlightData : MonoBehaviour
{
    [Tooltip("Short label shown above the object (e.g., 'Exit Route')")]
    public string Label = "Object";

    [Tooltip("Tactical relevance description for training feedback")]
    [TextArea(2, 4)]
    public string TacticalRelevance = "";
}
