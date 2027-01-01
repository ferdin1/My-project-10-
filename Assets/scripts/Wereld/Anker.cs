using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(NetworkObject), typeof(Collider2D))]
public class Anker : Interactable
{
    [SerializeField] Zijl zijl;
    [SerializeField, Min(0f), Tooltip("Tijd in seconden voordat het anker de bodem bereikt.")]
    float zakTijd = 3f;
    [SerializeField, Min(0f)] float ophalenHoldTime = 1.5f;
    [Header("Prompttekst")]
    [SerializeField] string promptLatenZakken = "Anker laten zakken";
    [SerializeField] string promptOphalen = "Anker ophalen";

    readonly NetworkVariable<bool> ligtBeneden = new(false);
    readonly NetworkVariable<bool> zakt = new(false);
    float landTijd;

    public bool LigtBeneden => ligtBeneden.Value;
    public override bool CanInteract(GameObject interactor) => !zakt.Value;

    void Awake()
    {
        interactKey = KeyCode.F;
        showProgressBar = true;
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (zijl == null)
        {
            NetworkObject netObject = GetComponentInParent<NetworkObject>();
            if (netObject != null) zijl = netObject.GetComponentInChildren<Zijl>();
            if (zijl == null) zijl = transform.root.GetComponentInChildren<Zijl>();
        }

        if (IsServer && zijl != null)
            zijl.SetAnkerBeneden(ligtBeneden.Value);
    }

    public override float GetHoldTime(GameObject interactor)
    {
        return ligtBeneden.Value ? ophalenHoldTime : 0f;
    }

    public override bool ConsumeAfterInteract => false;

    public override string GetPromptText(GameObject interactor)
    {
        return ligtBeneden.Value ? promptOphalen : promptLatenZakken;
    }

    void Update()
    {
        if (!IsServer || !zakt.Value || Time.time < landTijd) return;

        zakt.Value = false;
        ligtBeneden.Value = true;
        if (zijl != null) zijl.SetAnkerBeneden(true);
    }

    public override void Interact(GameObject interactor)
    {
        if (!IsServer) return;

        if (ligtBeneden.Value)
        {
            ligtBeneden.Value = false;
            if (zijl != null) zijl.SetAnkerBeneden(false);
            return;
        }

        if (zakt.Value) return;
        if (zakTijd <= 0f)
        {
            ligtBeneden.Value = true;
            if (zijl != null) zijl.SetAnkerBeneden(true);
            return;
        }

        zakt.Value = true;
        landTijd = Time.time + zakTijd;
    }
}