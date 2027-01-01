using UnityEngine;
using Unity.Netcode;

// Basisklasse. Zet NIET los op een object, maar erf ervan (Cannon, Shop, ...)
// Object heeft nodig: NetworkObject + Collider2D + een script dat hiervan erft
public abstract class Interactable : NetworkBehaviour
{
    public KeyCode interactKey = KeyCode.E;
    public string promptText = "Interact";

    [Header("Inhouden")]
    [Tooltip("0 = meteen bij indrukken. Hoger = zoveel seconden ingedrukt houden.")]
    public float holdTime = 0f;
    [Tooltip("Laadbalkje tonen tijdens het inhouden (alleen als Hold Time > 0)")]
    public bool showProgressBar = true;

    [Header("Speler tijdens interactie")]
    [Tooltip("Wat wordt er bij de speler uitgezet zolang hij met dit object bezig is?")]
    public SpelerBlokkade blokkeerSpeler = SpelerBlokkade.Geen;

    // SERVER: wat er gebeurt bij interact
    public abstract void Interact(GameObject interactor);

    // Lokaal (prompt) en server (check). Gebruik alleen NetworkVariables hierin.
    public virtual bool CanInteract(GameObject interactor) => true;

    public virtual float GetHoldTime(GameObject interactor) => holdTime;
    public virtual string GetPromptText(GameObject interactor) => promptText;
    public virtual bool ConsumeAfterInteract => true;

    // Lokaal, optioneel (gloed, geluid, ...)
    public virtual void OnFocus(GameObject interactor) { }
    public virtual void OnUnfocus(GameObject interactor) { }

    // --- Speler blokkeren ---

    SpelerBlokkades geblokkeerdeSpeler;

    // Lokaal (op de client): zet de ingestelde dingen uit bij de lokale speler.
    // Roep dit aan op het moment dat de interactie bij de client begint
    // (bijv. in je ClientRpc of als de shop opent).
    protected void BlokkeerLokaleSpeler()
    {
        if (blokkeerSpeler == SpelerBlokkade.Geen) return;

        var client = NetworkManager != null ? NetworkManager.LocalClient : null;
        var speler = client != null ? client.PlayerObject : null;
        if (speler == null) return;

        var blokkades = speler.GetComponentInChildren<SpelerBlokkades>();
        if (blokkades == null)
        {
            Debug.LogWarning("Interactable: speler heeft geen SpelerBlokkades component!");
            return;
        }

        geblokkeerdeSpeler = blokkades;
        blokkades.Blokkeer(this, blokkeerSpeler);
    }

    // Lokaal: zet alles weer aan. Wordt ook automatisch gedaan door Release().
    protected void DeblokkeerLokaleSpeler()
    {
        if (geblokkeerdeSpeler != null) geblokkeerdeSpeler.Deblokkeer(this);
        geblokkeerdeSpeler = null;
    }

    // Veiligheidsnet: object verdwijnt terwijl de speler nog geblokkeerd is
    public override void OnNetworkDespawn()
    {
        DeblokkeerLokaleSpeler();
        base.OnNetworkDespawn();
    }

    // --- Prompt na interactie ---

    // Na een interactie blijft de prompt weg tot de speler weggelopen is.
    // Roep Release() aan (lokaal, op de client) als je klaar bent en de
    // prompt direct terug mag komen, bijvoorbeeld als een shop sluit.
    // Release() geeft ook de speler weer vrij.
    public event System.Action Released;
    protected void Release()
    {
        DeblokkeerLokaleSpeler();
        Released?.Invoke();
    }

    // Lokaal, optioneel: de speler liep na een interactie uit de radius.
    // Handig om een UI automatisch te sluiten.
    public virtual void OnInteractLeave(GameObject interactor) { }
}