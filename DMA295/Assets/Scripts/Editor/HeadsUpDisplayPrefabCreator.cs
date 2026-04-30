using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEditor;

/// <summary>
/// Editor utility to create a HeadsUpDisplay prefab with all UI elements pre-configured.
/// </summary>
public class HeadsUpDisplayPrefabCreator : EditorWindow
{
    [MenuItem("StandGuard/Create HeadsUpDisplay Prefab")]
    public static void CreateHeadsUpDisplayPrefab()
    {
        // Create root object
        GameObject root = new GameObject("HeadsUpDisplay");

        // Add Canvas
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 1000;

        var scaler = root.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 10f;

        root.AddComponent<GraphicRaycaster>();

        // Set canvas size
        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.sizeDelta = new Vector2(800f, 200f);
        rootRect.localScale = new Vector3(0.001f, 0.001f, 1f); // Scale down for VR

        root.layer = LayerMask.NameToLayer("UI");

        // Create Background
        GameObject bgObj = CreateChild(root, "Background");
        var bgImage = bgObj.AddComponent<RawImage>();
        bgImage.color = new Color(0.08f, 0.08f, 0.12f, 0.92f);
        bgImage.raycastTarget = false;

        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = new Vector2(5f, 5f);
        bgRect.offsetMax = new Vector2(-5f, -5f);

        // Create Top Border
        GameObject borderObj = CreateChild(root, "TopBorder");
        var borderImage = borderObj.AddComponent<Image>();
        borderImage.color = new Color(0.3f, 0.4f, 0.5f, 0.3f);
        borderImage.raycastTarget = false;

        RectTransform borderRect = borderObj.GetComponent<RectTransform>();
        borderRect.anchorMin = new Vector2(0f, 1f);
        borderRect.anchorMax = new Vector2(1f, 1f);
        borderRect.pivot = new Vector2(0.5f, 1f);
        borderRect.sizeDelta = new Vector2(-20f, 2f);
        borderRect.anchoredPosition = new Vector2(0f, -8f);

        // Create Cooper Glow
        float circleSize = 120f;
        float glowSize = 160f;
        float leftMargin = 25f;

        GameObject glowObj = CreateChild(root, "CooperGlow");
        var cooperGlow = glowObj.AddComponent<RawImage>();
        cooperGlow.color = new Color(1f, 1f, 1f, 0.4f);
        cooperGlow.raycastTarget = false;

        RectTransform glowRect = glowObj.GetComponent<RectTransform>();
        glowRect.anchorMin = new Vector2(0f, 0.5f);
        glowRect.anchorMax = new Vector2(0f, 0.5f);
        glowRect.pivot = new Vector2(0f, 0.5f);
        glowRect.sizeDelta = new Vector2(glowSize, glowSize);
        glowRect.anchoredPosition = new Vector2(leftMargin - (glowSize - circleSize) / 2f, 0f);

        // Create Cooper Circle
        GameObject circleObj = CreateChild(root, "CooperCircle");
        var cooperCircle = circleObj.AddComponent<RawImage>();
        cooperCircle.color = Color.white;
        cooperCircle.raycastTarget = false;

        RectTransform circleRect = circleObj.GetComponent<RectTransform>();
        circleRect.anchorMin = new Vector2(0f, 0.5f);
        circleRect.anchorMax = new Vector2(0f, 0.5f);
        circleRect.pivot = new Vector2(0f, 0.5f);
        circleRect.sizeDelta = new Vector2(circleSize, circleSize);
        circleRect.anchoredPosition = new Vector2(leftMargin, 0f);

        // Create Mic Status
        float micStatusX = leftMargin + circleSize + 15f;

        GameObject micObj = CreateChild(root, "MicStatus");
        var micStatusText = micObj.AddComponent<TextMeshProUGUI>();
        micStatusText.text = "MIC OFF";
        micStatusText.fontSize = 36;
        micStatusText.color = new Color(0.1f, 1f, 0.1f);
        micStatusText.alignment = TextAlignmentOptions.Left;
        micStatusText.verticalAlignment = VerticalAlignmentOptions.Middle;
        micStatusText.raycastTarget = false;
        micStatusText.fontStyle = FontStyles.Bold;

        RectTransform micRect = micObj.GetComponent<RectTransform>();
        micRect.anchorMin = new Vector2(0f, 0.5f);
        micRect.anchorMax = new Vector2(0f, 0.5f);
        micRect.pivot = new Vector2(0f, 0.5f);
        micRect.sizeDelta = new Vector2(150f, 60f);
        micRect.anchoredPosition = new Vector2(micStatusX, 0f);

        // Create Message Text
        float messageLeftEdge = micStatusX + 160f;

        GameObject messageObj = CreateChild(root, "MessageText");
        var messageText = messageObj.AddComponent<TextMeshProUGUI>();
        messageText.text = "";
        messageText.fontSize = 32;
        messageText.color = Color.white;
        messageText.alignment = TextAlignmentOptions.Left;
        messageText.verticalAlignment = VerticalAlignmentOptions.Middle;
        messageText.raycastTarget = false;
        messageText.textWrappingMode = TextWrappingModes.Normal;
        messageText.overflowMode = TextOverflowModes.Ellipsis;

        RectTransform messageRect = messageObj.GetComponent<RectTransform>();
        messageRect.anchorMin = new Vector2(0f, 0f);
        messageRect.anchorMax = new Vector2(1f, 1f);
        messageRect.pivot = new Vector2(0f, 0.5f);
        messageRect.offsetMin = new Vector2(messageLeftEdge, 20f);
        messageRect.offsetMax = new Vector2(-20f, -20f);

        // Create Info Panel
        GameObject infoPanelObj = CreateChild(root, "InfoPanel");
        var infoPanelBg = infoPanelObj.AddComponent<Image>();
        infoPanelBg.color = new Color(0.1f, 0.1f, 0.1f, 0.9f);
        infoPanelBg.raycastTarget = false;

        RectTransform panelRect = infoPanelObj.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0f, 0f);
        panelRect.anchorMax = new Vector2(1f, 1f);
        panelRect.pivot = new Vector2(0f, 0.5f);
        panelRect.offsetMin = new Vector2(messageLeftEdge, 5f);
        panelRect.offsetMax = new Vector2(-20f, -5f);

