using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public class InventoryUI : MonoBehaviour
{
    [Header("Koppelingen")]
    public inventory inv;
    public RectTransform panel;

    [Header("Eigen slots")]
    public InventorySlotUI[] hotbarSlots;   // 9 stuks, op volgorde
    public InventorySlotUI[] gridSlots;     // de rest, op volgorde
    public InventorySlotUI trashSlot;
    public InventorySlotUI ghost;           // icoon dat je muis volgt

    [Header("Shop UI positie")]
    public Vector2 normalePositie;
    public Vector2 shopPositie;
    [Header("Instellingen")]
    public KeyCode toggleKey = KeyCode.Tab;
    public bool controlCursor = true;

    [Tooltip("Scripts die uit moeten als de inventory open is")]
    public MonoBehaviour[] disableWhileOpen;

    public bool inshop { get; private set; }

    public bool IsOpen { get; private set; }
    public InventorySlotUI DragSource { get; private set; }

    readonly List<InventorySlotUI> slots = new List<InventorySlotUI>();

    // ---------- helpers ----------

    static Font _font;

    public static Font DefaultFont
    {
        get
        {
            if (_font == null)
                _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            if (_font == null)
                _font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            return _font;
        }
    }

    public static string NameOf(ItemData item)
    {
        return string.IsNullOrEmpty(item.itemName)
            ? item.name.Replace("(Clone)", "").Trim()
            : item.itemName;
    }

    public static Sprite IconOf(ItemData item)
    {
        const BindingFlags flags =
            BindingFlags.Public |
            BindingFlags.NonPublic |
            BindingFlags.Instance;

        var type = item.GetType();

        foreach (var n in new[] {
            "icon", "Icon", "sprite", "Sprite", "image", "Image"
        })
        {
            var f = type.GetField(n, flags);

            if (f != null && f.FieldType == typeof(Sprite))
                return (Sprite)f.GetValue(item);

            var p = type.GetProperty(n, flags);

            if (p != null && p.CanRead &&
                p.PropertyType == typeof(Sprite))
                return (Sprite)p.GetValue(item);
        }

        return null;
    }

    public ItemData GetItem(int i)
    {
        return (inv != null && i >= 0 && i < inv.items.Count)
            ? inv.items[i]
            : null;
    }

    // ---------- lifecycle ----------

    void Start()
    {
        if (inv == null)
            inv = FindFirstObjectByType<inventory>();

        if (inv == null)
        {
            Debug.LogError("InventoryUI: geen inventory gevonden!");
            enabled = false;
            return;
        }

        slots.AddRange(hotbarSlots);
        slots.AddRange(gridSlots);

        if (slots.Count != inv.items.Count || slots.Contains(null) || ghost == null)
        {
            Debug.LogError($"InventoryUI: controleer je slots! {slots.Count} slots, " +
                           $"{inv.items.Count} inventory-plekken, geen lege vakjes en een ghost nodig.");
            enabled = false;
            return;
        }

        for (int i = 0; i < slots.Count; i++)
            slots[i].Init(this, i, false);

        if (trashSlot != null)
            trashSlot.Init(this, -1, true);

        ghost.Init(this, -1, false);
        ghost.GetComponent<CanvasGroup>().blocksRaycasts = false;
        ghost.gameObject.SetActive(false);

        inv.OnChanged += RefreshAll;

        RefreshAll();

        SetOpen(false, false);
    }

    void OnDestroy()
    {
        if (inv != null)
            inv.OnChanged -= RefreshAll;
    }

    void Update()
    {
        // Geen inventory-toggle toestaan tijdens de shop
        if (inshop)
            return;

        if (Input.GetKeyDown(toggleKey))
        {
            SetOpen(!IsOpen, false);
        }
        else if (IsOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            SetOpen(false, false);
        }
    }

    // ---------- OPEN / CLOSE ----------

    // Koppel deze aan de On Click van je sluitknop
    public void Sluit()
    {
        if (inshop) return; // de shop sluit je via de shop zelf
        SetOpen(false, false);
    }

    public void SetOpen(bool open, bool shop)
    {
        IsOpen = open;
        inshop = shop;

        panel.gameObject.SetActive(open);

        // UI verplaatsen wanneer de shop open is
        panel.anchoredPosition = shop ? shopPositie : normalePositie;

        inv.inputLocked = open;

        if (controlCursor)
        {
            Cursor.lockState = open
                ? CursorLockMode.None
                : CursorLockMode.Locked;

            Cursor.visible = open;
        }

        if (disableWhileOpen != null)
        {
            foreach (var b in disableWhileOpen)
            {
                if (b != null)
                    b.enabled = !open;
            }
        }

        if (!open)
            EndDrag();
    }

    // ---------- INVENTORY REFRESH ----------

    void RefreshAll()
    {
        for (int i = 0; i < slots.Count; i++)
        {
            slots[i].Refresh(
                inv.items[i],
                i == inv.SelectedSlot
            );
        }
    }

    // ---------- DRAG & DROP ----------

    public void BeginDrag(InventorySlotUI source, ItemData item)
    {
        DragSource = source;

        source.SetDim(true);

        ghost.gameObject.SetActive(true);
        ghost.transform.SetAsLastSibling();

        ghost.Refresh(item, false);
    }

    public void MoveGhost(Vector2 screenPos)
    {
        if (ghost != null)
            ghost.transform.position = screenPos;
    }

    public void EndDrag()
    {
        if (DragSource != null)
            DragSource.SetDim(false);

        DragSource = null;

        if (ghost != null)
            ghost.gameObject.SetActive(false);
    }
}