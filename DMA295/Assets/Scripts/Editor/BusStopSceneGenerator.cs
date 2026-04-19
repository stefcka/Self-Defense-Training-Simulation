using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Editor tool to generate a low-resolution graybox bus stop scene.
/// Run from menu: StandGuard/Generate Bus Stop Scene
/// </summary>
public class BusStopSceneGenerator : EditorWindow
{
    [MenuItem("StandGuard/Generate Bus Stop Scene")]
    public static void GenerateBusStopScene()
    {
        // Create new scene
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // Remove default directional light - we'll add our own
        var defaultLight = GameObject.Find("Directional Light");
        if (defaultLight != null)
            DestroyImmediate(defaultLight);

        // Create parent containers
        GameObject environment = new GameObject("Environment");
        GameObject lighting = new GameObject("Lighting");
        GameObject spawnPoints = new GameObject("SpawnPoints");
        GameObject playArea = new GameObject("PlayArea");

        // Create materials
        Material groundMat = CreateMaterial("Ground", new Color(0.2f, 0.2f, 0.2f));
        Material sidewalkMat = CreateMaterial("Sidewalk", new Color(0.5f, 0.5f, 0.5f));
        Material benchMat = CreateMaterial("Bench", new Color(0.4f, 0.25f, 0.1f));
        Material signMat = CreateMaterial("Sign", new Color(0.1f, 0.3f, 0.6f));
        Material poleMat = CreateMaterial("Pole", new Color(0.3f, 0.3f, 0.3f));
        Material carMat = CreateMaterial("Car", new Color(0.15f, 0.15f, 0.2f));
        Material hedgeMat = CreateMaterial("Hedge", new Color(0.1f, 0.3f, 0.1f));
        Material streetlightMat = CreateMaterial("Streetlight", new Color(0.25f, 0.25f, 0.25f));
        Material houseMat = CreateMaterial("House", new Color(0.35f, 0.3f, 0.25f));

        // === GROUND AND ROAD ===
        // Main ground plane (dark, represents night environment)
        GameObject ground = CreatePrimitive("Ground", PrimitiveType.Plane, environment.transform);
        ground.transform.localScale = new Vector3(5f, 1f, 5f);
        ground.transform.position = new Vector3(0f, 0f, 0f);
        ground.GetComponent<Renderer>().material = groundMat;

        // Sidewalk (lighter gray, 3m wide strip)
        GameObject sidewalk = CreatePrimitive("Sidewalk", PrimitiveType.Cube, environment.transform);
        sidewalk.transform.localScale = new Vector3(3f, 0.05f, 20f);
        sidewalk.transform.position = new Vector3(0f, 0.025f, 0f);
        sidewalk.GetComponent<Renderer>().material = sidewalkMat;

        // Road (darker, next to sidewalk)
        GameObject road = CreatePrimitive("Road", PrimitiveType.Cube, environment.transform);
        road.transform.localScale = new Vector3(6f, 0.02f, 20f);
        road.transform.position = new Vector3(-4.5f, 0.01f, 0f);
        road.GetComponent<Renderer>().material = groundMat;

        // === BUS STOP SIGN ===
        GameObject busStopSign = new GameObject("BusStopSign");
        busStopSign.transform.parent = environment.transform;
        busStopSign.transform.position = new Vector3(1.2f, 0f, 2f);

        // Sign pole
        GameObject signPole = CreatePrimitive("SignPole", PrimitiveType.Cylinder, busStopSign.transform);
        signPole.transform.localScale = new Vector3(0.08f, 1.5f, 0.08f);
        signPole.transform.localPosition = new Vector3(0f, 1.5f, 0f);
        signPole.GetComponent<Renderer>().material = poleMat;

        // Sign board
        GameObject signBoard = CreatePrimitive("SignBoard", PrimitiveType.Cube, busStopSign.transform);
        signBoard.transform.localScale = new Vector3(0.6f, 0.4f, 0.05f);
        signBoard.transform.localPosition = new Vector3(0f, 2.8f, 0f);
        signBoard.GetComponent<Renderer>().material = signMat;

        // Countdown display (placeholder)
        GameObject countdown = CreatePrimitive("CountdownDisplay", PrimitiveType.Cube, busStopSign.transform);
        countdown.transform.localScale = new Vector3(0.3f, 0.15f, 0.03f);
        countdown.transform.localPosition = new Vector3(0f, 2.3f, 0.03f);
        Material countdownMat = CreateMaterial("Countdown", Color.black);
        countdownMat.EnableKeyword("_EMISSION");
        countdownMat.SetColor("_EmissionColor", new Color(1f, 0.5f, 0f) * 0.5f);
        countdown.GetComponent<Renderer>().material = countdownMat;

        // === BENCH ===
        GameObject bench = new GameObject("Bench");
        bench.transform.parent = environment.transform;
        bench.transform.position = new Vector3(0f, 0f, 0f);

        // Bench seat
        GameObject benchSeat = CreatePrimitive("BenchSeat", PrimitiveType.Cube, bench.transform);
        benchSeat.transform.localScale = new Vector3(1.8f, 0.08f, 0.45f);
        benchSeat.transform.localPosition = new Vector3(0f, 0.45f, 0f);
        benchSeat.GetComponent<Renderer>().material = benchMat;

        // Bench back
        GameObject benchBack = CreatePrimitive("BenchBack", PrimitiveType.Cube, bench.transform);
        benchBack.transform.localScale = new Vector3(1.8f, 0.5f, 0.05f);
        benchBack.transform.localPosition = new Vector3(0f, 0.75f, -0.2f);
        benchBack.GetComponent<Renderer>().material = benchMat;

        // Bench legs
        for (int i = 0; i < 2; i++)
        {
            float xPos = (i == 0) ? -0.7f : 0.7f;
            GameObject leg = CreatePrimitive($"BenchLeg{i}", PrimitiveType.Cube, bench.transform);
            leg.transform.localScale = new Vector3(0.08f, 0.45f, 0.4f);
            leg.transform.localPosition = new Vector3(xPos, 0.225f, 0f);
            leg.GetComponent<Renderer>().material = poleMat;
        }

        // Sitting position marker (invisible, used by OldLadyNPC)
        GameObject sittingPosition = new GameObject("SittingPosition");
        sittingPosition.transform.parent = bench.transform;
        sittingPosition.transform.localPosition = new Vector3(0.4f, 0.45f, 0.1f); // Offset to right side of bench, at seat height
        sittingPosition.transform.localRotation = Quaternion.identity; // Facing +Z (forward from bench)

        // === STREETLIGHT ===
        GameObject streetlight = new GameObject("Streetlight");
        streetlight.transform.parent = environment.transform;
        streetlight.transform.position = new Vector3(-1.5f, 0f, -1f);

        // Streetlight pole
        GameObject lightPole = CreatePrimitive("LightPole", PrimitiveType.Cylinder, streetlight.transform);
        lightPole.transform.localScale = new Vector3(0.12f, 2.5f, 0.12f);
        lightPole.transform.localPosition = new Vector3(0f, 2.5f, 0f);
        lightPole.GetComponent<Renderer>().material = streetlightMat;

        // Streetlight arm
        GameObject lightArm = CreatePrimitive("LightArm", PrimitiveType.Cube, streetlight.transform);
        lightArm.transform.localScale = new Vector3(0.8f, 0.08f, 0.08f);
        lightArm.transform.localPosition = new Vector3(0.4f, 4.8f, 0f);
        lightArm.GetComponent<Renderer>().material = streetlightMat;

        // Streetlight fixture
        GameObject lightFixture = CreatePrimitive("LightFixture", PrimitiveType.Cube, streetlight.transform);
        lightFixture.transform.localScale = new Vector3(0.3f, 0.15f, 0.2f);
        lightFixture.transform.localPosition = new Vector3(0.8f, 4.7f, 0f);
        Material fixtureMat = CreateMaterial("LightFixture", Color.white);
        fixtureMat.EnableKeyword("_EMISSION");
        fixtureMat.SetColor("_EmissionColor", new Color(1f, 0.9f, 0.7f) * 2f);
        lightFixture.GetComponent<Renderer>().material = fixtureMat;

        // === PARKED CARS (blocking one side) ===
        for (int i = 0; i < 2; i++)
        {
            float zPos = -4f + (i * 6f);
            GameObject car = new GameObject($"Car{i}");
            car.transform.parent = environment.transform;
            car.transform.position = new Vector3(-3f, 0f, zPos);

            // Car body
            GameObject carBody = CreatePrimitive("CarBody", PrimitiveType.Cube, car.transform);
            carBody.transform.localScale = new Vector3(1.8f, 1.2f, 4f);
            carBody.transform.localPosition = new Vector3(0f, 0.7f, 0f);
            carBody.GetComponent<Renderer>().material = carMat;

            // Car roof
            GameObject carRoof = CreatePrimitive("CarRoof", PrimitiveType.Cube, car.transform);
            carRoof.transform.localScale = new Vector3(1.6f, 0.6f, 2f);
            carRoof.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            carRoof.GetComponent<Renderer>().material = carMat;
        }

        // === HEDGE (opposite side boundary) ===
        GameObject hedge = CreatePrimitive("Hedge", PrimitiveType.Cube, environment.transform);
        hedge.transform.localScale = new Vector3(0.8f, 1.2f, 15f);
        hedge.transform.position = new Vector3(2.5f, 0.6f, 0f);
        hedge.GetComponent<Renderer>().material = hedgeMat;

        // === BACKGROUND HOUSES ===
        for (int i = 0; i < 3; i++)
        {
            float zPos = -8f + (i * 8f);
            GameObject house = new GameObject($"House{i}");
            house.transform.parent = environment.transform;
            house.transform.position = new Vector3(8f, 0f, zPos);

            // House body
            GameObject houseBody = CreatePrimitive("HouseBody", PrimitiveType.Cube, house.transform);
            houseBody.transform.localScale = new Vector3(6f, 4f, 5f);
            houseBody.transform.localPosition = new Vector3(0f, 2f, 0f);
            houseBody.GetComponent<Renderer>().material = houseMat;

            // House roof (simple triangular prism approximation with rotated cube)
            GameObject roof = CreatePrimitive("Roof", PrimitiveType.Cube, house.transform);
            roof.transform.localScale = new Vector3(7f, 2f, 5.5f);
            roof.transform.localPosition = new Vector3(0f, 5f, 0f);
            roof.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
            Material roofMat = CreateMaterial("Roof", new Color(0.25f, 0.15f, 0.1f));
            roof.GetComponent<Renderer>().material = roofMat;
        }

        // === TREES (simple cylinders with spheres) ===
        Vector3[] treePositions = new Vector3[]
        {
            new Vector3(5f, 0f, -6f),
            new Vector3(6f, 0f, 3f),
            new Vector3(4f, 0f, 8f),
            new Vector3(-8f, 0f, -5f),
            new Vector3(-9f, 0f, 6f)
        };

        Material trunkMat = CreateMaterial("Trunk", new Color(0.3f, 0.2f, 0.1f));
        Material foliageMat = CreateMaterial("Foliage", new Color(0.05f, 0.15f, 0.05f));

        for (int i = 0; i < treePositions.Length; i++)
        {
            GameObject tree = new GameObject($"Tree{i}");
            tree.transform.parent = environment.transform;
            tree.transform.position = treePositions[i];

            // Trunk
            GameObject trunk = CreatePrimitive("Trunk", PrimitiveType.Cylinder, tree.transform);
            trunk.transform.localScale = new Vector3(0.3f, 2f, 0.3f);
            trunk.transform.localPosition = new Vector3(0f, 2f, 0f);
            trunk.GetComponent<Renderer>().material = trunkMat;

            // Foliage (conifer shape - stack of spheres)
            for (int j = 0; j < 3; j++)
            {
                GameObject foliage = CreatePrimitive($"Foliage{j}", PrimitiveType.Sphere, tree.transform);
                float scale = 2f - (j * 0.5f);
                foliage.transform.localScale = new Vector3(scale, scale * 1.5f, scale);
                foliage.transform.localPosition = new Vector3(0f, 4f + (j * 1.5f), 0f);
                foliage.GetComponent<Renderer>().material = foliageMat;
            }
        }

        // === LIGHTING ===
        // Main spotlight from streetlight (warm, creates pool of light)
        GameObject mainLight = new GameObject("StreetlightSpot");
        mainLight.transform.parent = lighting.transform;
        mainLight.transform.position = new Vector3(-0.7f, 4.7f, -1f);
        mainLight.transform.rotation = Quaternion.Euler(70f, 0f, 0f);
        Light spotLight = mainLight.AddComponent<Light>();
        spotLight.type = LightType.Spot;
        spotLight.color = new Color(1f, 0.9f, 0.7f);
        spotLight.intensity = 3f;
        spotLight.range = 15f;
        spotLight.spotAngle = 80f;
        spotLight.shadows = LightShadows.Soft;

        // Ambient fill (very dim, blue-ish for night)
        GameObject ambientLight = new GameObject("AmbientFill");
        ambientLight.transform.parent = lighting.transform;
        ambientLight.transform.position = new Vector3(0f, 10f, 0f);
        ambientLight.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        Light dirLight = ambientLight.AddComponent<Light>();
        dirLight.type = LightType.Directional;
        dirLight.color = new Color(0.3f, 0.3f, 0.5f);
        dirLight.intensity = 0.15f;
        dirLight.shadows = LightShadows.None;

        // === SPAWN POINTS ===
        CreateSpawnPoint("PlayerSpawn", spawnPoints.transform, new Vector3(0f, 0f, -2f), Color.green);
        CreateSpawnPoint("PedestrianSpawn", spawnPoints.transform, new Vector3(0f, 0f, -10f), Color.blue);
        CreateSpawnPoint("PedestrianExit", spawnPoints.transform, new Vector3(0f, 0f, 10f), Color.blue);
        CreateSpawnPoint("OldLadySpawn", spawnPoints.transform, new Vector3(0f, 0f, 8f), Color.yellow);
        CreateSpawnPoint("HomelessSpawn", spawnPoints.transform, new Vector3(-5f, 0f, -8f), Color.magenta);
        CreateSpawnPoint("CriminalSpawn", spawnPoints.transform, new Vector3(0f, 0f, -10f), Color.red);
        CreateSpawnPoint("CriminalExit", spawnPoints.transform, new Vector3(-6f, 0f, 8f), Color.red);
        CreateSpawnPoint("BusStop", spawnPoints.transform, new Vector3(-4f, 0f, 5f), Color.cyan);

        // === PLAY AREA VISUALIZATION ===
        // 3m x 3m play area boundary (matches Guardian minimum)
        GameObject playAreaBounds = CreatePrimitive("PlayAreaBounds", PrimitiveType.Cube, playArea.transform);
        playAreaBounds.transform.localScale = new Vector3(3f, 0.02f, 3f);
        playAreaBounds.transform.position = new Vector3(0f, 0.01f, -1f);
        Material boundsMat = CreateMaterial("PlayAreaBounds", new Color(0f, 1f, 0f, 0.2f));
        boundsMat.SetFloat("_Mode", 3); // Transparent
        boundsMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        boundsMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        boundsMat.SetInt("_ZWrite", 0);
        boundsMat.DisableKeyword("_ALPHATEST_ON");
        boundsMat.EnableKeyword("_ALPHABLEND_ON");
        boundsMat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        boundsMat.renderQueue = 3000;
        playAreaBounds.GetComponent<Renderer>().material = boundsMat;

        // Set render queue for transparency
        DestroyImmediate(playAreaBounds.GetComponent<Collider>());

        // === NPCs (placeholder characters from CityPeople if available) ===
        GameObject npcs = new GameObject("NPCs");
        SpawnNPCFromPrefab("Assets/DenysAlmaral/CityPeople/Prefabs/downtown/casual_Male_K.prefab",
            "Criminal_Placeholder", npcs.transform, new Vector3(0f, 0f, 3f), 180f);
        SpawnNPCFromPrefab("Assets/DenysAlmaral/CityPeople/Prefabs/elder/elder_Female_A.prefab",
            "OldLady_Placeholder", npcs.transform, new Vector3(0.5f, 0f, 0f), 0f); // Seated at bench position
        SpawnNPCFromPrefab("Assets/DenysAlmaral/CityPeople/Prefabs/downtown/casual_Male_K.prefab",
            "Homeless_Placeholder", npcs.transform, new Vector3(-2f, 0f, -3f), 135f); // Approaching from side
        SpawnNPCFromPrefab("Assets/DenysAlmaral/CityPeople/Prefabs/downtown/casual_Male_K.prefab",
            "Pedestrian_Placeholder", npcs.transform, new Vector3(0f, 0f, -8f), 0f); // Walks toward player
        SpawnNPCFromPrefab("Assets/DenysAlmaral/CityPeople/Prefabs/downtown/casual_Male_K.prefab",
            "BusDriver_Placeholder", npcs.transform, new Vector3(-4f, 0f, 5f), 90f); // At bus stop position

        // === SKYBOX ===
        // Set a dark gradient skybox color (will be properly set in render settings)
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.05f, 0.05f, 0.1f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.02f, 0.02f, 0.05f);
        RenderSettings.fogStartDistance = 10f;
        RenderSettings.fogEndDistance = 30f;

