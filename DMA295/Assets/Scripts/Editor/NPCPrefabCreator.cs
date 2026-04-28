using UnityEngine;
using UnityEditor;
using System.IO;

/// <summary>
/// Editor tool to create NPC prefabs from Stefanie's FBX models.
/// Menu: Tools > StandGuard > Create NPC Prefabs
/// </summary>
public class NPCPrefabCreator : Editor
{
    private const string STEFANIE_ASSETS_PATH = "Assets/Stefanie's Work/NPC Animations";
    private const string PREFAB_OUTPUT_PATH = "Assets/Prefabs";

    [MenuItem("Tools/StandGuard/Create NPC Prefabs from Stefanie's Models")]
    public static void CreateNPCPrefabs()
    {
        int created = 0;

        // Ensure output directory exists
        if (!AssetDatabase.IsValidFolder(PREFAB_OUTPUT_PATH))
        {
            AssetDatabase.CreateFolder("Assets", "Prefabs");
        }

        // Create OldLady prefab
        if (CreateOldLadyPrefab())
            created++;

        // Create Pedestrian prefab
        if (CreatePedestrianPrefab())
            created++;

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog("NPC Prefab Creator",
            $"Created {created} NPC prefab(s).\n\nCheck the Prefabs folder.",
            "OK");
    }

    private static bool CreateOldLadyPrefab()
    {
        string fbxPath = $"{STEFANIE_ASSETS_PATH}/OldLady.fbx";
        string controllerPath = $"{STEFANIE_ASSETS_PATH}/OldLady.controller";
        string prefabPath = $"{PREFAB_OUTPUT_PATH}/OldLady.prefab";

        // Check if FBX exists
        GameObject modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (modelPrefab == null)
        {
            Debug.LogError($"[NPCPrefabCreator] Could not find OldLady.fbx at {fbxPath}");
            return false;
        }

        // Check if prefab already exists
        if (File.Exists(prefabPath))
        {
            if (!EditorUtility.DisplayDialog("Prefab Exists",
                "OldLady.prefab already exists. Overwrite?",
                "Overwrite", "Skip"))
            {
                return false;
            }
        }

        // Instantiate the model
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(modelPrefab);
        instance.name = "OldLady";

        // Add OldLadyNPC component
        var npcComponent = instance.AddComponent<OldLadyNPC>();

        // Setup Animator
        var animator = instance.GetComponent<Animator>();
        if (animator == null)
            animator = instance.AddComponent<Animator>();

        // Load and assign animation controller
        var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controllerPath);
        if (controller != null)
        {
            animator.runtimeAnimatorController = controller;
        }
        else
        {
            Debug.LogWarning($"[NPCPrefabCreator] Could not find OldLady.controller at {controllerPath}");
        }

        // Add NavMeshAgent
        var navAgent = instance.GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (navAgent == null)
            navAgent = instance.AddComponent<UnityEngine.AI.NavMeshAgent>();

        navAgent.speed = 0.8f;
        navAgent.angularSpeed = 120f;
        navAgent.acceleration = 8f;
        navAgent.stoppingDistance = 0.5f;

        // Add AudioSource for voice
        var audioSource = instance.GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = instance.AddComponent<AudioSource>();

        audioSource.spatialBlend = 1f;
        audioSource.minDistance = 1f;
        audioSource.maxDistance = 15f;
        audioSource.playOnAwake = false;

        // Add CapsuleCollider for interaction detection
        var collider = instance.GetComponent<CapsuleCollider>();
        if (collider == null)
            collider = instance.AddComponent<CapsuleCollider>();

        collider.center = new Vector3(0, 0.9f, 0);
        collider.radius = 0.3f;
        collider.height = 1.8f;

        // Save as prefab
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
        DestroyImmediate(instance);

        if (prefab != null)
        {
            Debug.Log($"[NPCPrefabCreator] Created OldLady.prefab at {prefabPath}");
            return true;
        }

