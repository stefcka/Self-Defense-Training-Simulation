using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;

/// <summary>
/// Editor utility to set up ScanHighlightData components on objects in the BusStopScenario scene.
/// Run via menu: Tools > StandGuard > Setup Scan Highlights
/// </summary>
public static class ScanHighlightSetup
{
    private static Type _scanHighlightDataType;

    private static Type ScanHighlightDataType
    {
        get
        {
            if (_scanHighlightDataType == null)
            {
                // Find the type by name across all assemblies
                foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    _scanHighlightDataType = assembly.GetType("ScanHighlightData");
                    if (_scanHighlightDataType != null)
                        break;
                }
            }
            return _scanHighlightDataType;
        }
    }

    [MenuItem("Tools/StandGuard/Setup Scan Highlights")]
    public static void SetupScanHighlights()
    {
        if (ScanHighlightDataType == null)
        {
            EditorUtility.DisplayDialog("Error",
                "ScanHighlightData type not found. Make sure the main game code compiles first.", "OK");
            return;
        }

        // Check we're in the right scene
        var scene = EditorSceneManager.GetActiveScene();
        if (!scene.name.Contains("BusStop"))
        {
            if (!EditorUtility.DisplayDialog("Wrong Scene",
                "This tool is designed for BusStopScenario. Continue anyway?", "Yes", "No"))
            {
                return;
            }
        }

        int addedCount = 0;

        // Define scannable objects with their labels and tactical relevance
        var scannableObjects = new[]
        {
            // Exit routes
            new ScanSetupData("Sidewalk", "Exit Route", "Primary escape path - leads to public area"),
            new ScanSetupData("Street", "Exit Route", "Secondary escape route - watch for traffic"),
            new ScanSetupData("Crosswalk", "Exit Route", "Marked crossing to opposite side"),
            new ScanSetupData("Path", "Exit Route", "Alternative escape path"),

            // Cover and concealment
            new ScanSetupData("BusStop", "Bus Stop", "Designated waiting area - limited cover"),
            new ScanSetupData("Bus Stop", "Bus Stop", "Designated waiting area - limited cover"),
            new ScanSetupData("BusStopSign", "Vertical Marker", "Reference point for spatial awareness"),
            new ScanSetupData("Pole", "Vertical Cover", "Can provide minimal lateral cover"),
            new ScanSetupData("Streetlight", "Vertical Cover", "Illumination source and reference point"),
            new ScanSetupData("Lamp", "Light Source", "Area illumination - affects visibility"),

            // Obstructions and barriers
            new ScanSetupData("Bench", "Obstruction", "Seating that could impede rapid movement"),
            new ScanSetupData("TrashCan", "Improvised Barrier", "Could create distance if needed"),
            new ScanSetupData("Trash", "Improvised Barrier", "Could create distance if needed"),
            new ScanSetupData("Bin", "Improvised Barrier", "Could create distance if needed"),
            new ScanSetupData("Fence", "Barrier", "Limits movement options in that direction"),
            new ScanSetupData("Wall", "Hard Cover", "Solid barrier - potential cover"),
            new ScanSetupData("Hedge", "Soft Cover", "Concealment only - not ballistic cover"),
            new ScanSetupData("Bush", "Soft Cover", "Concealment only - not ballistic cover"),
            new ScanSetupData("Tree", "Vertical Cover", "Natural cover and concealment"),

            // Witnesses and NPCs
            new ScanSetupData("OldLady", "Potential Witness", "Bystander who may provide assistance"),
            new ScanSetupData("Old Lady", "Potential Witness", "Bystander who may provide assistance"),
            new ScanSetupData("Pedestrian", "Potential Witness", "Passerby - possible help or witness"),
            new ScanSetupData("Bystander", "Potential Witness", "Civilian in the area"),

            // Threat indicators
            new ScanSetupData("Criminal", "Threat", "Primary threat actor - maintain awareness"),
            new ScanSetupData("Homeless", "Unknown Contact", "Approaching individual - assess intent"),

            // Vehicles
            new ScanSetupData("Car", "Vehicle", "Parked vehicle - potential cover or obstruction"),
            new ScanSetupData("Bus", "Escape Vehicle", "Public transport - potential safe exit"),

            // Buildings and structures
            new ScanSetupData("House", "Building", "Nearby structure - potential refuge"),
            new ScanSetupData("Shop", "Public Space", "Commercial area - potential witnesses inside"),
            new ScanSetupData("Store", "Public Space", "Commercial area - potential witnesses inside"),
            new ScanSetupData("Door", "Entry Point", "Access to building interior"),
        };

        // Find and tag objects
        foreach (var setupData in scannableObjects)
        {
            // Find objects containing this name (case-insensitive search)
            var allObjects = GameObject.FindObjectsByType<Transform>(FindObjectsInactive.Include);

            foreach (var obj in allObjects)
            {
                if (obj.name.IndexOf(setupData.NameContains, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    // Skip if already has component
                    if (obj.GetComponent(ScanHighlightDataType) != null)
                        continue;

                    // Skip UI elements
                    if (obj.GetComponent<Canvas>() != null || obj.GetComponentInParent<Canvas>() != null)
                        continue;

                    // Skip if no renderer (invisible objects)
                    if (obj.GetComponent<Renderer>() == null && obj.GetComponentInChildren<Renderer>() == null)
                        continue;

                    // Add the component
                    var scanData = obj.gameObject.AddComponent(ScanHighlightDataType);

                    // Set properties via reflection
                    var labelField = ScanHighlightDataType.GetField("Label");
                    var relevanceField = ScanHighlightDataType.GetField("TacticalRelevance");

                    if (labelField != null)
                        labelField.SetValue(scanData, setupData.Label);
                    if (relevanceField != null)
                        relevanceField.SetValue(scanData, setupData.TacticalRelevance);

                    // Ensure object has a collider for raycasting
                    if (obj.GetComponent<Collider>() == null && obj.GetComponentInChildren<Collider>() == null)
                    {
                        // Add a box collider based on renderer bounds
                        var renderer = obj.GetComponent<Renderer>() ?? obj.GetComponentInChildren<Renderer>();
                        if (renderer != null)
                        {
                            obj.gameObject.AddComponent<BoxCollider>();
                        }
                    }

                    EditorUtility.SetDirty(obj.gameObject);
                    addedCount++;
                    Debug.Log($"[ScanHighlightSetup] Added ScanHighlightData to: {obj.name} (Label: {setupData.Label})");
                }
            }
        }

        if (addedCount > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[ScanHighlightSetup] Setup complete! Added {addedCount} ScanHighlightData components. Remember to save the scene.");
            EditorUtility.DisplayDialog("Setup Complete",
                $"Added ScanHighlightData to {addedCount} objects.\n\nRemember to save the scene (Ctrl+S).", "OK");
        }
        else
        {
            Debug.Log("[ScanHighlightSetup] No new objects found to set up.");
            EditorUtility.DisplayDialog("Setup Complete",
                "No new scannable objects found.\n\nObjects may already be set up, or object names don't match expected patterns.", "OK");
        }
    }

    private struct ScanSetupData
    {
        public string NameContains;
        public string Label;
        public string TacticalRelevance;

        public ScanSetupData(string nameContains, string label, string tacticalRelevance)
        {
            NameContains = nameContains;
            Label = label;
            TacticalRelevance = tacticalRelevance;
        }
    }

    [MenuItem("Tools/StandGuard/List Scannable Objects")]
    public static void ListScannableObjects()
    {
        if (ScanHighlightDataType == null)
        {
            Debug.Log("[ScanHighlightSetup] ScanHighlightData type not found.");
            return;
        }

        var allScannable = GameObject.FindObjectsByType(ScanHighlightDataType, FindObjectsInactive.Include);

        if (allScannable.Length == 0)
        {
            Debug.Log("[ScanHighlightSetup] No ScanHighlightData components found in scene.");
            return;
        }

        Debug.Log($"[ScanHighlightSetup] Found {allScannable.Length} scannable objects:");

        var labelField = ScanHighlightDataType.GetField("Label");
        var relevanceField = ScanHighlightDataType.GetField("TacticalRelevance");

        foreach (var obj in allScannable)
        {
            var component = obj as Component;
            if (component == null) continue;

            string label = labelField?.GetValue(obj) as string ?? "Unknown";
            string relevance = relevanceField?.GetValue(obj) as string ?? "";
            Debug.Log($"  - {component.gameObject.name}: \"{label}\" - {relevance}");
        }
    }

    [MenuItem("Tools/StandGuard/Clear All Scan Highlights")]
    public static void ClearAllScanHighlights()
    {
        if (ScanHighlightDataType == null)
        {
            Debug.Log("[ScanHighlightSetup] ScanHighlightData type not found.");
            return;
        }

        if (!EditorUtility.DisplayDialog("Confirm Clear",
            "Remove all ScanHighlightData components from the scene?", "Yes", "Cancel"))
        {
            return;
        }

        var allScannable = GameObject.FindObjectsByType(ScanHighlightDataType, FindObjectsInactive.Include);
        int count = allScannable.Length;

        foreach (var obj in allScannable)
        {
            UnityEngine.Object.DestroyImmediate(obj);
        }

        if (count > 0)
        {
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"[ScanHighlightSetup] Removed {count} ScanHighlightData components.");
        }
    }
}
