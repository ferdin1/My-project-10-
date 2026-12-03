using UnityEngine;
using Unity.Netcode;

// Op de speler-prefab
public class InteractChecker : NetworkBehaviour
{
    [SerializeField] private float radius = 1.5f;
    [SerializeField] private LayerMask interactLayers = ~0;

    private InteractPrompt prompt;
    private Interactable current;
    private readonly Collider2D[] hits = new Collider2D[16];

    private float holdTimer;
    private bool holding;

    public override void OnNetworkSpawn()
    {
        // Alleen mijn eigen speler checkt
        if (!IsOwner) { enabled = false; return; }
        prompt = FindFirstObjectByType<InteractPrompt>(FindObjectsInactive.Include);
    }

    void Update()
    {
        FindClosest();
        HandleInput();
    }

    void HandleInput()
    {
        if (current == null) return;

        // Geen inhouden nodig: meteen bij indrukken
        if (current.holdTime <= 0f)
        {
            if (Input.GetKeyDown(current.interactKey))
                InteractServerRpc(current.NetworkObject);
            return;
        }

        // Inhouden: begint pas bij een nieuwe druk op de toets
        if (Input.GetKeyDown(current.interactKey))
            holding = true;

        if (holding && Input.GetKey(current.interactKey))
        {
            holdTimer += Time.deltaTime;
            if (prompt) prompt.SetProgress(holdTimer / current.holdTime);

            if (holdTimer >= current.holdTime)
            {
                InteractServerRpc(current.NetworkObject);
                ResetHold();
            }
        }
        else if (!Input.GetKey(current.interactKey))
        {
            ResetHold(); // losgelaten voor het klaar was
        }
    }

    void ResetHold()
    {
        holding = false;
        holdTimer = 0f;
        if (prompt) prompt.SetProgress(0f);
    }

    void FindClosest()
    {
        int count = Physics2D.OverlapCircleNonAlloc(transform.position, radius, hits, interactLayers);

        Interactable closest = null;
        float best = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            var item = hits[i].GetComponent<Interactable>();
            if (item == null || !item.IsSpawned || !item.CanInteract(gameObject)) continue;

            float d = ((Vector2)hits[i].transform.position - (Vector2)transform.position).sqrMagnitude;
            if (d < best) { best = d; closest = item; }
        }

        if (closest == current) return;

        if (current != null) current.OnUnfocus(gameObject);
        current = closest;
        ResetHold();

        if (current != null)
        {
            current.OnFocus(gameObject);
            bool showBar = current.holdTime > 0f && current.showProgressBar;
            if (prompt) prompt.Show(current.interactKey, current.promptText, current.transform, showBar);
        }
        else if (prompt) prompt.Hide();
    }

    // Client -> Server
    [ServerRpc]
    void InteractServerRpc(NetworkObjectReference target)
    {
        if (!target.TryGet(out NetworkObject obj)) return;

        var item = obj.GetComponent<Interactable>();
        if (item == null) return;

        // Server checkt zelf, vertrouw de client niet
        float dist = Vector2.Distance(transform.position, item.transform.position);
        if (dist > radius + 0.5f) return;
        if (!item.CanInteract(gameObject)) return;

        item.Interact(gameObject);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}