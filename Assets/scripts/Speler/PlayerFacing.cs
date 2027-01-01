using Unity.Netcode;
using UnityEngine;

public class PlayerFacing : NetworkBehaviour
{
    public Vector2 Direction { get; private set; } = Vector2.down;

    void Update()
    {
        if (!IsOwner) return;

        var i = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        if (i == Vector2.zero) return;

        // Vastzetten op 4 richtingen
        Direction = Mathf.Abs(i.x) >= Mathf.Abs(i.y)
            ? new Vector2(Mathf.Sign(i.x), 0)
            : new Vector2(0, Mathf.Sign(i.y));
    }
}