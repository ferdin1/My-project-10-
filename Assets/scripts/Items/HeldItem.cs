using Unity.Netcode;
using UnityEngine;

public class HeldItem : MonoBehaviour
{
    public ItemData data { get; private set; }
    private bool broken;

    [Header("Plaatsen (alleen als data.plaatsbaar)")]
    public KeyCode plaatsKey = KeyCode.Mouse1;   // Mouse0 is aanvallen/hengelen
    public float reach = 1f;
    public float probeRadius = 0.3f;
    public bool debugPlaatsen = true;            // zet uit als het werkt

    PlayerFacing facing;
    PlacementNetwork net;
    PlaceSlot target;
    readonly Collider2D[] hits = new Collider2D[8];

    // Komt automatisch uit de ItemData
    public bool Plaatsbaar => data != null && data.plaatsbaar;

    public void Init(ItemData itemData)
    {
        data = itemData;
        broken = false;

        if (debugPlaatsen)
            Debug.Log($"[Place] Init op {name}: item = {(itemData ? itemData.name : "NULL")}, plaatsbaar = {(itemData ? itemData.plaatsbaar.ToString() : "-")}", this);

        OnInit();
    }

    protected virtual void OnInit() { }

    public void Damage(int amount = 1)
    {
        // maxDurability 0 = kan niet stuk
        if (broken || data == null || data.maxDurability <= 0) return;

        data.durability = Mathf.Max(0, data.durability - amount);
        RefreshInventory();

        if (data.durability <= 0)
        {
            broken = true;
            Break();
        }
    }

    // Roep dit aan na ELKE wijziging aan data die je in de UI ziet
    protected void RefreshInventory()
    {
        inventory inv = GetComponentInParent<inventory>();
        if (inv != null) inv.NotifyChanged();
    }

    // Breekgeluid etc. mag hier in een afgeleide klasse
    protected virtual void Break() => RemoveFromInventory();

    // Zonder geluid: voor plaatsen. Haalt 1 van de stapel af
    protected void RemoveFromInventory()
    {
        inventory inv = GetComponentInParent<inventory>();
        if (inv != null) inv.UseOne(data);
    }

    // --- Plaatsen ---

    protected virtual bool CanPlaceNow() => true;

    // Net voor het item uit de inventory gaat (hier kun je data nog lezen)
    protected virtual void OnPlaced() { }

    // LateUpdate, want Sword heeft een eigen Update die er anders overheen valt
    void LateUpdate() => HandlePlacement();

    float dbgTime;
    void Dbg(string s)
    {
        if (!debugPlaatsen || Time.time < dbgTime) return;
        dbgTime = Time.time + 1f;
        Debug.Log($"[Place] {name}: {s}", this);
    }

    void HandlePlacement()
    {
        if (data == null) { Dbg("data is null (Init nooit aangeroepen?)"); return; }
        if (!data.plaatsbaar) { Dbg("plaatsbaar staat UIT op " + data.name); SetTarget(null); return; }
        if (!CanPlaceNow()) { Dbg("CanPlaceNow = false"); SetTarget(null); return; }

        if (facing == null) facing = GetComponentInParent<PlayerFacing>();
        if (net == null) net = GetComponentInParent<PlacementNetwork>();
        if (facing == null) { Dbg("geen PlayerFacing in parents"); return; }
        if (net == null) { Dbg("geen PlacementNetwork in parents"); return; }
        if (!facing.IsOwner) { Dbg("IsOwner = false"); return; }
        if (LayerMask.GetMask("PlaceSlot") == 0) { Dbg("layer 'PlaceSlot' bestaat niet"); return; }

        var found = FindSlot();
        if (found == null)
            Dbg("geen vrij vakje gevonden bij " + ((Vector2)facing.transform.position + facing.Direction * reach));
        SetTarget(found);

        if (target != null && Input.GetKeyDown(plaatsKey))
        {
            Debug.Log("[Place] RPC versturen naar " + target.blockId);
            Place(target);
        }
    }

    void Place(PlaceSlot slot)
    {
        string blockId = slot.blockId;

        var prefabNO = data.geplaatstPrefab ? data.geplaatstPrefab.GetComponent<NetworkObject>() : null;
        if (prefabNO == null)
        {
            Debug.LogError("[Place] geplaatstPrefab is leeg of heeft geen NetworkObject");
            return;   // item blijft in je inventory
        }

        uint hash = prefabNO.PrefabIdHash;   // was GlobalObjectIdHash (internal)
        SetTarget(null);

        net.PlaceServerRpc(hash, blockId);
        OnPlaced();
        RemoveFromInventory();   // kan dit object vernietigen (via holder.Clear), dus als laatste
    }

    PlaceSlot FindSlot()
    {
        Vector2 origin = (Vector2)facing.transform.position + facing.Direction * reach;
        int n = Physics2D.OverlapCircleNonAlloc(origin, probeRadius, hits, LayerMask.GetMask("PlaceSlot"));

        PlaceSlot best = null;
        float bestD = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            var slot = hits[i].GetComponentInParent<PlaceSlot>();
            if (slot == null || !slot.IsFree) continue;

            float d = ((Vector2)slot.transform.position - origin).sqrMagnitude;
            if (d < bestD) { bestD = d; best = slot; }
        }
        return best;
    }

    void SetTarget(PlaceSlot slot)
    {
        if (slot == target) return;
        if (target != null) target.SetHighlight(false);
        target = slot;
        if (target != null) target.SetHighlight(true);
    }

    protected virtual void OnDisable() => SetTarget(null);

    void OnDrawGizmosSelected()
    {
        if (facing == null) return;
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere((Vector2)facing.transform.position + facing.Direction * reach, probeRadius);
    }
}