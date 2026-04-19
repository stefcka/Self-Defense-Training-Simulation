using UnityEngine;
using TMPro;

/// <summary>
/// Sets up the tutorial hub with 5 color-coded doors.
///
/// Per issue #96: "Create 5 distinct door models or door-frame markers in the
/// training room, each color-coded for a tutorial module:
/// (1) Yellow - Situational Awareness
/// (2) Blue - Criminal Psychology
/// (3) Green - MUC and Verbal Playlist
/// (4) Red - Physical Defense
/// (5) Purple - Mental Preparedness"
///
/// This script creates the doors at runtime if prefab is provided,
/// or can be used to configure existing door objects in the scene.
/// </summary>
public class TutorialHubSetup : MonoBehaviour
{
    [Header("Door Configuration")]
    [SerializeField] private TutorialDoor[] existingDoors;
    [SerializeField] private GameObject doorPrefab;
    [SerializeField] private Transform doorParent;

    [Header("Layout")]
    [SerializeField] private float doorSpacing = 3f;
    [SerializeField] private float doorArcRadius = 5f;
    [SerializeField] private float doorArcAngle = 120f; // Total arc in degrees
    [SerializeField] private float doorHeight = 0f;
    [SerializeField] private bool faceCenter = true;

    [Header("Visual Prefabs")]
    [SerializeField] private GameObject lockIconPrefab;
    [SerializeField] private GameObject checkmarkIconPrefab;
    [SerializeField] private GameObject starIconPrefab;
    [SerializeField] private Material doorMaterial;
    [SerializeField] private Material frameMaterial;

    [Header("Module Data")]
    private readonly ModuleData[] moduleData = new ModuleData[]
    {
        new ModuleData { Index = 0, Name = "Situational\nAwareness", Color = new Color(1f, 0.9f, 0.2f) },
        new ModuleData { Index = 1, Name = "Criminal\nPsychology", Color = new Color(0.2f, 0.5f, 1f) },
        new ModuleData { Index = 2, Name = "MUC &\nVerbal Playlist", Color = new Color(0.2f, 0.8f, 0.3f) },
        new ModuleData { Index = 3, Name = "Physical\nDefense", Color = new Color(1f, 0.3f, 0.2f) },
        new ModuleData { Index = 4, Name = "Mental\nPreparedness", Color = new Color(0.7f, 0.3f, 1f) }
    };

    [System.Serializable]
    private class ModuleData
    {
        public int Index;
        public string Name;
        public Color Color;
    }

    private TutorialDoor[] createdDoors;

    private void Start()
    {
        SetupDoors();
        EnsureHandPointerUI();
    }

    /// <summary>
    /// Ensures HandPointerUI exists for controller pointer interaction.
    /// This provides the visual ray and handles pointing/trigger input.
    /// </summary>
    private void EnsureHandPointerUI()
    {
        if (FindAnyObjectByType<HandPointerUI>() == null)
        {
            GameObject pointerObj = new GameObject("HandPointerUI");
            pointerObj.AddComponent<HandPointerUI>();
            Debug.Log("[TutorialHubSetup] Added HandPointerUI for controller interaction");
        }
    }

    /// <summary>
    /// Sets up all tutorial doors either from existing references or by creating new ones.
    /// </summary>
    public void SetupDoors()
    {
        if (existingDoors != null && existingDoors.Length == 5)
        {
            // Configure existing doors
            ConfigureExistingDoors();
        }
        else if (doorPrefab != null)
        {
            // Create doors from prefab
            CreateDoorsFromPrefab();
        }
        else
        {
            // Create basic door placeholders
            CreateBasicDoors();
        }
    }

    private void ConfigureExistingDoors()
    {
        for (int i = 0; i < existingDoors.Length && i < 5; i++)
        {
            if (existingDoors[i] != null)
            {
                existingDoors[i].SetModuleIndex(i);
            }
        }

        createdDoors = existingDoors;
        Debug.Log("[TutorialHubSetup] Configured 5 existing doors");
    }

