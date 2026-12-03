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

    // SERVER: wat er gebeurt bij interact
    public abstract void Interact(GameObject interactor);

    // Lokaal (prompt) en server (check). Gebruik alleen NetworkVariables hierin.
    public virtual bool CanInteract(GameObject interactor) => true;

    // Lokaal, optioneel (gloed, geluid, ...)
    public virtual void OnFocus(GameObject interactor) { }
    public virtual void OnUnfocus(GameObject interactor) { }
}