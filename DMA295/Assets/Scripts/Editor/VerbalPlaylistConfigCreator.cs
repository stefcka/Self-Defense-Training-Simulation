using UnityEngine;
using UnityEditor;
using System.IO;

/// <summary>
/// Editor utility to create and manage VerbalPlaylistConfig assets.
/// </summary>
public static class VerbalPlaylistConfigCreator
{
    private const string AssetPath = "Assets/ScriptableObjects/DefaultVerbalPlaylistConfig.asset";

    [MenuItem("StandGuard/Create Default Verbal Playlist Config")]
    public static void CreateDefaultConfig()
    {
        // Ensure directory exists
        string directory = Path.GetDirectoryName(AssetPath);
        if (!Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
            AssetDatabase.Refresh();
        }

        // Check if asset already exists
        var existing = AssetDatabase.LoadAssetAtPath<VerbalPlaylistConfig>(AssetPath);
        if (existing != null)
        {
            Debug.Log($"[VerbalPlaylistConfig] Asset already exists at {AssetPath}");
            Selection.activeObject = existing;
            EditorGUIUtility.PingObject(existing);
            return;
        }

        // Create new asset
        var config = ScriptableObject.CreateInstance<VerbalPlaylistConfig>();
        AssetDatabase.CreateAsset(config, AssetPath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[VerbalPlaylistConfig] Created asset at {AssetPath}");
        Selection.activeObject = config;
        EditorGUIUtility.PingObject(config);
    }

    [MenuItem("StandGuard/Auto-Assign Verbal Playlist Config in Scene")]
    public static void AutoAssignInScene()
    {
        // Find or create the config asset
        var config = AssetDatabase.LoadAssetAtPath<VerbalPlaylistConfig>(AssetPath);
        if (config == null)
        {
            CreateDefaultConfig();
            config = AssetDatabase.LoadAssetAtPath<VerbalPlaylistConfig>(AssetPath);
        }

        if (config == null)
        {
            Debug.LogError("[VerbalPlaylistConfig] Failed to create or find config asset");
            return;
        }

        // Find VoiceInputManager in scene
        var voiceManager = Object.FindAnyObjectByType<VoiceInputManager>();
        if (voiceManager == null)
        {
            Debug.LogWarning("[VerbalPlaylistConfig] No VoiceInputManager found in current scene");
            return;
        }

        // Use SerializedObject to modify the field
        var serializedObject = new SerializedObject(voiceManager);
        var playlistConfigProp = serializedObject.FindProperty("playlistConfig");

        if (playlistConfigProp != null)
        {
            playlistConfigProp.objectReferenceValue = config;
            serializedObject.ApplyModifiedProperties();
            EditorUtility.SetDirty(voiceManager);

            Debug.Log($"[VerbalPlaylistConfig] Assigned config to VoiceInputManager in scene");
        }
        else
        {
            Debug.LogError("[VerbalPlaylistConfig] Could not find playlistConfig field on VoiceInputManager");
        }
    }
}
