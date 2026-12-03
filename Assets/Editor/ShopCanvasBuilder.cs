using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Zet dit bestand in Assets/Editor/ShopCanvasBuilder.cs
// Uitvoeren via menu: Tools > Shop > Build Shop Canvas
public static class ShopCanvasBuilder
{
    const string PrefabFolder = "Assets/Prefabs";
    const string PrefabPath = "Assets/Prefabs/ShopItem.prefab";

    [MenuItem("Tools/Shop/Build Shop Canvas")]
    public static void Build()
    {
        // Voorkom dubbele canvas
        bool bestaatAl = Resources.FindObjectsOfTypeAll<Canvas>()
            .Any(c => c.name == "ShopCanvas" && c.gameObject.scene.IsValid());
        if (bestaatAl)
        {
            Debug.LogWarning("[ShopCanvasBuilder] Er is al een ShopCanvas in de scene. Verwijder die eerst als je opnieuw wilt bouwen.");
            return;
        }

        GameObject prefab = BuildShopItemPrefab();

        // ---------- Canvas ----------
        var canvasGO = new GameObject("ShopCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasGO, "Build Shop Canvas");

        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        // ---------- Background ----------
        var bg = NewUI("Background", canvasGO.transform, typeof(Image));
        Stretch(bg.GetComponent<RectTransform>());
        var bgImg = bg.GetComponent<Image>();
        bgImg.color = new Color(0f, 0f, 0f, 0.6f);

        // ---------- Panel ----------
        var panel = NewUI("ShopPanel", canvasGO.transform, typeof(Image));
        var panelRT = panel.GetComponent<RectTransform>();
        panelRT.anchorMin = panelRT.anchorMax = new Vector2(0.5f, 0.5f);
        panelRT.pivot = new Vector2(0.5f, 0.5f);
        panelRT.sizeDelta = new Vector2(1000, 650);
        panelRT.anchoredPosition = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0.12f, 0.12f, 0.15f, 0.97f);

        // ---------- Titel ----------
        var titel = NewText("Titel", panel.transform, "Shop", 42, TextAlignmentOptions.Center, Color.white);
        var titelRT = titel.rectTransform;
        titelRT.anchorMin = new Vector2(0, 1);
        titelRT.anchorMax = new Vector2(1, 1);
        titelRT.pivot = new Vector2(0.5f, 1);
        titelRT.sizeDelta = new Vector2(0, 80);
        titelRT.anchoredPosition = Vector2.zero;

        // ---------- Scroll View ----------
        var scrollGO = NewUI("Scroll View", panel.transform, typeof(Image), typeof(ScrollRect));
        var scrollRT = scrollGO.GetComponent<RectTransform>();
        scrollRT.anchorMin = Vector2.zero;
        scrollRT.anchorMax = Vector2.one;
        scrollRT.offsetMin = new Vector2(20, 20);
        scrollRT.offsetMax = new Vector2(-20, -90);
        scrollGO.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.05f);

        var viewport = NewUI("Viewport", scrollGO.transform, typeof(RectMask2D));
        Stretch(viewport.GetComponent<RectTransform>());

        var content = NewUI("Content", viewport.transform, typeof(GridLayoutGroup), typeof(ContentSizeFitter));
        var contentRT = content.GetComponent<RectTransform>();
        contentRT.anchorMin = new Vector2(0, 1);
        contentRT.anchorMax = new Vector2(1, 1);
        contentRT.pivot = new Vector2(0.5f, 1);
        contentRT.sizeDelta = Vector2.zero;
        contentRT.anchoredPosition = Vector2.zero;

        var grid = content.GetComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(200, 250);
        grid.spacing = new Vector2(15, 15);
        grid.padding = new RectOffset(20, 20, 20, 20);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 4;
        grid.childAlignment = TextAnchor.UpperCenter;

        var fitter = content.GetComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

        var scroll = scrollGO.GetComponent<ScrollRect>();
        scroll.viewport = viewport.GetComponent<RectTransform>();
        scroll.content = contentRT;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 25f;

        // ---------- Sluitknop ----------
        var closeGO = NewUI("SluitKnop", panel.transform, typeof(Image), typeof(Button));
        var closeRT = closeGO.GetComponent<RectTransform>();
        closeRT.anchorMin = closeRT.anchorMax = new Vector2(1, 1);
        closeRT.pivot = new Vector2(1, 1);
        closeRT.sizeDelta = new Vector2(50, 50);
        closeRT.anchoredPosition = new Vector2(-15, -15);
        var closeImg = closeGO.GetComponent<Image>();
        closeImg.color = new Color(0.75f, 0.2f, 0.2f, 1f);
        var closeBtn = closeGO.GetComponent<Button>();
        closeBtn.targetGraphic = closeImg;

