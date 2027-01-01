using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class InventorySlotUI : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler,
    IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    public const float Size = 72f;

    [Header("Onderdelen van jouw slot")]
    public Image icon;                  // plaatje van het item
    public Text label;                  // optioneel: naam van het item
    public GameObject selectedFrame;    // optioneel: rand bij geselecteerd slot
    public GameObject hoverFrame;       // optioneel: effect bij muis erboven
    public Text amountText;             // optioneel: aantal bij stapels
    public RectTransform durabilityBar; // optioneel: vulling van de durability-balk (parent = achtergrond)

    // Worden door InventoryUI ingevuld
    [HideInInspector] public int index;
    [HideInInspector] public bool isTrash;

    InventoryUI owner;
    CanvasGroup group;
    ItemData shownItem;

    public void Init(InventoryUI owner, int index, bool isTrash)
    {
        this.owner = owner;
        this.index = index;
        this.isTrash = isTrash;
        group = GetComponent<CanvasGroup>();

        // Balk vergeten te koppelen? Zelf zoeken.
        if (durabilityBar == null)
            durabilityBar = transform.Find("Durability/Vulling") as RectTransform;

        SetHover(false);
        Refresh(null, false);
    }

    // ---------- helpers (voor als andere scripts ze gebruiken) ----------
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

    // ---------- weergave ----------
    public void Refresh(ItemData item, bool isSelected)
    {
        if (isTrash) return; // jouw prullenbak blijft zoals je hem maakt

        if (selectedFrame != null) selectedFrame.SetActive(isSelected);

        Sprite sprite = item != null ? InventoryUI.IconOf(item) : null;

        if (icon != null)
        {
            icon.sprite = sprite;
            icon.enabled = sprite != null;
        }

        if (label != null)
            label.text = item != null ? InventoryUI.NameOf(item) : "";

        if (amountText != null)
            amountText.text = item != null && item.amount > 1 ? item.amount.ToString() : "";

        shownItem = item;
        UpdateDurability();
    }

    void UpdateDurability()
    {
        if (isTrash || durabilityBar == null) return;

        // Geen balk bij stapelbare items of amount > 1: het getal is genoeg
        bool kanStuk = shownItem != null
                       && shownItem.maxDurability > 0
                       && !shownItem.stackable
                       && shownItem.amount <= 1;

        durabilityBar.parent.gameObject.SetActive(kanStuk);
        if (!kanStuk) return;

        float deel = Mathf.Clamp01((float)shownItem.durability / shownItem.maxDurability);
        durabilityBar.anchorMin = Vector2.zero;
        durabilityBar.anchorMax = new Vector2(deel, 1);
        durabilityBar.offsetMin = durabilityBar.offsetMax = Vector2.zero;

        var vulling = durabilityBar.GetComponent<Image>();
        if (vulling != null)
            vulling.color = deel <= 0.2f ? Color.red
                          : deel <= 0.5f ? Color.yellow
                          : Color.green;
    }

    public void SetDim(bool dim)
    {
        group.alpha = dim ? 0.4f : 1f;
    }

    void SetHover(bool hover)
    {
        if (hoverFrame != null) hoverFrame.SetActive(hover);
    }

    void OnDisable()
    {
        SetHover(false);
        if (VerkoopTooltip.Instance != null) VerkoopTooltip.Instance.Verberg(index);
    }

    // ---------- input ----------

    // Slepen begint op het slot waar je het item vastpakt (alleen linkerknop)
    public void OnBeginDrag(PointerEventData e)
    {
        if (e.button != PointerEventData.InputButton.Left) return;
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

    // HIER wordt gewisseld: op het slot waar je loslaat
    public void OnDrop(PointerEventData e)
    {
        var src = owner.DragSource;
        if (src == null || (index == src.index && !isTrash)) return;

        if (isTrash) owner.inv.DeleteSlot(src.index);
        else owner.inv.SwapItems(src.index, index);
    }

    public void OnPointerClick(PointerEventData e)
    {
        if (isTrash || index < 0) return;

        if (e.button == PointerEventData.InputButton.Right)
        {
            owner.inv.Verkoop(index);
            return;
        }

        if (index < inventory.HotbarSize) owner.inv.Select(index);
    }

    public void OnPointerEnter(PointerEventData e)
    {
        SetHover(true);
        if (!isTrash && index >= 0 && VerkoopTooltip.Instance != null)
            VerkoopTooltip.Instance.Toon(owner.inv, index);
    }

    public void OnPointerExit(PointerEventData e)
    {
        SetHover(false);
        if (VerkoopTooltip.Instance != null) VerkoopTooltip.Instance.Verberg(index);
    }
}