        return false;
    }

    private static bool CreatePedestrianPrefab()
    {
        string fbxPath = $"{STEFANIE_ASSETS_PATH}/Pedestrian.fbx";
        string controllerPath = $"{STEFANIE_ASSETS_PATH}/Pedestrian.controller";
        string prefabPath = $"{PREFAB_OUTPUT_PATH}/Pedestrian.prefab";

        // Check if FBX exists
        GameObject modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (modelPrefab == null)
        {
            Debug.LogError($"[NPCPrefabCreator] Could not find Pedestrian.fbx at {fbxPath}");
            return false;
        }

        // Check if prefab already exists
        if (File.Exists(prefabPath))
        {
            if (!EditorUtility.DisplayDialog("Prefab Exists",
                "Pedestrian.prefab already exists. Overwrite?",
                "Overwrite", "Skip"))
            {
                return false;
            }
        }

        // Instantiate the model
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(modelPrefab);
        instance.name = "Pedestrian";

        // Add PedestrianNPC component
        var npcComponent = instance.AddComponent<PedestrianNPC>();

        // Setup Animator
        var animator = instance.GetComponent<Animator>();
        if (animator == null)
            animator = instance.AddComponent<Animator>();

        // Load and assign animation controller
        var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controllerPath);
        if (controller != null)
        {
            animator.runtimeAnimatorController = controller;
        }
        else
        {
            Debug.LogWarning($"[NPCPrefabCreator] Could not find Pedestrian.controller at {controllerPath}");
        }

        // Add NavMeshAgent
        var navAgent = instance.GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (navAgent == null)
            navAgent = instance.AddComponent<UnityEngine.AI.NavMeshAgent>();

        navAgent.speed = 1.4f;
        navAgent.angularSpeed = 120f;
        navAgent.acceleration = 8f;
        navAgent.stoppingDistance = 0.5f;

        // Add AudioSource for muttering
        var audioSource = instance.GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = instance.AddComponent<AudioSource>();

        audioSource.spatialBlend = 1f;
        audioSource.minDistance = 1f;
        audioSource.maxDistance = 10f;
        audioSource.playOnAwake = false;

        // Add CapsuleCollider for interaction detection
        var collider = instance.GetComponent<CapsuleCollider>();
        if (collider == null)
            collider = instance.AddComponent<CapsuleCollider>();

        collider.center = new Vector3(0, 0.9f, 0);
        collider.radius = 0.3f;
        collider.height = 1.8f;

        // Save as prefab
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
        DestroyImmediate(instance);

        if (prefab != null)
        {
            Debug.Log($"[NPCPrefabCreator] Created Pedestrian.prefab at {prefabPath}");
            return true;
        }

        return false;
    }

    [MenuItem("Tools/StandGuard/Validate Stefanie's NPC Assets")]
    public static void ValidateAssets()
    {
        bool allFound = true;
        string report = "Stefanie's NPC Asset Validation:\n\n";

        // Check OldLady
        string oldLadyFbx = $"{STEFANIE_ASSETS_PATH}/OldLady.fbx";
        string oldLadyController = $"{STEFANIE_ASSETS_PATH}/OldLady.controller";

        if (AssetDatabase.LoadAssetAtPath<GameObject>(oldLadyFbx) != null)
            report += "✓ OldLady.fbx found\n";
        else
        {
            report += "✗ OldLady.fbx NOT FOUND\n";
            allFound = false;
        }

        if (AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(oldLadyController) != null)
            report += "✓ OldLady.controller found\n";
        else
        {
            report += "✗ OldLady.controller NOT FOUND\n";
            allFound = false;
        }

        report += "\n";

        // Check Pedestrian
        string pedestrianFbx = $"{STEFANIE_ASSETS_PATH}/Pedestrian.fbx";
        string pedestrianController = $"{STEFANIE_ASSETS_PATH}/Pedestrian.controller";

        if (AssetDatabase.LoadAssetAtPath<GameObject>(pedestrianFbx) != null)
            report += "✓ Pedestrian.fbx found\n";
        else
        {
            report += "✗ Pedestrian.fbx NOT FOUND\n";
            allFound = false;
        }

        if (AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(pedestrianController) != null)
            report += "✓ Pedestrian.controller found\n";
        else
        {
            report += "✗ Pedestrian.controller NOT FOUND\n";
            allFound = false;
        }

        report += "\n";

        if (allFound)
            report += "All assets found! Ready to create prefabs.";
        else
            report += "Some assets missing. Check the paths above.";

        EditorUtility.DisplayDialog("Asset Validation", report, "OK");
    }
}
