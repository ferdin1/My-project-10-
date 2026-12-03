using System;
using System.Collections.Generic;
using UnityEngine;

public class inventory : MonoBehaviour
{
    public const int HotbarSize = 9;

    public List<ItemData> items = new List<ItemData>();
    public Transform prefab;
    public int maxinventorysize;

    // De UI luistert hiernaar en tekent zichzelf opnieuw
    public event Action OnChanged;

    // Wordt door de UI aangezet als de inventory open is (blokkeert scroll/cijfertoetsen)
    [NonSerialized] public bool inputLocked;

    public int SelectedSlot => hotbar;

    [SerializeField] private ItemDatabase database;
    [SerializeField] private Holder holder;

    int hotbar = 0;
    
    public void NotifyChanged() => OnChanged?.Invoke();

    private void Awake()
    {
        database = FindFirstObjectByType<ItemDatabase>();
        holder = GetComponent<Holder>();
        if (holder == null)
        {
            Debug.Log("holder not found!");
        }

        // Maak lege inventory-slots aan
        for (int i = 0; i < maxinventorysize; i++)
        {
            items.Add(null);
        }

        if (database == null)
        {
            Debug.LogError("ItemDatabase not found!");
        }
    }
    public ItemData sendtoinventory(ItemData item)
    {
        if (item == null) return null;

        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] == null)
            {
                ItemData instance = Instantiate(item);
                items[i] = instance;

                if (i == hotbar) veranderd();
                else OnChanged?.Invoke();

                return instance;
            }
        }

        Debug.Log("Inventory is full!");
        return null;
    }
    public void sendtoinventory(int itemID)
    {
        if (database == null)
        {
            Debug.LogError("Database is null!");
            return;
        }

        // Haal item op uit database
        ItemData item = database.GetItem(itemID);

        if (item == null)
            return;

        // Zoek eerste lege slot
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] == null)
            {
                // Maak instantie van ScriptableObject
                items[i] = Instantiate(item);

                // Als het in je geselecteerde slot landt, direct in je hand
                if (i == hotbar) veranderd();
                else OnChanged?.Invoke();

                return;
            }
        }

        Debug.Log("Inventory is full!");
    }

    void Update()
    {
        if (inputLocked) return;

        // Scrollwiel
        float scroll = Input.GetAxis("Mouse ScrollWheel");

        if (scroll > 0f)
        {
            hotbar++;
            veranderd();
        }
        else if (scroll < 0f)
        {
            hotbar--;
            veranderd();
        }

        // Toetsen 1 t/m 9
        int range = Mathf.Min(HotbarSize, items.Count);
        for (int i = 0; i < range; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i))
            {
                hotbar = i;
                veranderd();
            }
        }
    }

    public void Select(int slot)
    {
        hotbar = slot;
        veranderd();
    }

    public void veranderd()
    {
        if (items.Count == 0) return;

        // De hotbar zijn alleen de eerste 9 slots
        int range = Mathf.Min(HotbarSize, items.Count);
        if (hotbar >= range) hotbar = 0;
        if (hotbar < 0) hotbar = range - 1;

        ItemData selectedItem = items[hotbar];

        // null betekent: hand leeg. SetItem(null) vernietigt het oude object.
        if (holder != null) holder.SetItem(selectedItem);

        OnChanged?.Invoke();
    }

    // Wissel twee slots om (gebruikt door drag & drop)
    public void SwapItems(int a, int b)
    {
        if (a == b) return;
        if (a < 0 || b < 0 || a >= items.Count || b >= items.Count) return;

        (items[a], items[b]) = (items[b], items[a]);

        // Als het geselecteerde slot veranderde, moet de hand ook updaten
        if (a == hotbar || b == hotbar) veranderd();
        else OnChanged?.Invoke();
    }

    // Prullenbak: gooi het item in dit slot weg
    public void DeleteSlot(int slot)
    {
        if (slot < 0 || slot >= items.Count) return;

        ItemData item = items[slot];
        if (item == null) return;

        items[slot] = null;

        if (slot == hotbar && holder != null) holder.Clear();

        Destroy(item); // het was een Instantiate-kopie, dus netjes opruimen
        OnChanged?.Invoke();
    }

    public void RemoveItem(ItemData item)
    {
        int slot = items.IndexOf(item);
        if (slot < 0) return;

        items[slot] = null;
        if (holder != null) holder.Clear(); // altijd, ook als het niet je geselecteerde slot is

        OnChanged?.Invoke();
    }
}