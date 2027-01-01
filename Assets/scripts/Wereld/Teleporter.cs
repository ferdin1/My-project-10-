using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Components;

public class Teleporter : Interactable
{
    [SerializeField] private Transform destination;

    // SERVER: Ontvangt de interactie en bepaalt welke client geteleporteerd wordt.
    public override void Interact(GameObject interactor)
    {
        ulong clientId = interactor.GetComponent<NetworkObject>().OwnerClientId;

        // SERVER: Stuur het teleportbericht alleen naar de betreffende client.
        var sendTo = new ClientRpcParams
        {
            Send = new ClientRpcSendParams { TargetClientIds = new ulong[] { clientId } }
        };

        TeleportClientRpc(destination.position, sendTo);
    }

    // CLIENT: Alleen de geselecteerde client voert de teleportatie uit.
    [ClientRpc]
    void TeleportClientRpc(Vector3 position, ClientRpcParams clientRpcParams = default)
    {
        // CLIENT: Pak de eigen lokale speler.
        var player = NetworkManager.Singleton.LocalClient.PlayerObject;

        if (player.TryGetComponent(out Rigidbody2D rb))
            rb.linearVelocity = Vector2.zero; // Reset bewegingssnelheid.

        // CLIENT: Verplaats de speler via NetworkTransform zodat de positie synchroniseert.
        if (player.TryGetComponent(out NetworkTransform nt))
            //voeg hier tooe dat de camera a
            nt.Teleport(position, player.transform.rotation, player.transform.localScale);
        else
            player.transform.position = position;
    }
}