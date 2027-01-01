using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class MaakInventorySlot
{
    [MenuItem("Tools/Maak Inventory Slot")]
    static void Maak()
    {
        // Onder het geselecteerde UI-object, anders onder de Canvas
        GameObject parent = Selection.activeGameObject;
        if (parent == null || parent.GetComponentInParent<Canvas>() == null)
        {
            var canvas = Object.FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                Debug.LogError("Maak eerst een Canvas: GameObject > UI > Canvas");
                return;
            }
            parent = canvas.gameObject;
        }

        var slot = new GameObject("Slot", typeof(RectTransform), typeof(Image));
        GameObjectUtility.SetParentAndAlign(slot, parent);
        ((RectTransform)slot.transform).sizeDelta = new Vector2(72, 72);
        slot.GetComponent<Image>().color = new Color(0.13f, 0.14f, 0.18f, 0.92f);
        var layout = slot.AddComponent<LayoutElement>();
        layout.preferredWidth = 72;
        layout.preferredHeight = 72;

        var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        GameObjectUtility.SetParentAndAlign(icon, slot);
        var rt = (RectTransform)icon.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(8, 8);
        rt.offsetMax = new Vector2(-8, -8);

        var image = icon.GetComponent<Image>();
        image.raycastTarget = false;
        image.preserveAspect = true;

        var naam = new GameObject("Naam", typeof(RectTransform), typeof(Text));
        GameObjectUtility.SetParentAndAlign(naam, slot);
        var nrt = (RectTransform)naam.transform;
        nrt.anchorMin = Vector2.zero;
        nrt.anchorMax = new Vector2(1, 0);
        nrt.offsetMin = new Vector2(2, 2);
        nrt.offsetMax = new Vector2(-2, 16);

        var text = naam.GetComponent<Text>();
        text.font = InventoryUI.DefaultFont;
        text.fontSize = 10;
        text.alignment = TextAnchor.LowerCenter;
        text.raycastTarget = false;

        var ui = slot.AddComponent<InventorySlotUI>();
        ui.icon = image;
        ui.label = text;

        var aantal = Object.Instantiate(naam, slot.transform);
        aantal.name = "Aantal";
        var art = (RectTransform)aantal.transform;
        art.anchorMin = Vector2.zero;
        art.anchorMax = Vector2.one;
        art.offsetMin = new Vector2(4, 4);
        art.offsetMax = new Vector2(-4, -4);
        var aantalText = aantal.GetComponent<Text>();
        aantalText.alignment = TextAnchor.UpperRight;
        aantalText.fontSize = 14;
        ui.amountText = aantalText;

        var balk = new GameObject("Durability", typeof(RectTransform), typeof(Image));
        GameObjectUtility.SetParentAndAlign(balk, slot);
        var brt = (RectTransform)balk.transform;
        brt.anchorMin = Vector2.zero;
        brt.anchorMax = new Vector2(1, 0);
        brt.offsetMin = new Vector2(6, 17);
        brt.offsetMax = new Vector2(-6, 21);
        balk.GetComponent<Image>().color = Color.black;
        balk.GetComponent<Image>().raycastTarget = false;

        var vul = new GameObject("Vulling", typeof(RectTransform), typeof(Image));
        GameObjectUtility.SetParentAndAlign(vul, balk);
        var vrt = (RectTransform)vul.transform;
        vrt.anchorMin = Vector2.zero;
        vrt.anchorMax = Vector2.one;
        vrt.offsetMin = vrt.offsetMax = Vector2.zero;
        vul.GetComponent<Image>().color = Color.green;
        vul.GetComponent<Image>().raycastTarget = false;
        ui.durabilityBar = vrt;

        Undo.RegisterCreatedObjectUndo(slot, "Maak Inventory Slot");
        Selection.activeGameObject = slot;
    }
}