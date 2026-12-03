// Zet dit bestand in Assets/Editor/
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class MakeInventoryUI
{
    const float Cell = InventorySlotUI.Size;
    const float Spacing = 6f;

    [MenuItem("Tools/Make Inventory UI")]
    public static void Build()
    {
        // Oude versie weghalen zodat je het script vaker kunt draaien
        var old = GameObject.Find("InventoryCanvas");
        if (old != null) Undo.DestroyObjectImmediate(old);

        // ---------- Canvas ----------
        var canvasGO = new GameObject("InventoryCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasGO, "Make Inventory UI");

        canvasGO.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        if (Object.FindFirstObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            Undo.RegisterCreatedObjectUndo(es, "Make Inventory UI");
        }

        // ---------- Hotbar (altijd zichtbaar, onderaan) ----------
        var hotbar = NewRect("Hotbar", canvasGO.transform);
        hotbar.anchorMin = hotbar.anchorMax = hotbar.pivot = new Vector2(0.5f, 0f);
        hotbar.anchoredPosition = new Vector2(0, 30);

        var hbBg = hotbar.gameObject.AddComponent<Image>();
        hbBg.color = new Color(0, 0, 0, 0.35f);
        hbBg.raycastTarget = false;

        var hbLayout = hotbar.gameObject.AddComponent<HorizontalLayoutGroup>();
        hbLayout.spacing = Spacing;
        hbLayout.padding = new RectOffset(8, 8, 8, 8);
        hbLayout.childControlWidth = hbLayout.childControlHeight = true;
        hbLayout.childForceExpandWidth = hbLayout.childForceExpandHeight = false;
        Fit(hotbar.gameObject);

        // ---------- Inventory-paneel (opent met Tab) ----------
        var panel = NewRect("InventoryPanel", canvasGO.transform);
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
        panel.anchoredPosition = new Vector2(0, 40);

        var panelBg = panel.gameObject.AddComponent<Image>();
        panelBg.color = new Color(0.07f, 0.08f, 0.11f, 0.96f);
        var panelOutline = panel.gameObject.AddComponent<Outline>();
        panelOutline.effectColor = new Color(1, 1, 1, 0.1f);
        panelOutline.effectDistance = new Vector2(2, -2);

        var pLayout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
        pLayout.padding = new RectOffset(20, 20, 18, 20);
        pLayout.spacing = 14;
        pLayout.childAlignment = TextAnchor.UpperCenter;
        pLayout.childControlWidth = pLayout.childControlHeight = true;
        pLayout.childForceExpandWidth = pLayout.childForceExpandHeight = false;
        Fit(panel.gameObject);

        // Titel
        var title = InventorySlotUI.MakeText(panel, "Title", "Inventory", 26, Color.white, TextAnchor.MiddleLeft);
        title.fontStyle = FontStyle.Bold;
        title.gameObject.AddComponent<LayoutElement>().preferredHeight = 36;

        // Grid voor slots 10+
        var grid = NewRect("Grid", panel);
        var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
        gl.cellSize = new Vector2(Cell, Cell);
        gl.spacing = new Vector2(Spacing, Spacing);
        gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        gl.constraintCount = inventorySlotsPerRow;
        gl.childAlignment = TextAnchor.UpperLeft;
        var gridLE = grid.gameObject.AddComponent<LayoutElement>();
        gridLE.minWidth = inventorySlotsPerRow * Cell + (inventorySlotsPerRow - 1) * Spacing;

        // Footer: uitleg links, prullenbak rechts
        var footer = NewRect("Footer", panel);
        var fl = footer.gameObject.AddComponent<HorizontalLayoutGroup>();
        fl.spacing = 10;
        fl.childAlignment = TextAnchor.MiddleLeft;
        fl.childControlWidth = fl.childControlHeight = true;
        fl.childForceExpandWidth = fl.childForceExpandHeight = false;
        footer.gameObject.AddComponent<LayoutElement>().preferredHeight = Cell;

        var hint = InventorySlotUI.MakeText(footer, "Hint",
            "Sleep items om te wisselen.\nSleep naar de prullenbak om weg te gooien.",
            15, new Color(1, 1, 1, 0.55f), TextAnchor.MiddleLeft);
        var hintLE = hint.gameObject.AddComponent<LayoutElement>();
        hintLE.flexibleWidth = 1;
        hintLE.preferredWidth = 400;

        // ---------- InventoryUI koppelen ----------
        var ui = canvasGO.AddComponent<InventoryUI>();
        ui.inv = Object.FindFirstObjectByType<inventory>();
        ui.panel = panel;
        ui.gridParent = grid;
        ui.hotbarParent = hotbar;
        ui.trashParent = footer;

        if (ui.inv == null)
            Debug.LogWarning("MakeInventoryUI: geen 'inventory' component in de scene gevonden. " +
                             "Geen probleem als de speler pas tijdens runtime spawnt: InventoryUI zoekt hem dan zelf.");

        Selection.activeGameObject = canvasGO;
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Inventory UI aangemaakt! Druk op Play en gebruik Tab om de inventory te openen.");
    }

    const int inventorySlotsPerRow = 9;

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void Fit(GameObject go)
    {
        var f = go.AddComponent<ContentSizeFitter>();
        f.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }
}