    private void CreateDoorsFromPrefab()
    {
        if (doorParent == null)
        {
            doorParent = new GameObject("TutorialDoors").transform;
            doorParent.SetParent(transform);
            doorParent.localPosition = Vector3.zero;
        }

        createdDoors = new TutorialDoor[5];

        for (int i = 0; i < 5; i++)
        {
            Vector3 position = CalculateDoorPosition(i);
            Quaternion rotation = CalculateDoorRotation(i, position);

            GameObject doorObj = Instantiate(doorPrefab, position, rotation, doorParent);
            doorObj.name = $"TutorialDoor_{moduleData[i].Name.Replace("\n", "_")}";

            TutorialDoor door = doorObj.GetComponent<TutorialDoor>();
            if (door == null)
            {
                door = doorObj.AddComponent<TutorialDoor>();
            }

            door.SetModuleIndex(i);
            createdDoors[i] = door;
        }

        Debug.Log("[TutorialHubSetup] Created 5 doors from prefab");
    }

    private void CreateBasicDoors()
    {
        if (doorParent == null)
        {
            doorParent = new GameObject("TutorialDoors").transform;
            doorParent.SetParent(transform);
            doorParent.localPosition = Vector3.zero;
        }

        createdDoors = new TutorialDoor[5];

        for (int i = 0; i < 5; i++)
        {
            Vector3 position = CalculateDoorPosition(i);
            Quaternion rotation = CalculateDoorRotation(i, position);

            GameObject doorObj = CreateBasicDoorObject(i, position, rotation);
            doorObj.transform.SetParent(doorParent);

            TutorialDoor door = doorObj.AddComponent<TutorialDoor>();
            door.SetModuleIndex(i);
            createdDoors[i] = door;
        }

        Debug.Log("[TutorialHubSetup] Created 5 basic placeholder doors");
    }

    private Vector3 CalculateDoorPosition(int index)
    {
        // Distribute doors in an arc
        float startAngle = -doorArcAngle / 2f;
        float angleStep = doorArcAngle / 4f; // 4 gaps for 5 doors
        float angle = startAngle + (index * angleStep);
        float radians = angle * Mathf.Deg2Rad;

        return new Vector3(
            Mathf.Sin(radians) * doorArcRadius,
            doorHeight,
            Mathf.Cos(radians) * doorArcRadius
        );
    }

    private Quaternion CalculateDoorRotation(int index, Vector3 position)
    {
        if (faceCenter)
        {
            // Face the center of the room
            Vector3 toCenter = -position;
            toCenter.y = 0;
            return Quaternion.LookRotation(toCenter);
        }
        else
        {
            // Face forward
            return Quaternion.identity;
        }
    }

