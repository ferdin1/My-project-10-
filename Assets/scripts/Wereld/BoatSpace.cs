using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class BoatSpace : NetworkBehaviour
{
    // Aantal colliders per speler dat in de trigger zit
    readonly Dictionary<NetworkObject, int> spelers = new();

    void OnTriggerEnter2D(Collider2D other)
    {
        NetworkObject speler = other.GetComponentInParent<NetworkObject>();

        if (speler == null || !speler.IsPlayerObject || !speler.IsOwner)
            return;

        spelers.TryGetValue(speler, out int aantal);
        spelers[speler] = aantal + 1;

        // Alleen bij de eerste collider parenten
        if (aantal == 0)
            ZetParentServerRpc(speler, true);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        NetworkObject speler = other.GetComponentInParent<NetworkObject>();

        if (speler == null || !spelers.TryGetValue(speler, out int aantal))
            return;

        if (aantal > 1)
        {
            spelers[speler] = aantal - 1;
            return;
        }

        spelers.Remove(speler);

        if (IsSpawned && speler.IsSpawned)
            ZetParentServerRpc(speler, false);
    }

    [ServerRpc(RequireOwnership = false)]
    void ZetParentServerRpc(NetworkObjectReference spelerRef, bool aanBoord,
        ServerRpcParams rpcParams = default)
    {
        if (!spelerRef.TryGet(out NetworkObject speler))
            return;

        // Een client mag alleen zijn eigen speler verplaatsen
        if (speler.OwnerClientId != rpcParams.Receive.SenderClientId)
            return;

        if (aanBoord)
            speler.TrySetParent(NetworkObject, true);
        else if (speler.transform.parent == NetworkObject.transform)
            speler.TryRemoveParent(true);
    }
}