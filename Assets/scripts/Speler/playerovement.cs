using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Netcode;

public class PlayerMovement : NetworkBehaviour
{
    [SerializeField] private playerchatsystem chatSystem;
    [SerializeField] private SpelerBlokkades blokkades;

    public float speed = 5f;

    private Rigidbody2D rb;
    private Vector2 input;

    // Waar zolang er een bewegingstoets wordt ingedrukt
    public bool DruktOpBewegen => input != Vector2.zero;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        if (blokkades == null)
        {
            blokkades = GetComponent<SpelerBlokkades>();
            if (blokkades == null) blokkades = gameObject.AddComponent<SpelerBlokkades>();
        }

        if (chatSystem == null)
        {
            chatSystem = GetComponent<playerchatsystem>();
            if (chatSystem == null)
            {
                chatSystem = Object.FindFirstObjectByType<playerchatsystem>();
            }
        }
    }

    private void Update()
    {
        // Alleen de owner mag dit object besturen.
        // Anders zou elke client input lezen en versturen voor ALLE spelers.
        if (!IsOwner) return;

        bool geblokkeerd =
            (blokkades != null && blokkades.IsGeblokkeerd(SpelerBlokkade.Beweging)) ||
            (chatSystem != null && chatSystem.IsChatting);

        if (geblokkeerd)
        {
            // Input op nul zetten, anders blijft de speler doorlopen
            // met de laatste richting (FixedUpdate gebruikt 'input').
            input = Vector2.zero;
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        float x = 0f;
        float y = 0f;

        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) x += 1f;
        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)  x -= 1f;
        if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)    y += 1f;
        if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)  y -= 1f;

        input = new Vector2(x, y);
        if (input.sqrMagnitude > 1f)
            input.Normalize();
    }

    private void FixedUpdate()
    {
        if (!IsOwner) return;
        if (rb == null) return;

        rb.linearVelocity = input * speed;
    }

    public override void OnNetworkSpawn()
    {
        if (!IsOwner)
        {
            Camera playerCamera = GetComponentInChildren<Camera>();
            if (playerCamera != null)
            {
                playerCamera.gameObject.SetActive(false);
            }
        }
    }
}