using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

public class Zijl : Interactable
{
    [Header("Zeil")]
    [SerializeField, FormerlySerializedAs("omlaagSnelheid")] float zeilOmhoogSnelheid = 3f;
    [SerializeField, FormerlySerializedAs("omhoogSnelheid")] float zeilOmlaagSnelheid = 1.5f;

    [Header("Beweging")]
    [SerializeField] float maxVaart = 8f;
    [SerializeField] float versnelling = 5f;
    [SerializeField] float vertraging = 0.75f;
    [SerializeField, Min(0f), Tooltip("Hoe snel de boot afremt zodra het anker de bodem raakt.")]
    float ankerRemSnelheid = 6f;
    [SerializeField] Transform bewegendObject;     // de parent (leeg laten = transform.parent)
    [SerializeField] Transform richtingObject;     // dit object bepaalt de vaarrichting (door Roer gedraaid). Leeg = bewegendObject
    [SerializeField] Vector2 richting = Vector2.up;    // lokale richting 'naar voren' (2D)

    // Zijlstand 0-10, handig voor animatie
    public NetworkVariable<int> zijlStand = new NetworkVariable<int>(0);

    // Alleen server
    float zijlFloat;
    float vaart;
    int zeilInput;
    bool heeftBestuurder;
    ulong bestuurderId;
    bool ankerBeneden;

    // Alleen client
    bool lokaalActief;
    int laatsteInput;

    // Voor andere scripts (bv. Roer). Alleen op de server betrouwbaar.
    public float Vaart => vaart;
    public float MaxVaart => maxVaart;
    public Transform RichtingObject => richtingObject;
    public bool AnkerBeneden => ankerBeneden;

    public void SetAnkerBeneden(bool beneden)
    {
        if (IsServer) ankerBeneden = beneden;
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (bewegendObject == null) bewegendObject = transform.parent;
        if (bewegendObject == null) Debug.LogWarning("Zijl: geen bewegendObject (geen parent)!");

        if (IsServer)
            NetworkManager.OnClientDisconnectCallback += OnClientDisconnect;
    }

    public override void OnNetworkDespawn()
    {
        if (IsServer && NetworkManager != null)
            NetworkManager.OnClientDisconnectCallback -= OnClientDisconnect;

        base.OnNetworkDespawn(); // deblokkeert ook de speler
    }

    // SERVER: bestuurder verdwijnt zonder Escape (disconnect/crash)
    void OnClientDisconnect(ulong id)
    {
        if (heeftBestuurder && id == bestuurderId)
        {
            heeftBestuurder = false;
            zeilInput = 0;
        }
    }

    // SERVER: speler interactt
    public override void Interact(GameObject interactor)
    {
        var netObj = interactor.GetComponentInParent<NetworkObject>();
        if (netObj == null) return;
        ulong id = netObj.OwnerClientId;

        if (heeftBestuurder && bestuurderId != id) return; // al in gebruik, maar 1 speler tegelijk

        heeftBestuurder = true;
        bestuurderId = id;

        var target = new ClientRpcParams
        {
            Send = new ClientRpcSendParams { TargetClientIds = new[] { id } }
        };
        ActiveerClientRpc(target);
    }

    // Alleen bij de speler die interactte
    [ClientRpc]
    void ActiveerClientRpc(ClientRpcParams p = default)
    {
        Debug.Log("Zijl actief op client");
        lokaalActief = true;
        BlokkeerLokaleSpeler(); // zet uit wat in de Inspector bij 'Blokkeer Speler' staat
    }

    // Speler loopt weg na interactie (zoals bij de shop)
    public override void OnInteractLeave(GameObject interactor)
    {
        if (lokaalActief) LokaalStoppen();
    }

    void Update()
    {
        if (IsServer) ServerUpdate();
        if (lokaalActief) LokaleInput();
    }

    // CLIENT: S versnelt, W vertraagt, F om eruit te gaan
    void LokaleInput()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        int input = 0;
        if (keyboard.sKey.isPressed) input += 1;
        if (keyboard.wKey.isPressed) input -= 1;
        if (input != laatsteInput)
        {
            laatsteInput = input;
            Debug.Log("Zijl input = " + input);
            InputServerRpc(input);
        }

        if (Keyboard.current.fKey.wasPressedThisFrame)      
            LokaalStoppen();
    }

    void LokaalStoppen()
    {
        lokaalActief = false;
        laatsteInput = 0;
        StopServerRpc();
        Release(); // prompt terug + speler weer vrij
    }

    [ServerRpc(RequireOwnership = false)]
    void InputServerRpc(int input, ServerRpcParams p = default)
    {
        if (heeftBestuurder && p.Receive.SenderClientId == bestuurderId)
            zeilInput = Mathf.Clamp(input, -1, 1);
    }

    [ServerRpc(RequireOwnership = false)]
    void StopServerRpc(ServerRpcParams p = default)
    {
        if (!heeftBestuurder || p.Receive.SenderClientId != bestuurderId) return;
        heeftBestuurder = false;
        zeilInput = 0;
    }

    // SERVER: zijl + beweging
    void ServerUpdate()
    {
        if (bewegendObject == null) return;

        // Zijl alleen aanpassen terwijl er een bestuurder in zit
        if (!ankerBeneden && heeftBestuurder)
        {
            if (zeilInput > 0)
                zijlFloat += zeilOmhoogSnelheid * Time.deltaTime;
            else if (zeilInput < 0)
                zijlFloat -= zeilOmlaagSnelheid * Time.deltaTime;

            zijlFloat = Mathf.Clamp(zijlFloat, 0f, 10f);

            int afgerond = Mathf.RoundToInt(zijlFloat);
            if (zijlStand.Value != afgerond) zijlStand.Value = afgerond; // alleen bij verandering
        }

        // Beweging draait altijd door op de huidige stand
        float doelVaart = ankerBeneden ? 0f : zijlFloat / 10f * maxVaart;
        float tempo = ankerBeneden ? ankerRemSnelheid : doelVaart > vaart ? versnelling : vertraging;
        vaart = Mathf.MoveTowards(vaart, doelVaart, tempo * Time.deltaTime);

        // 2D: alleen x en y veranderen, z blijft gelijk
        // De boot zelf draait niet: hij beweegt alleen in de richting van richtingObject
        Transform kompas = richtingObject != null ? richtingObject : bewegendObject;
        Vector2 stap = (Vector2)kompas.TransformDirection(richting) * vaart * Time.deltaTime;
        Vector3 pos = bewegendObject.position;
        bewegendObject.position = new Vector3(pos.x + stap.x, pos.y + stap.y, pos.z);
    }
}