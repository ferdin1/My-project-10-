using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class InventorySlotUI : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler,
    IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    public const float Size = 72f;

    static readonly Color NormalColor = new Color(0.13f, 0.14f, 0.18f, 0.92f);
    static readonly Color HoverColor = new Color(0.24f, 0.27f, 0.34f, 0.95f);
    static readonly Color TrashNormal = new Color(0.38f, 0.13f, 0.13f, 0.92f);
    static readonly Color TrashHover = new Color(0.72f, 0.16f, 0.16f, 0.98f);
    static readonly Color BorderColor = new Color(1f, 1f, 1f, 0.12f);
    static readonly Color SelectedColor = new Color(1f, 0.78f, 0.2f, 1f);

    public int index;
    public bool isTrash;

    InventoryUI owner;
    CanvasGroup group;
    Image bg, icon;
    Text label, number;
    Outline outline;
    bool hover, selected;

    // ---------- opbouw ----------
    public static InventorySlotUI Create(Transform parent, InventoryUI owner, int index, bool isTrash)
    {
        var go = new GameObject(isTrash ? "TrashSlot" : "Slot_" + index,
            typeof(RectTransform), typeof(Image), typeof(LayoutElement), typeof(CanvasGroup));
        go.transform.SetParent(parent, false);
        ((RectTransform)go.transform).sizeDelta = new Vector2(Size, Size);

        var le = go.GetComponent<LayoutElement>();
        le.preferredWidth = Size;
        le.preferredHeight = Size;

        var slot = go.AddComponent<InventorySlotUI>();
        slot.owner = owner;
        slot.index = index;
        slot.isTrash = isTrash;
        slot.group = go.GetComponent<CanvasGroup>();
        slot.bg = go.GetComponent<Image>();
        slot.outline = go.AddComponent<Outline>();
        slot.outline.effectDistance = new Vector2(2, -2);

        slot.icon = MakeImage(go.transform, "Icon", Color.white);
        slot.icon.preserveAspect = true;
        slot.icon.enabled = false;

        slot.label = MakeText(go.transform, "Label", "", 12, Color.white, TextAnchor.MiddleCenter);
        Stretch(slot.label.rectTransform, 5);

        slot.number = MakeText(go.transform, "Number", "", 12, new Color(1, 1, 1, 0.55f), TextAnchor.UpperLeft);
        Stretch(slot.number.rectTransform, 4);
        if (!isTrash && index >= 0 && index < inventory.HotbarSize)
            slot.number.text = (index + 1).ToString();

        if (isTrash) slot.BuildTrashIcon();

        slot.Refresh(null, false);
        return slot;
    }

    public static Image MakeImage(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    public static Text MakeText(Transform parent, string name, string content, int size, Color color, TextAnchor anchor)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>();
        t.font = InventoryUI.DefaultFont;
        t.text = content;
        t.fontSize = size;
        t.color = color;
        t.alignment = anchor;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        return t;
    }

    static void Stretch(RectTransform rt, float margin)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(margin, margin);
        rt.offsetMax = new Vector2(-margin, -margin);
    }

    // Prullenbakje getekend met simpele blokjes (geen sprites nodig)
    void BuildTrashIcon()
    {
        var white = new Color(1f, 1f, 1f, 0.92f);
        var line = new Color(0.38f, 0.13f, 0.13f, 1f);
        Part("Handle", new Vector2(0, 18), new Vector2(14, 4), white);
        Part("Lid", new Vector2(0, 13), new Vector2(34, 5), white);
        Part("Body", new Vector2(0, -6), new Vector2(26, 28), white);
        Part("L1", new Vector2(-6, -6), new Vector2(3, 18), line);
        Part("L2", new Vector2(0, -6), new Vector2(3, 18), line);
        Part("L3", new Vector2(6, -6), new Vector2(3, 18), line);
    }

    void Part(string partName, Vector2 pos, Vector2 size, Color color)
    {
        var rt = MakeImage(transform, partName, color).rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    // ---------- weergave ----------
    public void Refresh(ItemData item, bool isSelected)
    {
        selected = isSelected;
        if (isTrash) { UpdateColors(); return; }

        bool hasItem = item != null;
        Sprite sprite = hasItem ? InventoryUI.IconOf(item) : null;

        icon.sprite = sprite;
        icon.enabled = sprite != null;

        if (!hasItem)
        {
            label.text = "";
        }
        else
        {
            label.text = InventoryUI.NameOf(item);

            var lrt = label.rectTransform;
            if (sprite != null)
            {
                // icoon + naam klein onderaan
                lrt.anchorMin = new Vector2(0, 0);
                lrt.anchorMax = new Vector2(1, 0);
                lrt.offsetMin = new Vector2(2, 2);
                lrt.offsetMax = new Vector2(-2, 16);
                label.fontSize = 10;
                label.alignment = TextAnchor.LowerCenter;

                var irt = icon.rectTransform;
                irt.anchorMin = Vector2.zero;
                irt.anchorMax = Vector2.one;
                irt.offsetMin = new Vector2(8, 16);
                irt.offsetMax = new Vector2(-8, -8);
            }
            else
            {
                // geen icoon: naam groot in het midden
                Stretch(lrt, 5);
                label.fontSize = 13;
                label.alignment = TextAnchor.MiddleCenter;
            }
        }

        UpdateColors();
    }

    void UpdateColors()
    {
        if (isTrash)
        {
            bg.color = hover ? TrashHover : TrashNormal;
            outline.effectColor = hover ? new Color(1f, 0.45f, 0.45f, 1f) : BorderColor;
            return;
        }

        bg.color = hover ? HoverColor : NormalColor;
        outline.effectColor = selected ? SelectedColor : BorderColor;
        outline.effectDistance = selected ? new Vector2(3, -3) : new Vector2(2, -2);
    }

    public void SetDim(bool dim)
    {
        group.alpha = dim ? 0.4f : 1f;
    }

    // ---------- input ----------
    public void OnBeginDrag(PointerEventData e)
    {
        if (isTrash || index < 0) return;
        var item = owner.GetItem(index);
        if (item == null) return;

        owner.BeginDrag(this, item);
        owner.MoveGhost(e.position);
    }

    public void OnDrag(PointerEventData e)
    {
        if (owner.DragSource == this) owner.MoveGhost(e.position);
    }

    public void OnEndDrag(PointerEventData e)
    {
        if (owner.DragSource == this) owner.EndDrag();
    }

    public void OnDrop(PointerEventData e)
    {
        var src = owner.DragSource;
        if (src == null || index == src.index && !isTrash) return;

        if (isTrash) owner.inv.DeleteSlot(src.index);
        else owner.inv.SwapItems(src.index, index);
    }

    public void OnPointerClick(PointerEventData e)
    {
        if (isTrash || index < 0) return;
        if (index < inventory.HotbarSize) owner.inv.Select(index);
    }

    public void OnPointerEnter(PointerEventData e) { hover = true; UpdateColors(); }
    public void OnPointerExit(PointerEventData e) { hover = false; UpdateColors(); }
}