    private GameObject CreateBasicDoorObject(int index, Vector3 position, Quaternion rotation)
    {
        ModuleData data = moduleData[index];

        // Create door parent
        GameObject doorObj = new GameObject($"TutorialDoor_{index}_{data.Name.Replace("\n", "_")}");
        doorObj.transform.position = position;
        doorObj.transform.rotation = rotation;

        // Create door frame (outer rectangle)
        GameObject frame = GameObject.CreatePrimitive(PrimitiveType.Cube);
        frame.name = "Frame";
        frame.transform.SetParent(doorObj.transform);
        frame.transform.localPosition = Vector3.zero;
        frame.transform.localScale = new Vector3(1.2f, 2.2f, 0.1f);

        // Apply frame material (use sharedMaterial to avoid edit mode leaks)
        Renderer frameRenderer = frame.GetComponent<Renderer>();
        Material frameMat = CreateRuntimeMaterial(frameMaterial, data.Color * 0.7f);
        SetRendererMaterial(frameRenderer, frameMat);

        // Create door panel (inner rectangle)
        GameObject door = GameObject.CreatePrimitive(PrimitiveType.Cube);
        door.name = "Door";
        door.transform.SetParent(doorObj.transform);
        door.transform.localPosition = new Vector3(0, 0, 0.02f);
        door.transform.localScale = new Vector3(1f, 2f, 0.08f);

        // Apply door material (use sharedMaterial to avoid edit mode leaks)
        Renderer doorRenderer = door.GetComponent<Renderer>();
        Material doorMat = CreateRuntimeMaterial(doorMaterial, data.Color, true, data.Color * 0.3f);
        SetRendererMaterial(doorRenderer, doorMat);

        // Create title text
        GameObject titleObj = new GameObject("TitleText");
        titleObj.transform.SetParent(doorObj.transform);
        titleObj.transform.localPosition = new Vector3(0, 1.5f, 0.1f);
        titleObj.transform.localRotation = Quaternion.identity;

        TextMeshPro titleText = titleObj.AddComponent<TextMeshPro>();
        titleText.text = data.Name;
        titleText.fontSize = 0.5f;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.color = Color.white;

        // Create status text
        GameObject statusObj = new GameObject("StatusText");
        statusObj.transform.SetParent(doorObj.transform);
        statusObj.transform.localPosition = new Vector3(0, 0.3f, 0.1f);
        statusObj.transform.localRotation = Quaternion.identity;

        TextMeshPro statusText = statusObj.AddComponent<TextMeshPro>();
        statusText.text = "Look to Enter";
        statusText.fontSize = 0.3f;
        statusText.alignment = TextAlignmentOptions.Center;
        statusText.color = Color.white;

        // Create lock icon placeholder
        GameObject lockIcon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        lockIcon.name = "LockIcon";
        lockIcon.transform.SetParent(doorObj.transform);
        lockIcon.transform.localPosition = new Vector3(0, 0.8f, 0.1f);
        lockIcon.transform.localScale = Vector3.one * 0.15f;
        SetRendererMaterial(lockIcon.GetComponent<Renderer>(), CreateRuntimeMaterial(null, Color.red));
        lockIcon.SetActive(false);

        // Create checkmark icon placeholder
        GameObject checkIcon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        checkIcon.name = "CheckmarkIcon";
        checkIcon.transform.SetParent(doorObj.transform);
        checkIcon.transform.localPosition = new Vector3(0.4f, 1.5f, 0.1f);
        checkIcon.transform.localScale = Vector3.one * 0.1f;
        SetRendererMaterial(checkIcon.GetComponent<Renderer>(), CreateRuntimeMaterial(null, Color.green));
        checkIcon.SetActive(false);

        // Create star icons
        for (int s = 0; s < 3; s++)
        {
            GameObject starIcon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            starIcon.name = $"StarIcon_{s}";
            starIcon.transform.SetParent(doorObj.transform);
            starIcon.transform.localPosition = new Vector3(-0.3f + (s * 0.3f), -0.3f, 0.1f);
            starIcon.transform.localScale = Vector3.one * 0.08f;
            SetRendererMaterial(starIcon.GetComponent<Renderer>(), CreateRuntimeMaterial(null, Color.yellow));
            starIcon.SetActive(false);
        }

        // Add collider for interaction - NOT a trigger so Physics.Raycast can hit it
        BoxCollider collider = doorObj.AddComponent<BoxCollider>();
        collider.size = new Vector3(1.2f, 2.2f, 0.3f);
        collider.isTrigger = false; // Must be non-trigger for Physics.Raycast to reliably hit

        return doorObj;
    }

    /// <summary>
    /// Gets all created doors.
    /// If doors haven't been created, this will set them up first.
    /// </summary>
    public TutorialDoor[] GetDoors()
    {
        if (createdDoors == null || createdDoors.Length == 0)
        {
            SetupDoors();
        }
        return createdDoors;
    }

    /// <summary>
    /// Gets a specific door by module index.
    /// </summary>
    public TutorialDoor GetDoor(int moduleIndex)
    {
        if (createdDoors == null || moduleIndex < 0 || moduleIndex >= createdDoors.Length)
            return null;

        return createdDoors[moduleIndex];
    }

    private void OnDrawGizmosSelected()
    {
        // Draw door positions
        for (int i = 0; i < 5; i++)
        {
            Vector3 pos = CalculateDoorPosition(i);
            Gizmos.color = moduleData[i].Color;
            Gizmos.DrawWireCube(pos, new Vector3(1f, 2f, 0.2f));
            Gizmos.DrawLine(pos, pos + (CalculateDoorRotation(i, pos) * Vector3.forward) * 0.5f);
        }

        // Draw arc
        Gizmos.color = Color.gray;
        Gizmos.DrawWireSphere(Vector3.zero, doorArcRadius);
    }

    #region Material Helpers

    /// <summary>
    /// Creates a runtime material with the specified color.
    /// Works in both edit mode and play mode.
    /// </summary>
    private Material CreateRuntimeMaterial(Material baseMaterial, Color color, bool enableEmission = false, Color? emissionColor = null)
    {
        Material mat;
        if (baseMaterial != null)
        {
            mat = new Material(baseMaterial);
        }
        else
        {
            mat = new Material(Shader.Find("Standard"));
        }

        mat.color = color;

        if (enableEmission)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emissionColor ?? color * 0.3f);
        }

        return mat;
    }

    /// <summary>
    /// Sets the renderer material in a way that works in edit mode without leaking.
    /// </summary>
    private void SetRendererMaterial(Renderer renderer, Material material)
    {
        if (renderer == null || material == null) return;

        // Use sharedMaterial to avoid edit mode leak warnings
        renderer.sharedMaterial = material;
    }

    #endregion
}
