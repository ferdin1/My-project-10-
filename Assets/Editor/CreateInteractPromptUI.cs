#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

// Zet dit bestand in Assets/Editor/
// Menu: Tools > Interact > Create Prompt UI
public static class CreateInteractPromptUI
{
    [MenuItem("Tools/Interact/Create Prompt UI")]
    public static void Create()
    {
        // Bestaat er al een prompt? Dan niks dubbel maken.
        var existing = Object.FindFirstObjectByType<InteractPrompt>(FindObjectsInactive.Include);
        if (existing != null)
        {
            Selection.activeGameObject = existing.gameObject;
            Debug.LogWarning("Er staat al een InteractPrompt in de scene, die heb ik geselecteerd.");
            return;
        }

        Canvas canvas = FindOverlayCanvas();
        if (canvas == null) canvas = CreateCanvas();

        Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        // InteractPrompt (script komt hier op)
        var promptGO = NewUI("InteractPrompt", canvas.transform);
        var prompt = promptGO.AddComponent<InteractPrompt>();

        // Root (gaat aan/uit en volgt het object)
        var rootGO = NewUI("Root", promptGO.transform);
        SetRect(rootGO, new Vector2(220, 80), Vector2.zero);

        // KeyText
        var keyGO = NewUI("KeyText", rootGO.transform);
        SetRect(keyGO, new Vector2(50, 50), new Vector2(-80, 15));
        var keyText = keyGO.AddComponent<TextMeshProUGUI>();
        keyText.text = "E";
        keyText.fontSize = 36;
        keyText.fontStyle = FontStyles.Bold;
        keyText.alignment = TextAlignmentOptions.Center;

        // DescriptionText
        var descGO = NewUI("DescriptionText", rootGO.transform);
        SetRect(descGO, new Vector2(150, 50), new Vector2(25, 15));
        var descText = descGO.AddComponent<TextMeshProUGUI>();
        descText.text = "Interact";
        descText.fontSize = 24;
        descText.alignment = TextAlignmentOptions.Left;

        // Laadbalk achtergrond
        var barGO = NewUI("BarBackground", rootGO.transform);
        SetRect(barGO, new Vector2(200, 12), new Vector2(0, -25));
        var barImg = barGO.AddComponent<Image>();
        barImg.sprite = uiSprite;
        barImg.color = new Color(0.1f, 0.1f, 0.1f, 0.85f);

        // Laadbalk vulling
        var fillGO = NewUI("BarFill", barGO.transform);
        var fillRT = fillGO.GetComponent<RectTransform>();
        fillRT.anchorMin = Vector2.zero;
        fillRT.anchorMax = Vector2.one;
        fillRT.offsetMin = new Vector2(2, 2);
        fillRT.offsetMax = new Vector2(-2, -2);
        var fillImg = fillGO.AddComponent<Image>();
        fillImg.sprite = uiSprite;
        fillImg.color = new Color(0.3f, 0.85f, 0.4f, 1f);
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
        fillImg.fillAmount = 0f;

        // Velden van InteractPrompt invullen
        var so = new SerializedObject(prompt);
        so.FindProperty("root").objectReferenceValue = rootGO;
        so.FindProperty("keyText").objectReferenceValue = keyText;
        so.FindProperty("descriptionText").objectReferenceValue = descText;
        so.FindProperty("barRoot").objectReferenceValue = barGO;
        so.FindProperty("barFill").objectReferenceValue = fillImg;
        so.ApplyModifiedPropertiesWithoutUndo();

        Undo.RegisterCreatedObjectUndo(promptGO, "Create Interact Prompt UI");
        EditorSceneManager.MarkSceneDirty(promptGO.scene);
        Selection.activeGameObject = promptGO;

        Debug.Log("InteractPrompt UI gemaakt. Alles is al gekoppeld, je hoeft niks te slepen.");
    }

    static Canvas FindOverlayCanvas()
    {
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (c.renderMode == RenderMode.ScreenSpaceOverlay && c.isRootCanvas) return c;
        return null;
    }

    static Canvas CreateCanvas()
    {
        var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        Undo.RegisterCreatedObjectUndo(go, "Create Canvas");
        return canvas;
    }

    static GameObject NewUI(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    static void SetRect(GameObject go, Vector2 size, Vector2 pos)
    {
        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
    }
}
#endif