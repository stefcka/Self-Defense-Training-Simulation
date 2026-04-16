using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;

/// <summary>
/// Validates scene for missing references and common issues.
/// </summary>
public class SceneValidator : EditorWindow
{
    private Vector2 scrollPos;
    private List<string> issues = new List<string>();

    [MenuItem("StandGuard/Validate Current Scene")]
    public static void ValidateCurrentScene()
    {
        var window = GetWindow<SceneValidator>("Scene Validator");
        window.RunValidation();
    }

    private void RunValidation()
    {
        issues.Clear();
        var scene = EditorSceneManager.GetActiveScene();
        Debug.Log($"[Validator] Validating {scene.name}...");

        // Get all root objects
        var rootObjects = scene.GetRootGameObjects();

        foreach (var root in rootObjects)
        {
            ValidateGameObject(root);
        }

        // Check for specific managers
        ValidateManagers();

        if (issues.Count == 0)
        {
            issues.Add("No issues found!");
            Debug.Log("[Validator] No issues found!");
        }
        else
        {
            Debug.Log($"[Validator] Found {issues.Count} issues:");
            foreach (var issue in issues)
            {
                if (issue.StartsWith("MISSING"))
                    Debug.LogError($"[Validator] {issue}");
                else if (issue.StartsWith("WARNING") || issue.StartsWith("NULL") || issue.StartsWith("UNASSIGNED"))
                    Debug.LogWarning($"[Validator] {issue}");
                else
                    Debug.Log($"[Validator] {issue}");
            }
        }

        Repaint();
    }

    private void ValidateGameObject(GameObject go)
    {
        // Check for missing scripts
        var components = go.GetComponents<Component>();
        for (int i = 0; i < components.Length; i++)
        {
            if (components[i] == null)
            {
                issues.Add($"MISSING SCRIPT: {GetPath(go)} (component index {i})");
            }
        }

        // Check MonoBehaviour fields for null references
        foreach (var comp in components)
        {
            if (comp == null) continue;
            ValidateComponent(go, comp);
        }

        // Recurse to children
        foreach (Transform child in go.transform)
        {
            ValidateGameObject(child.gameObject);
        }
    }

    private void ValidateComponent(GameObject go, Component comp)
    {
        // Only validate custom scripts, not Unity built-in components
        var compType = comp.GetType();
        if (compType.Namespace != null && compType.Namespace.StartsWith("Unity"))
            return;

        var so = new SerializedObject(comp);
        var prop = so.GetIterator();

        while (prop.NextVisible(true))
        {
            // Only check object references that appear to be required (no "optional" in name)
            if (prop.propertyType == SerializedPropertyType.ObjectReference)
            {
                string propName = prop.name.ToLower();
                bool isOptional = propName.Contains("optional") || propName.Contains("fallback");
                bool isArray = prop.propertyPath.Contains("Array");

                // Skip optional fields, array elements, and private Unity fields
                if (!isOptional && !isArray && !prop.name.StartsWith("m_"))
                {
                    if (prop.objectReferenceValue == null)
                    {
                        // Only report if it looks like a required field (prefab, spawn, target, etc.)
                        if (propName.Contains("prefab") || propName.Contains("spawn") ||
                            propName.Contains("target") || propName.Contains("manager"))
                        {
                            issues.Add($"NULL FIELD: {GetPath(go)} -> {compType.Name}.{prop.name}");
                        }
                    }
                }
            }
        }
    }

    private void ValidateManagers()
    {
        // Check NPCManager
        var npcManager = Object.FindAnyObjectByType<NPCManager>();
        if (npcManager != null)
        {
            var so = new SerializedObject(npcManager);

            CheckField(so, "pedestrianPrefab", "NPCManager");
            CheckField(so, "oldLadyPrefab", "NPCManager");
            CheckField(so, "homelessPrefab", "NPCManager");
            CheckField(so, "criminalPrefab", "NPCManager");
            CheckField(so, "busDriverPrefab", "NPCManager");
        }
        else
        {
            issues.Add("WARNING: No NPCManager found in scene");
        }

        // Check GameManager
        var gameManager = Object.FindAnyObjectByType<GameManager>();
        if (gameManager == null)
        {
            issues.Add("WARNING: No GameManager found in scene");
        }

        // Check ScenarioStateMachine
        var stateMachine = Object.FindAnyObjectByType<ScenarioStateMachine>();
        if (stateMachine == null)
        {
            issues.Add("WARNING: No ScenarioStateMachine found in scene");
        }

        // Check for VR Rig
        var ovrManager = Object.FindAnyObjectByType<OVRManager>();
        if (ovrManager == null)
        {
            issues.Add("WARNING: No OVRManager/VR Rig found in scene");
        }
    }

    private void CheckField(SerializedObject so, string fieldName, string context)
    {
        var prop = so.FindProperty(fieldName);
        if (prop != null && prop.propertyType == SerializedPropertyType.ObjectReference)
        {
            if (prop.objectReferenceValue == null)
            {
                issues.Add($"UNASSIGNED: {context}.{fieldName}");
            }
        }
    }

    private string GetPath(GameObject go)
    {
        string path = go.name;
        Transform parent = go.transform.parent;
        while (parent != null)
        {
            path = parent.name + "/" + path;
            parent = parent.parent;
        }
        return path;
    }

    private void OnGUI()
    {
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Run Validation", GUILayout.Height(30)))
        {
            RunValidation();
        }
        if (GUILayout.Button("Clear", GUILayout.Height(30)))
        {
            issues.Clear();
            Repaint();
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField($"Issues Found: {issues.Count}", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);
        foreach (var issue in issues)
        {
            if (issue.StartsWith("MISSING"))
            {
                GUI.color = Color.red;
            }
            else if (issue.StartsWith("WARNING") || issue.StartsWith("UNASSIGNED"))
            {
                GUI.color = Color.yellow;
            }
            else
            {
                GUI.color = Color.green;
            }

            EditorGUILayout.LabelField(issue, EditorStyles.wordWrappedLabel);
            GUI.color = Color.white;
        }
        EditorGUILayout.EndScrollView();
    }
}
