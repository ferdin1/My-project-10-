using Unity.Netcode;
using UnityEngine;

public class PlacementNetwork : NetworkBehaviour
{
    public float maxPlaceDistance = 3f;

    // Client (eigenaar) -> Server
    [ServerRpc]
    public void PlaceServerRpc(uint prefabHash, string blockId)
    {
        var links = NetworkManager.NetworkConfig.Prefabs.NetworkPrefabOverrideLinks;
        if (!links.TryGetValue(prefabHash, out var np))
        { Debug.LogWarning("[PlaceRPC] prefab niet in NetworkPrefabs-lijst"); return; }

        var prefab = np.Prefab;
        if (prefab == null || prefab.GetComponent<PlacedItem>() == null)
        { Debug.LogWarning("[PlaceRPC] prefab heeft geen PlacedItem"); return; }

        if (!PlaceSlot.All.TryGetValue(blockId, out var slot))
        { Debug.LogWarning("[PlaceRPC] blockId niet gevonden: " + blockId); return; }
        if (!slot.IsFree) { Debug.LogWarning("[PlaceRPC] vakje bezet"); return; }

        float dist = Vector2.Distance(transform.position, slot.transform.position);
        if (dist > maxPlaceDistance) { Debug.LogWarning($"[PlaceRPC] te ver weg: {dist}"); return; }

        var go = Instantiate(prefab);
        go.GetComponent<PlacedItem>().slotId.Value = blockId;
        go.GetComponent<NetworkObject>().Spawn();
        Debug.Log("[PlaceRPC] gespawnd op " + blockId);
    }
}