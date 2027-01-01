using UnityEngine;

public class Sword : HeldItem
{
    public bool beweging;
    public bool dichtbijWater;
    public WaterClick waterClick;
    public LayerMask waterLayer;
    public float detectRadius = 8.0f;

    public GameObject waterChild;

    [Header("Bewegingsdetectie")]
    public float wachtTijd = 0.15f;

    private PlayerMovement movement;
    private float stilstaanTijd;

    void Start()
    {
        if (waterChild != null)
            waterChild.SetActive(false);
    }

    void Update()
    {
        if (data == null) return;

        if (Input.GetMouseButtonDown(0))
            Damage();

        // Pas hier zoeken, voor als het zwaard later aan de speler wordt gehangen
        if (movement == null || !transform.IsChildOf(movement.transform))
            movement = GetComponentInParent<PlayerMovement>();

        beweging = movement != null && movement.DruktOpBewegen;

        Collider2D hit = Physics2D.OverlapCircle(transform.position, detectRadius, waterLayer);
        dichtbijWater = hit != null;

        bool kanActiveren = movement != null && !beweging && dichtbijWater;

        if (kanActiveren)
            stilstaanTijd += Time.deltaTime;
        else
            stilstaanTijd = 0f;

        bool moetActiefZijn = kanActiveren && stilstaanTijd >= wachtTijd;

        if (waterChild != null && waterChild.activeSelf != moetActiefZijn)
        {
            waterChild.SetActive(moetActiefZijn);

            if (moetActiefZijn)
                GeefDataAanWater();
        }
    }

    void GeefDataAanWater()
    {
        if (waterClick != null)
            waterClick.SetItemData(data);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, detectRadius);
    }
}