        // Create Info Lines (5 lines)
        TextMeshProUGUI[] infoLineTexts = new TextMeshProUGUI[5];
        float lineHeight = 1f / 5f;

        for (int i = 0; i < 5; i++)
        {
            GameObject lineObj = CreateChild(infoPanelObj, $"Line{i}");
            var lineText = lineObj.AddComponent<TextMeshProUGUI>();
            lineText.text = i == 0 ? "[Sample message line]" : "";
            lineText.fontSize = 13;
            lineText.color = new Color(0.9f, 0.9f, 0.9f);
            lineText.alignment = TextAlignmentOptions.Left;
            lineText.verticalAlignment = VerticalAlignmentOptions.Middle;
            lineText.raycastTarget = false;
            lineText.textWrappingMode = TextWrappingModes.Normal;
            lineText.overflowMode = TextOverflowModes.Overflow;

            RectTransform lineRect = lineObj.GetComponent<RectTransform>();
            float topAnchor = 1f - (i * lineHeight);
            float bottomAnchor = 1f - ((i + 1) * lineHeight);
            lineRect.anchorMin = new Vector2(0f, bottomAnchor);
            lineRect.anchorMax = new Vector2(1f, topAnchor);
            lineRect.offsetMin = new Vector2(10f, 2f);
            lineRect.offsetMax = new Vector2(-10f, -2f);

            infoLineTexts[i] = lineText;
        }

        // Hide info panel by default
        infoPanelObj.SetActive(false);

        // Add HeadsUpDisplay component and wire up references
        var hud = root.AddComponent<HeadsUpDisplay>();

        // Use SerializedObject to set private serialized fields
        SerializedObject serializedHud = new SerializedObject(hud);
        serializedHud.FindProperty("canvas").objectReferenceValue = canvas;
        serializedHud.FindProperty("cooperCircle").objectReferenceValue = cooperCircle;
        serializedHud.FindProperty("cooperGlow").objectReferenceValue = cooperGlow;
        serializedHud.FindProperty("micStatusText").objectReferenceValue = micStatusText;
        serializedHud.FindProperty("messageText").objectReferenceValue = messageText;
        serializedHud.FindProperty("infoPanel").objectReferenceValue = infoPanelObj;
        serializedHud.FindProperty("infoPanelBackground").objectReferenceValue = infoPanelBg;

        // Set info line array
        SerializedProperty infoLinesProperty = serializedHud.FindProperty("infoLineTexts");
        infoLinesProperty.arraySize = 5;
        for (int i = 0; i < 5; i++)
        {
            infoLinesProperty.GetArrayElementAtIndex(i).objectReferenceValue = infoLineTexts[i];
        }

        serializedHud.ApplyModifiedProperties();

        // Create prefab
        string prefabPath = "Assets/Prefabs/UI/HeadsUpDisplay.prefab";

        // Ensure directory exists
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
        {
            AssetDatabase.CreateFolder("Assets", "Prefabs");
        }
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs/UI"))
        {
            AssetDatabase.CreateFolder("Assets/Prefabs", "UI");
        }

        // Save as prefab
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);

        // Clean up scene object
        DestroyImmediate(root);

        // Select the new prefab
        Selection.activeObject = prefab;
        EditorGUIUtility.PingObject(prefab);

        Debug.Log($"HeadsUpDisplay prefab created at: {prefabPath}");
        EditorUtility.DisplayDialog("Prefab Created",
            $"HeadsUpDisplay prefab created at:\n{prefabPath}\n\n" +
            "You still need to:\n" +
            "1. Assign circle/glow textures to CooperCircle and CooperGlow RawImages\n" +
            "2. Optionally assign a notification AudioClip",
            "OK");
    }

    private static GameObject CreateChild(GameObject parent, string name)
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(parent.transform, false);
        child.layer = parent.layer;
        return child;
    }
}