        // Save the scene
        string scenePath = "Assets/Scenes/BusStopScenario.unity";
        EditorSceneManager.SaveScene(scene, scenePath);

        Debug.Log($"Bus Stop Scene generated and saved to {scenePath}");
        EditorUtility.DisplayDialog("Scene Generated",
            "Low-resolution bus stop scene created!\n\n" +
            "Elements included:\n" +
            "- Bus stop sign with countdown display\n" +
            "- Bench\n" +
            "- Streetlight with spot light\n" +
            "- 2 parked cars\n" +
            "- Hedge boundary\n" +
            "- Background houses\n" +
            "- Conifer trees\n" +
            "- NPC spawn points\n" +
            "- 3m x 3m play area visualization\n\n" +
            "Next: Add OVRCameraRig for VR support.",
            "OK");
    }

    private static GameObject CreatePrimitive(string name, PrimitiveType type, Transform parent)
    {
        GameObject obj = GameObject.CreatePrimitive(type);
        obj.name = name;
        obj.transform.parent = parent;
        return obj;
    }

    private static Material CreateMaterial(string name, Color color)
    {
        // Use URP Lit shader if available, otherwise Standard
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");

        Material mat = new Material(shader);
        mat.name = name;
        mat.color = color;

        // Save material to Assets
        string matPath = $"Assets/Art/Materials/{name}.mat";

        // Check if directory exists
        if (!System.IO.Directory.Exists("Assets/Art/Materials"))
            System.IO.Directory.CreateDirectory("Assets/Art/Materials");

        AssetDatabase.CreateAsset(mat, matPath);
        return mat;
    }

    private static void CreateSpawnPoint(string name, Transform parent, Vector3 position, Color gizmoColor)
    {
        GameObject spawn = new GameObject(name);
        spawn.transform.parent = parent;
        spawn.transform.position = position;

        // Add a small visual indicator (editor only, will be invisible in game)
        GameObject indicator = CreatePrimitive("Indicator", PrimitiveType.Sphere, spawn.transform);
        indicator.transform.localScale = new Vector3(0.3f, 0.3f, 0.3f);
        indicator.transform.localPosition = Vector3.zero;

        Material indicatorMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        indicatorMat.color = gizmoColor;
        indicatorMat.EnableKeyword("_EMISSION");
        indicatorMat.SetColor("_EmissionColor", gizmoColor * 0.5f);
        indicator.GetComponent<Renderer>().material = indicatorMat;

        // Remove collider from indicator
        DestroyImmediate(indicator.GetComponent<Collider>());

        // Tag for identification
        spawn.tag = "Respawn"; // Using existing Unity tag for spawn points
    }

    /// <summary>
    /// Spawns an NPC from a prefab if it exists.
    /// </summary>
    private static GameObject SpawnNPCFromPrefab(string prefabPath, string name, Transform parent, Vector3 position, float yRotation)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);

        if (prefab != null)
        {
            GameObject npc = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            npc.name = name;
            npc.transform.parent = parent;
            npc.transform.position = position;
            npc.transform.rotation = Quaternion.Euler(0f, yRotation, 0f);

            Debug.Log($"Spawned NPC from prefab: {prefabPath}");
            return npc;
        }
        else
        {
            Debug.LogWarning($"NPC prefab not found: {prefabPath}. Creating placeholder capsule.");

            // Create a placeholder capsule
            GameObject placeholder = CreatePrimitive(name, PrimitiveType.Capsule, parent);
            placeholder.transform.position = position + new Vector3(0f, 1f, 0f);
            placeholder.transform.rotation = Quaternion.Euler(0f, yRotation, 0f);
            placeholder.transform.localScale = new Vector3(0.5f, 1f, 0.5f);

            // Red material to indicate placeholder
            Material placeholderMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            placeholderMat.color = new Color(0.8f, 0.2f, 0.2f);
            placeholder.GetComponent<Renderer>().material = placeholderMat;

            return placeholder;
        }
    }

    [MenuItem("StandGuard/Add NPC/Criminal (casual_Male_K)")]
    public static void AddCriminalNPC()
    {
        AddNPCToScene("Assets/DenysAlmaral/CityPeople/Prefabs/downtown/casual_Male_K.prefab",
            "Criminal", new Vector3(0f, 0f, 3f), 180f);
    }

    [MenuItem("StandGuard/Add NPC/Old Lady (elder_Female_A)")]
    public static void AddOldLadyNPC()
    {
        AddNPCToScene("Assets/DenysAlmaral/CityPeople/Prefabs/elder/elder_Female_A.prefab",
            "OldLady", new Vector3(0.5f, 0f, 0f), 0f);
    }

    [MenuItem("StandGuard/Add NPC/Homeless (casual_Male_K)")]
    public static void AddHomelessNPC()
    {
        AddNPCToScene("Assets/DenysAlmaral/CityPeople/Prefabs/downtown/casual_Male_K.prefab",
            "Homeless", new Vector3(-2f, 0f, -3f), 135f);
    }

    [MenuItem("StandGuard/Add NPC/Pedestrian (casual_Male_K)")]
    public static void AddPedestrianNPC()
    {
        AddNPCToScene("Assets/DenysAlmaral/CityPeople/Prefabs/downtown/casual_Male_K.prefab",
            "Pedestrian", new Vector3(0f, 0f, -8f), 0f);
    }

    [MenuItem("StandGuard/Add NPC/Bus Driver (casual_Male_K)")]
    public static void AddBusDriverNPC()
    {
        AddNPCToScene("Assets/DenysAlmaral/CityPeople/Prefabs/downtown/casual_Male_K.prefab",
            "BusDriver", new Vector3(-4f, 0f, 5f), 90f);
    }

    private static void AddNPCToScene(string prefabPath, string npcName, Vector3 position, float yRotation)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);

        if (prefab == null)
        {
            EditorUtility.DisplayDialog("Prefab Not Found",
                $"Could not find prefab at:\n{prefabPath}\n\n" +
                "Make sure the CityPeople asset pack is imported.",
                "OK");
            return;
        }

        // Find or create NPCs container
        GameObject npcsContainer = GameObject.Find("NPCs");
        if (npcsContainer == null)
        {
            npcsContainer = new GameObject("NPCs");
        }

        // Spawn the NPC
        GameObject npc = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        npc.name = npcName;
        npc.transform.parent = npcsContainer.transform;
        npc.transform.position = position;
        npc.transform.rotation = Quaternion.Euler(0f, yRotation, 0f);

        Selection.activeGameObject = npc;
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

        Debug.Log($"Added {npcName} to scene at {position}");
    }
}
