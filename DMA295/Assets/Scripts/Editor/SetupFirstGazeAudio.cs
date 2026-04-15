using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Editor utility to add FirstGazeAudioTrigger component to CriminalNPC.
/// </summary>
public class SetupFirstGazeAudio : EditorWindow
{
    [MenuItem("StandGuard/Setup First Gaze Audio on Criminal NPC")]
    public static void SetupInCurrentScene()
    {
        // Find CriminalNPC in scene
        var criminalNPC = GameObject.FindAnyObjectByType<CriminalNPC>();

        if (criminalNPC == null)
        {
            Debug.LogWarning("[SetupFirstGazeAudio] No CriminalNPC found in current scene.");
            EditorUtility.DisplayDialog("Setup First Gaze Audio",
                "No CriminalNPC found in the current scene.\nOpen BusStopScenario first.",
                "OK");
            return;
        }

        // Check if component already exists
        var existingTrigger = criminalNPC.GetComponent<FirstGazeAudioTrigger>();
        if (existingTrigger != null)
        {
            Debug.Log("[SetupFirstGazeAudio] FirstGazeAudioTrigger already exists on CriminalNPC.");
            EditorUtility.DisplayDialog("Setup First Gaze Audio",
                "FirstGazeAudioTrigger component already exists on CriminalNPC.",
                "OK");
            return;
        }

        // Add the component
        var trigger = criminalNPC.gameObject.AddComponent<FirstGazeAudioTrigger>();

        // Mark scene dirty
        EditorUtility.SetDirty(criminalNPC.gameObject);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

        Debug.Log("[SetupFirstGazeAudio] Added FirstGazeAudioTrigger to CriminalNPC.");
        EditorUtility.DisplayDialog("Setup First Gaze Audio",
            "Successfully added FirstGazeAudioTrigger to CriminalNPC.\n\nThe audio will play when the player first looks at the criminal NPC.\n\nRemember to save the scene!",
            "OK");
    }

    [MenuItem("StandGuard/Setup First Gaze Audio In All Scenes")]
    public static void SetupInAllScenes()
    {
        string[] sceneGuids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" });
        int scenesModified = 0;

        foreach (string guid in sceneGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Debug.Log($"[SetupFirstGazeAudio] Processing: {path}");

            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

            var criminalNPC = GameObject.FindAnyObjectByType<CriminalNPC>();
            if (criminalNPC != null)
            {
                var existingTrigger = criminalNPC.GetComponent<FirstGazeAudioTrigger>();
                if (existingTrigger == null)
                {
                    criminalNPC.gameObject.AddComponent<FirstGazeAudioTrigger>();
                    EditorUtility.SetDirty(criminalNPC.gameObject);
                    EditorSceneManager.SaveScene(scene);
                    scenesModified++;
                    Debug.Log($"[SetupFirstGazeAudio] Added to CriminalNPC in: {path}");
                }
            }
        }

        Debug.Log($"[SetupFirstGazeAudio] Complete! Modified {scenesModified} scenes.");
        EditorUtility.DisplayDialog("Setup First Gaze Audio",
            $"Complete!\nModified {scenesModified} scenes with CriminalNPC.",
            "OK");
    }
}