        var closeText = NewText("X", closeGO.transform, "X", 28, TextAlignmentOptions.Center, Color.white);
        Stretch(closeText.rectTransform);

        UnityEventTools.AddBoolPersistentListener(closeBtn.onClick, canvasGO.SetActive, false);

        // ---------- EventSystem ----------
        if (Object.FindObjectOfType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
            Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
        }

        // ---------- Koppelen aan ShopLogica ----------
        var logicas = Resources.FindObjectsOfTypeAll<ShopLogica>()
            .Where(s => s.gameObject.scene.IsValid())
            .ToArray();

        if (logicas.Length == 0)
        {
            Debug.LogWarning("[ShopCanvasBuilder] Geen ShopLogica in de scene gevonden. Koppel shopCanvas, shopContent en shopItemPrefab handmatig.");
        }
        foreach (var logica in logicas)
        {
            var so = new SerializedObject(logica);
            so.FindProperty("shopCanvas").objectReferenceValue = canvasGO;
            so.FindProperty("shopContent").objectReferenceValue = contentRT;
            so.FindProperty("shopItemPrefab").objectReferenceValue = prefab;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(logica);
        }

        // Canvas standaard uit, want ShopLogica toggelt met activeSelf
        canvasGO.SetActive(false);

        EditorSceneManager.MarkSceneDirty(canvasGO.scene);
        Selection.activeGameObject = canvasGO;
        Debug.Log($"[ShopCanvasBuilder] Klaar. Canvas gebouwd, prefab op {PrefabPath}, {logicas.Length} ShopLogica gekoppeld. Vergeet shopDataBase niet te koppelen.");
    }

    // ------------------------------------------------------------------
    static GameObject BuildShopItemPrefab()
    {
        // Bestaat de prefab al, dan niet overschrijven (zodat jouw aanpassingen blijven)
        var bestaand = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (bestaand != null)
        {
            Debug.Log("[ShopCanvasBuilder] ShopItem prefab bestond al, die is hergebruikt.");
            return bestaand;
        }

        if (!AssetDatabase.IsValidFolder(PrefabFolder))
            AssetDatabase.CreateFolder("Assets", "Prefabs");

        var root = new GameObject("ShopItem", typeof(RectTransform), typeof(Image), typeof(Button));
        root.GetComponent<RectTransform>().sizeDelta = new Vector2(200, 250);

        var rootImg = root.GetComponent<Image>();
        rootImg.color = new Color(0.2f, 0.2f, 0.26f, 1f);
        root.GetComponent<Button>().targetGraphic = rootImg;

        // Icon (bovenste ~70%)
        var icon = NewUI("Icon", root.transform, typeof(Image));
        var iconRT = icon.GetComponent<RectTransform>();
        iconRT.anchorMin = new Vector2(0, 0.3f);
        iconRT.anchorMax = new Vector2(1, 1);
        iconRT.offsetMin = new Vector2(10, 0);
        iconRT.offsetMax = new Vector2(-10, -10);
        var iconImg = icon.GetComponent<Image>();
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;
        iconImg.color = new Color(1f, 1f, 1f, 0.15f); // zichtbaar als placeholder

        // Naam
        var naam = NewText("NaamTekst", root.transform, "Naam", 22, TextAlignmentOptions.Center, Color.white);
        var naamRT = naam.rectTransform;
        naamRT.anchorMin = new Vector2(0, 0.15f);
        naamRT.anchorMax = new Vector2(1, 0.3f);
        naamRT.offsetMin = new Vector2(5, 0);
        naamRT.offsetMax = new Vector2(-5, 0);

        // Prijs
        var prijs = NewText("PrijsTekst", root.transform, "0", 20, TextAlignmentOptions.Center, new Color(1f, 0.85f, 0.3f));
        var prijsRT = prijs.rectTransform;
        prijsRT.anchorMin = new Vector2(0, 0);
        prijsRT.anchorMax = new Vector2(1, 0.15f);
        prijsRT.offsetMin = new Vector2(5, 0);
        prijsRT.offsetMax = new Vector2(-5, 0);

        // Je eigen script op de root
        root.AddComponent<ShopItemSlot>();

        var asset = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        return asset;
    }

    // ------------------------------------------------------------------
    static GameObject NewUI(string name, Transform parent, params System.Type[] components)
    {
        var types = new System.Type[components.Length + 1];
        types[0] = typeof(RectTransform);
        for (int i = 0; i < components.Length; i++) types[i + 1] = components[i];
        var go = new GameObject(name, types);
        go.transform.SetParent(parent, false);
        return go;
    }

    static TextMeshProUGUI NewText(string name, Transform parent, string text, float size, TextAlignmentOptions align, Color color)
    {
        var go = NewUI(name, parent, typeof(TextMeshProUGUI));
        var t = go.GetComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.color = color;
        t.raycastTarget = false;
        return t;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
