using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Netcode;
using TMPro;
using System.Collections;

public class playerchatsystem : NetworkBehaviour
{
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private TMP_InputField inputField;

    [SerializeField] private float minMessageTime = 2f;
    [SerializeField] private float maxMessageTime = 8f;
    [SerializeField] private float secondsPerCharacter = 0.08f;

    [Header("Speler tijdens chatten")]
    [SerializeField] private SpelerBlokkade blokkeerSpeler = SpelerBlokkade.Beweging;

    public bool IsChatting { get; private set; }

    private Coroutine messageCoroutine;
    private SpelerBlokkades geblokkeerdeSpeler;

    void Start()
    {
        messageText.text = "";
        messageText.gameObject.SetActive(false);

        inputField.gameObject.SetActive(false);
    }

    void Update()
    {
        // Alleen de eigenaar mag zijn eigen chat gebruiken
        if (!IsOwner)
            return;

        // T opent de chat, maar alleen als je nog niet aan het typen bent
        if (Keyboard.current.tKey.wasPressedThisFrame &&
            !inputField.gameObject.activeSelf)
        {
            OpenChat();
        }

        // Escape sluit de chat
        if (Keyboard.current.escapeKey.wasPressedThisFrame &&
            inputField.gameObject.activeSelf)
        {
            CloseChat();
        }

        // Enter verstuurt het bericht
        if (Keyboard.current.enterKey.wasPressedThisFrame &&
            inputField.gameObject.activeSelf)
        {
            SendMessageToServer(inputField.text);
        }
    }

    void OpenChat()
    {
        // Niet typen als de inventory open is
        var speler = NetworkManager.LocalClient?.PlayerObject;
        if (speler != null)
        {
            var inv = speler.GetComponentInChildren<inventory>();
            if (inv != null && inv.inputLocked) return;
        }

        IsChatting = true;
        inputField.gameObject.SetActive(true);
        messageText.gameObject.SetActive(false);

        inputField.text = "";
        inputField.ActivateInputField();

        BlokkeerLokaleSpeler();
    }
    void CloseChat()
    {
        IsChatting = false;
        inputField.DeactivateInputField();
        inputField.gameObject.SetActive(false);

        DeblokkeerLokaleSpeler();
    }

    void BlokkeerLokaleSpeler()
    {
        if (blokkeerSpeler == SpelerBlokkade.Geen) return;

        var speler = NetworkManager.LocalClient?.PlayerObject;
        if (speler == null) return;

        geblokkeerdeSpeler = speler.GetComponentInChildren<SpelerBlokkades>();
        if (geblokkeerdeSpeler != null)
            geblokkeerdeSpeler.Blokkeer(this, blokkeerSpeler);
    }

    void DeblokkeerLokaleSpeler()
    {
        if (geblokkeerdeSpeler != null)
            geblokkeerdeSpeler.Deblokkeer(this);

        geblokkeerdeSpeler = null;
    }

    public override void OnNetworkDespawn()
    {
        DeblokkeerLokaleSpeler();
        base.OnNetworkDespawn();
    }

    void SendMessageToServer(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            CloseChat();
            return;
        }

        // Server krijgt het bericht
        SendMessageServerRpc(message);

        CloseChat();
    }

    [ServerRpc]
    void SendMessageServerRpc(string message)
    {
        // Server controleert de maximale lengte
        if (message.Length > 100)
        {
            message = message.Substring(0, 100);
        }

        ShowMessageClientRpc(message);
    }

    [ClientRpc]
    void ShowMessageClientRpc(string message)
    {
        messageText.text = message;
        messageText.gameObject.SetActive(true);

        if (messageCoroutine != null)
        {
            StopCoroutine(messageCoroutine);
        }

        messageCoroutine = StartCoroutine(HideMessageAfterTime(message));
    }

    IEnumerator HideMessageAfterTime(string message)
    {
        float displayTime = message.Length * secondsPerCharacter;

        displayTime = Mathf.Clamp(
            displayTime,
            minMessageTime,
            maxMessageTime
        );

        yield return new WaitForSeconds(displayTime);

        messageText.gameObject.SetActive(false);

        messageCoroutine = null;
    }
}