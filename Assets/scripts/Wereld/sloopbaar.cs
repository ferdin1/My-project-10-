using System.Collections;
using UnityEngine;
using Unity.Netcode;

public enum ToolType { Axe, Pickaxe }

public class Sloopbaar : NetworkBehaviour
{
    [Header("Standaard waarden")]
    public float maxHealth = 100f;
    public GameObject dropPrefab;   // optioneel: wat er valt als het kapot gaat

    [Header("Benodigd gereedschap")]
    public ToolType benodigdType = ToolType.Axe;
    public int minimumLevel = 1;    // 1 = hout, 2 = steen, 3 = ijzer

    [Header("Schudden bij schade")]
    public float schudSterkte = 0.1f;
    public float schudDuur = 0.15f;

    private Vector3 startSchaal;
    private Coroutine schudden;

    public NetworkVariable<float> health = new NetworkVariable<float>();

    public override void OnNetworkSpawn()
    {
        if (IsServer)
            health.Value = maxHealth;

        startSchaal = transform.localScale;

        health.OnValueChanged += BijHealthVerandering;
    }

    public override void OnNetworkDespawn()
    {
        health.OnValueChanged -= BijHealthVerandering;
    }

    // Draait op elke client, dus iedereen ziet het schudden
    private void BijHealthVerandering(float oud, float nieuw)
    {
        if (nieuw >= oud) return;

        if (schudden != null) StopCoroutine(schudden);
        schudden = StartCoroutine(Schud());
    }

    private IEnumerator Schud()
    {
        for (float t = 0f; t < schudDuur; t += Time.deltaTime)
        {
            float kracht = schudSterkte * (1f - t / schudDuur);   // dooft langzaam uit
            float golf = Mathf.Sin(t / schudDuur * Mathf.PI * 3f) * kracht;
            // breder en platter, en weer terug: de positie blijft gelijk
            transform.localScale = Vector3.Scale(startSchaal, new Vector3(1f + golf, 1f - golf, 1f));
            yield return null;   // wacht een frame
        }

        transform.localScale = startSchaal;
    }

    public bool KanSlopen(ToolType type, int level) =>
        type == benodigdType && level >= minimumLevel;

    // Elke client mag dit aanroepen, de server voert het uit
    [Rpc(SendTo.Server)]
    public void NeemSchadeRpc(float schade, ToolType type, int level)
    {
        if (!IsSpawned || schade <= 0f || health.Value <= 0f) return;

        // Verkeerd of te zwak gereedschap doet niks
        if (!KanSlopen(type, level)) return;

        health.Value = Mathf.Max(health.Value - schade, 0f);

        if (health.Value <= 0f)
            Sloop();
    }

    private void Sloop()
    {
        if (dropPrefab != null)
        {
            GameObject drop = Instantiate(dropPrefab, transform.position, Quaternion.identity);
            drop.GetComponent<NetworkObject>().Spawn();
        }

        NetworkObject.Despawn();
    }
}