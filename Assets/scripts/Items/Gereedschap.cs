using UnityEngine;
using Unity.Netcode;

public class Gereedschap : HeldItem
{
    [Header("Gereedschap")]
    public ToolType type = ToolType.Axe;
    public int level = 1;              // 1 = hout, 2 = steen, 3 = ijzer

    [Header("Hakken")]
    public KeyCode slaKnop = KeyCode.Mouse0;
    public float schade = 25f;
    public float bereik = 2f;          // afstand vanaf de speler
    public float cooldown = 0.5f;      // tijd tussen twee slagen
    public LayerMask sloopbaarLayer;

    private NetworkObject spelerObject;
    private float volgendeSlag;

    void Update()
    {
        if (data == null) return;

        // Pas hier zoeken, voor als de bijl later aan de speler wordt gehangen
        if (spelerObject == null || !transform.IsChildOf(spelerObject.transform))
            spelerObject = GetComponentInParent<NetworkObject>();

        // Alleen jouw eigen speler reageert op jouw muis
        if (spelerObject == null || !spelerObject.IsOwner) return;

        if (Input.GetKeyDown(slaKnop) && Time.time >= volgendeSlag)
        {
            volgendeSlag = Time.time + cooldown;
            Hak();
        }
    }

    void Hak()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        Vector2 muisPositie = cam.ScreenToWorldPoint(Input.mousePosition);
        Vector2 spelerPositie = spelerObject.transform.position;

        foreach (Collider2D hit in Physics2D.OverlapPointAll(muisPositie, sloopbaarLayer))
        {
            Sloopbaar doel = hit.GetComponentInParent<Sloopbaar>();
            if (doel == null) continue;

            // Te ver weg
            if (Vector2.Distance(spelerPositie, hit.ClosestPoint(spelerPositie)) > bereik) continue;

            // Verkeerd gereedschap: geen schade en geen slijtage
            if (!doel.KanSlopen(type, level)) continue;

            doel.NeemSchadeRpc(schade, type, level);
            Damage();   // slijtage, als laatste want het item kan hierdoor breken
            return; // maar een object per slag
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, bereik);
    }
}