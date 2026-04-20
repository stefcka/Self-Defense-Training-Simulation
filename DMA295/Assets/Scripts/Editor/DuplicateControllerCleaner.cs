using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Editor utility to find and remove duplicate Oculus controller objects in scenes.
/// These duplicates cause significant performance issues.
/// </summary>
public class DuplicateControllerCleaner : EditorWindow
{
    private Vector2 scrollPos;
    private List<string> logMessages = new List<string>();

    [MenuItem("StandGuard/Clean Duplicate Controllers")]
    public static void ShowWindow()
    {
        GetWindow<DuplicateControllerCleaner>("Controller Cleaner");
    }

    [MenuItem("StandGuard/Auto-Clean All Scenes (Duplicates)")]
    public static void AutoCleanAllScenes()
    {
        string[] scenePaths = new string[]
        {
            "Assets/Scenes/TutorialHub.unity",
            "Assets/Scenes/MainMenu.unity",
            "Assets/Scenes/Debrief.unity"
        };

        foreach (var scenePath in scenePaths)
        {
            Debug.Log($"[DuplicateCleaner] Processing: {scenePath}");

            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"[DuplicateCleaner] Failed to open: {scenePath}");
                continue;
            }

            int removed = CleanCurrentScene();

            if (removed > 0)
            {
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"[DuplicateCleaner] Saved {scenePath} - removed {removed} duplicates");
            }
            else
            {
                Debug.Log($"[DuplicateCleaner] No duplicates in {scenePath}");
            }
        }

        Debug.Log("[DuplicateCleaner] All scenes processed!");
    }

    private void OnGUI()
    {
        GUILayout.Label("Duplicate Controller Cleaner", EditorStyles.boldLabel);
        GUILayout.Space(10);

        if (GUILayout.Button("Scan Current Scene"))
        {
            ScanCurrentScene();
        }

        if (GUILayout.Button("Clean Current Scene"))
        {
            int removed = CleanCurrentScene();
            logMessages.Add($"Removed {removed} duplicate objects");
        }

        GUILayout.Space(10);

        if (GUILayout.Button("Clean All Problem Scenes"))
        {
            AutoCleanAllScenes();
        }

        GUILayout.Space(20);
        GUILayout.Label("Log:", EditorStyles.boldLabel);

        scrollPos = GUILayout.BeginScrollView(scrollPos, GUILayout.Height(300));
        foreach (var msg in logMessages)
        {
            GUILayout.Label(msg);
        }
        GUILayout.EndScrollView();

        if (GUILayout.Button("Clear Log"))
        {
            logMessages.Clear();
        }
    }

    private void ScanCurrentScene()
    {
        logMessages.Clear();
        logMessages.Add($"Scanning: {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");

        var duplicateNames = new string[]
        {
            "left_oculus_controller_world",
            "right_oculus_controller_world",
            "left_oculus_controller_mesh",
            "right_oculus_controller_mesh",
            "left_touch_controller_model_skel",
            "right_touch_controller_model_skel"
        };

        foreach (var objName in duplicateNames)
        {
            var objects = FindAllByName(objName);
            if (objects.Count > 1)
            {
                logMessages.Add($"  DUPLICATE: {objName} x{objects.Count}");
                foreach (var obj in objects)
                {
                    logMessages.Add($"    - {GetFullPath(obj)}");
                }
            }
            else if (objects.Count == 1)
            {
                logMessages.Add($"  OK: {objName} x1");
            }
        }

        // Check for duplicate BuildingBlocks
        var buildingBlocks = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(g => g.name.Contains("[BuildingBlock]"))
            .GroupBy(g => g.name)
            .Where(group => group.Count() > 1);

        foreach (var group in buildingBlocks)
        {
            logMessages.Add($"  DUPLICATE BuildingBlock: {group.Key} x{group.Count()}");
        }
    }

    private static int CleanCurrentScene()
    {
        int totalRemoved = 0;

        // Names of objects that should only exist once
        var uniqueNames = new string[]
        {
            "left_oculus_controller_world",
            "right_oculus_controller_world",
            "left_oculus_controller_mesh",
            "right_oculus_controller_mesh",
            "left_touch_controller_model_skel",
            "right_touch_controller_model_skel",
            "prp00002questController_animrig:f_world"
        };

        foreach (var objName in uniqueNames)
        {
            var objects = FindAllByName(objName);
            if (objects.Count > 1)
            {
                // Keep the first one (usually the one in the main rig), remove others
                // Prefer keeping one under OVRCameraRig or XR Origin
                GameObject toKeep = objects.FirstOrDefault(o =>
                    GetFullPath(o).Contains("OVRCameraRig") ||
                    GetFullPath(o).Contains("XR Origin") ||
                    GetFullPath(o).Contains("[BuildingBlock]")) ?? objects[0];

                foreach (var obj in objects)
                {
                    if (obj != toKeep)
                    {
                        Debug.Log($"[DuplicateCleaner] Removing duplicate: {GetFullPath(obj)}");
                        Object.DestroyImmediate(obj);
                        totalRemoved++;
                    }
                }
            }
        }

        // Clean duplicate BuildingBlocks (keep only one of each type)
        var allObjects = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var buildingBlockGroups = allObjects
            .Where(g => g != null && g.name.Contains("[BuildingBlock]"))
            .GroupBy(g => g.name)
            .Where(group => group.Count() > 1);

        foreach (var group in buildingBlockGroups)
        {
            var list = group.ToList();
            // Keep the first one
            for (int i = 1; i < list.Count; i++)
            {
                if (list[i] != null)
                {
                    Debug.Log($"[DuplicateCleaner] Removing duplicate BuildingBlock: {list[i].name}");
                    Object.DestroyImmediate(list[i]);
                    totalRemoved++;
                }
            }
        }

        return totalRemoved;
    }

    private static List<GameObject> FindAllByName(string name)
    {
        return Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(g => g.name == name)
            .ToList();
    }

    private static string GetFullPath(GameObject obj)
    {
        string path = obj.name;
        Transform parent = obj.transform.parent;
        while (parent != null)
        {
            path = parent.name + "/" + path;
            parent = parent.parent;
        }
        return path;
    }
}
