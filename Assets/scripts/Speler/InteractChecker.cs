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
    private bool promptShown;
    private KeyCode shownKey;
    private string shownText;
    private float shownHoldTime;
    private bool shownProgressBar;

    // Al gebruikt: geen prompt tot we de radius verlaten (of Release() komt)
    private Interactable consumed;
    private int blockInputFrame = -1;

    public override void OnNetworkSpawn()
    {
        // Alleen mijn eigen speler checkt
        if (!IsOwner) { enabled = false; return; }
        prompt = FindFirstObjectByType<InteractPrompt>(FindObjectsInactive.Include);
    }

    public override void OnNetworkDespawn()
    {
        ClearConsumed(false);
    }

    void Update()
    {
        FindClosest();
        HandleInput();
    }

    void HandleInput()
    {
        if (current == null) return;

        // Voorkomt dat dezelfde toetsdruk die iets sluit het direct weer opent
        if (Time.frameCount <= blockInputFrame) return;

        float requiredHoldTime = current.GetHoldTime(gameObject);

        // Geen inhouden nodig: meteen bij indrukken
        if (requiredHoldTime <= 0f)
        {
            if (Input.GetKeyDown(current.interactKey))
            {
                InteractServerRpc(current.NetworkObject);
                if (current.ConsumeAfterInteract) Consume(current);
            }
            return;
        }

        // Inhouden: begint pas bij een nieuwe druk op de toets
        if (Input.GetKeyDown(current.interactKey))
            holding = true;

        if (holding && Input.GetKey(current.interactKey))
        {
            holdTimer += Time.deltaTime;
            if (prompt) prompt.SetProgress(holdTimer / requiredHoldTime);

            if (holdTimer >= requiredHoldTime)
            {
                InteractServerRpc(current.NetworkObject);
                if (current.ConsumeAfterInteract) Consume(current);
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

    // --- Consumed (prompt weg na interactie) ---

    void Consume(Interactable item)
    {
        ClearConsumed(false);
        consumed = item;
        consumed.Released += OnConsumedReleased;
    }

    void OnConsumedReleased()
    {
        ClearConsumed(false);
        blockInputFrame = Time.frameCount;
    }

    void ClearConsumed(bool callLeave)
    {
        if (consumed == null) return;

        var old = consumed;
        old.Released -= OnConsumedReleased;
        consumed = null;

        if (callLeave) old.OnInteractLeave(gameObject);
    }

    void FindClosest()
    {
        int count = Physics2D.OverlapCircleNonAlloc(transform.position, radius, hits, interactLayers);

        Interactable closest = null;
        float best = float.MaxValue;
        bool consumedInRange = false;

        for (int i = 0; i < count; i++)
        {
            var item = hits[i].GetComponent<Interactable>();
            if (item == null) continue;

            // Al gebruikt: negeren, maar wel onthouden dat hij nog in range is
            if (item == consumed) { consumedInRange = true; continue; }

            if (!item.IsSpawned || !item.CanInteract(gameObject)) continue;

            float d = ((Vector2)hits[i].transform.position - (Vector2)transform.position).sqrMagnitude;
            if (d < best) { best = d; closest = item; }
        }

        // Buiten de radius gelopen -> weer bruikbaar
        if (!consumedInRange) ClearConsumed(true);

        if (closest == current)
        {
            ToonPrompt();
            return;
        }

        if (current != null) current.OnUnfocus(gameObject);
        current = closest;
        ResetHold();

        if (current != null)
        {
            current.OnFocus(gameObject);
            ToonPrompt();
        }
        else
        {
            promptShown = false;
            if (prompt) prompt.Hide();
        }
    }

    void ToonPrompt()
    {
        if (current == null || prompt == null) return;

        float currentHoldTime = current.GetHoldTime(gameObject);
        string currentText = current.GetPromptText(gameObject);
        bool showBar = currentHoldTime > 0f && current.showProgressBar;

        if (promptShown && shownKey == current.interactKey && shownText == currentText &&
            Mathf.Approximately(shownHoldTime, currentHoldTime) && shownProgressBar == showBar)
            return;

        ResetHold();
        shownKey = current.interactKey;
        shownText = currentText;
        shownHoldTime = currentHoldTime;
        shownProgressBar = showBar;
        promptShown = true;
        prompt.Show(shownKey, shownText, current.transform, showBar);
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