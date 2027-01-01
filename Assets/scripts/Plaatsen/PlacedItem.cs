using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

public class PlacedItem : NetworkBehaviour
{
    public NetworkVariable<FixedString32Bytes> slotId = new(default);

    public bool IsPlaced => !slotId.Value.IsEmpty;
    PlaceSlot current;

    void Awake()
    {
        // Anders draait Netcode je SetParent terug (PlaceSlot is geen NetworkObject)
        GetComponent<NetworkObject>().AutoObjectParentSync = false;
    }

    public override void OnNetworkSpawn()
    {
        slotId.OnValueChanged += (_, n) => Apply(n.ToString());
        Apply(slotId.Value.ToString());
    }

    public override void OnNetworkDespawn() => ClearSlot();

    void Apply(string id)
    {
        ClearSlot();
        if (string.IsNullOrEmpty(id)) return;
        if (!PlaceSlot.All.TryGetValue(id, out var slot)) return;

        current = slot;
        slot.occupant = this;
        transform.SetParent(slot.Anchor, false);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
    }

    void ClearSlot()
    {
        if (current != null && current.occupant == this) current.occupant = null;
        current = null;
    }
}