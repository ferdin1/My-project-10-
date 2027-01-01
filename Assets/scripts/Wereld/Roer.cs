using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

// Roer: A = naar links, D = naar rechts, F = eruit.
// Het roer slaat eerst snel uit en vertraagt dan, en komt langzaam terug naar het midden.
// De boot draait sneller naarmate hij harder vaart (leest de vaart uit de Zijl).
public class Roer : Interactable
{
    [Header("Koppeling")]
    [SerializeField] Zijl zijl;                    // voor de vaart (leeg = zoekt in bewegendObject)
    [SerializeField] Transform bewegendObject;     // de boot (leeg = transform.parent), draait zelf NIET
    [SerializeField] Transform draaiObject;        // dit ene object draait (leeg = RichtingObject van de Zijl)

    [Header("Roer")]
    [SerializeField] float maxDraaisnelheid = 30f; // graden per seconde bij vol roer en volle vaart
    [SerializeField] float uitslagSnelheid = 4f;   // hoog = roer slaat snel uit (begint snel, vertraagt)
    [SerializeField] float terugSnelheid = 1.2f;   // laag = roer komt langzaam terug naar midden
    [SerializeField, Range(0f, 1f)] float ankerDraaiFactor = 0.15f;

    // Roerstand -10 (links) t/m 10 (rechts), handig voor animatie van het roer
    public NetworkVariable<int> roerStand = new NetworkVariable<int>(0);

    // Alleen server
    float roerFloat;      // -1 .. 1
    int stuurInput;       // -1, 0, 1
    bool heeftBestuurder;
    ulong bestuurderId;

    // Alleen client
    bool lokaalActief;
    int laatsteInput;

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (bewegendObject == null) bewegendObject = transform.parent;
        if (bewegendObject == null) Debug.LogWarning("Roer: geen bewegendObject (geen parent)!");

        if (zijl == null && bewegendObject != null)
            zijl = bewegendObject.GetComponentInChildren<Zijl>();
        if (zijl == null) Debug.LogWarning("Roer: geen Zijl gevonden, boot draait niet!");

        if (draaiObject == null && zijl != null) draaiObject = zijl.RichtingObject;
        if (draaiObject == null) Debug.LogWarning("Roer: geen draaiObject ingesteld, er draait niets!");

        // De boot mag geen child van (of hetzelfde als) het draaiObject zijn, anders draait hij mee
        if (draaiObject != null && bewegendObject != null && bewegendObject.IsChildOf(draaiObject))
            Debug.LogWarning("Roer: de boot (bewegendObject) is of zit in het draaiObject, dus de boot draait mee! Zet de boot er los van.");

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
            stuurInput = 0;
        }
    }

    // SERVER: speler interactt
    public override void Interact(GameObject interactor)
    {
        var netObj = interactor.GetComponentInParent<NetworkObject>();
        if (netObj == null) return;
        ulong id = netObj.OwnerClientId;

        if (heeftBestuurder && bestuurderId != id) return; // al in gebruik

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
        lokaalActief = true;
        BlokkeerLokaleSpeler(); // zet 'Beweging' uit zodat A/D de speler niet laat lopen
    }

    // Speler loopt weg na interactie
    public override void OnInteractLeave(GameObject interactor)
    {
        if (lokaalActief) LokaalStoppen();
    }

    void Update()
    {
        if (IsServer) ServerUpdate();
        if (lokaalActief) LokaleInput();
    }

    // CLIENT: A/D vasthouden, F om eruit te gaan
    void LokaleInput()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        int input = 0;
        if (keyboard.dKey.isPressed) input += 1;
        if (keyboard.aKey.isPressed) input -= 1;

        if (input != laatsteInput)
        {
            laatsteInput = input;
            InputServerRpc(input);
        }

        if (keyboard.fKey.wasPressedThisFrame)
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
            stuurInput = Mathf.Clamp(input, -1, 1);
    }

    [ServerRpc(RequireOwnership = false)]
    void StopServerRpc(ServerRpcParams p = default)
    {
        if (!heeftBestuurder || p.Receive.SenderClientId != bestuurderId) return;
        heeftBestuurder = false;
        stuurInput = 0;
    }

    // SERVER: roer + draaien
    void ServerUpdate()
    {
        if (bewegendObject == null) return;

        // Roer naar de gewenste stand: snel uitslaan, langzaam terugkomen.
        // Exponentieel gladstrijken = eerst snel, dan vertragend, onafhankelijk van framerate.
        float doel = stuurInput;
        float tempo = stuurInput == 0 ? terugSnelheid : uitslagSnelheid;
        roerFloat = Mathf.Lerp(roerFloat, doel, 1f - Mathf.Exp(-tempo * Time.deltaTime));
        if (stuurInput == 0 && Mathf.Abs(roerFloat) < 0.001f) roerFloat = 0f;

        int afgerond = Mathf.RoundToInt(roerFloat * 10f);
        if (roerStand.Value != afgerond) roerStand.Value = afgerond; // alleen bij verandering

        // Draaien: sneller naarmate de boot sneller vaart. Stilstaand = niet draaien.
        float snelheidsFactor = 0f;
        if (zijl != null && zijl.AnkerBeneden)
            snelheidsFactor = ankerDraaiFactor;
        else if (zijl != null && zijl.MaxVaart > 0f)
            snelheidsFactor = Mathf.Clamp01(Mathf.Abs(zijl.Vaart) / zijl.MaxVaart);

        // D (rechts) = met de klok mee = negatieve Z-rotatie in 2D
        float hoek = roerFloat * maxDraaisnelheid * snelheidsFactor * Time.deltaTime;
        if (draaiObject != null) draaiObject.Rotate(0f, 0f, -hoek);
    }
}