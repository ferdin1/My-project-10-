using System;
using System.Collections.Generic;
using UnityEngine;

public partial class inventory : MonoBehaviour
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

    [Header("Speler als inventory open is")]
    [SerializeField] private SpelerBlokkade blokkeerSpeler = SpelerBlokkade.Beweging;

    int hotbar = 0;
    bool isGeblokkeerd;
    SpelerBlokkades blokkades;

    public void NotifyChanged() => OnChanged?.Invoke();

    private void Awake()
    {
        database = FindFirstObjectByType<ItemDatabase>();
        holder = GetComponent<Holder>();
        if (holder == null) Debug.Log("holder not found!");

        // Startitems tellen mee: kopieer ze (zodat het asset niet verandert)
        for (int i = 0; i < items.Count; i++)
            if (items[i] != null) items[i] = Instantiate(items[i]);

        // Vul aan met lege plekken tot precies maxinventorysize
        while (items.Count < maxinventorysize)
            items.Add(null);
        if (items.Count > maxinventorysize)
            items.RemoveRange(maxinventorysize, items.Count - maxinventorysize);

        if (database == null) Debug.LogError("ItemDatabase not found!");
    }

    // Zet een eventueel startitem meteen in je hand
    void Start() => veranderd();

    static bool KanStapelen(ItemData a, ItemData b) =>
        a != null && b != null && a.stackable && a.id == b.id;

    // Geeft het item in de inventory terug, of null als het niet (helemaal) past
    public ItemData sendtoinventory(ItemData item)
    {
        if (item == null) return null;

        int over = Mathf.Max(1, item.amount);
        int perSlot = item.stackable ? Mathf.Max(1, item.maxStack) : over;

        // Eerst kijken of alles past, anders niets toevoegen
        int ruimte = 0;
        foreach (var it in items)
        {
            if (it == null) ruimte += perSlot;
            else if (KanStapelen(it, item)) ruimte += Mathf.Max(0, perSlot - it.amount);
        }
        if (ruimte < over)
        {
            Debug.Log("Inventory is full!");
            return null;
        }

        ItemData resultaat = null;

        // Eerst bestaande stapels aanvullen
        for (int i = 0; i < items.Count && over > 0; i++)
        {
            if (!KanStapelen(items[i], item)) continue;
            int erbij = Mathf.Min(over, perSlot - items[i].amount);
            if (erbij <= 0) continue;
            items[i].amount += erbij;
            over -= erbij;
            resultaat = items[i];
        }

        // Daarna lege slots gebruiken
        bool inHand = false;
        for (int i = 0; i < items.Count && over > 0; i++)
        {
            if (items[i] != null) continue;
            items[i] = Instantiate(item);
            items[i].amount = Mathf.Min(over, perSlot);
            over -= items[i].amount;
            resultaat = items[i];
            if (i == hotbar) inHand = true;
        }

        if (inHand) veranderd();
        else OnChanged?.Invoke();

        return resultaat;
    }

    public void sendtoinventory(int itemID)
    {
        if (database == null)
        {
            Debug.LogError("Database is null!");
            return;
        }

        sendtoinventory(database.GetItem(itemID));
    }

    // Haal 1 van een stapel af (plaatsen, visaas, eten)
    public void UseOne(ItemData item)
    {
        if (item == null || !items.Contains(item)) return;

        if (item.amount > 1)
        {
            item.amount--;
            OnChanged?.Invoke();
        }
        else RemoveItem(item);
    }

    // Laat een item slijten; bij 0 gaat het stuk
    public void Damage(ItemData item, int schade)
    {
        if (item == null || item.maxDurability <= 0 || !items.Contains(item)) return;

        item.durability -= schade;
        if (item.durability <= 0) RemoveItem(item);
        else OnChanged?.Invoke();
    }

    void Update()
    {
        // Moet boven de return staan
        UpdateBlokkade();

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

    // Zet de blokkade aan/uit zodra de inventory open/dicht gaat
    void UpdateBlokkade()
    {
        if (inputLocked == isGeblokkeerd) return;
        isGeblokkeerd = inputLocked;

        if (blokkades == null) blokkades = GetComponentInChildren<SpelerBlokkades>();
        if (blokkades == null) return;

        if (isGeblokkeerd) blokkades.Blokkeer(this, blokkeerSpeler);
        else blokkades.Deblokkeer(this);
    }

    void OnDisable()
    {
        if (isGeblokkeerd && blokkades != null) blokkades.Deblokkeer(this);
        isGeblokkeerd = false;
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

        // null betekent: hand leeg. SetItem(null) vernietigt het oude object.
        if (holder != null) holder.SetItem(items[hotbar]);

        OnChanged?.Invoke();
    }

    // Wissel twee slots om, of voeg stapels samen (drag & drop)
    public void SwapItems(int a, int b)
    {
        if (a == b) return;
        if (a < 0 || b < 0 || a >= items.Count || b >= items.Count) return;

        if (KanStapelen(items[a], items[b]) && items[b].amount < items[b].maxStack)
        {
            int erbij = Mathf.Min(items[a].amount, items[b].maxStack - items[b].amount);
            items[b].amount += erbij;
            items[a].amount -= erbij;
            if (items[a].amount <= 0) DeleteSlot(a);
            else OnChanged?.Invoke();
            return;
        }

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