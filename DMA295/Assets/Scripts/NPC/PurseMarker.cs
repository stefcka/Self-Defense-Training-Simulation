using UnityEngine;

/// <summary>
/// Simple marker component to identify the old lady's purse.
/// Attached at runtime when the purse is created.
/// Used by CriminalNPC to find and grab the purse.
/// </summary>
public class PurseMarker : MonoBehaviour
{
    // This is just a marker - no logic needed.
    // CriminalNPC can use GetComponent<PurseMarker>() or FindAnyObjectByType<PurseMarker>()
}
