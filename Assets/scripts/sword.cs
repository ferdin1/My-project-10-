using UnityEngine;

public class Sword : HeldItem
{
    public bool beweging;
    public bool dichtbijWater;
    public WaterClick waterClick;   // niet static meer (zie opmerking hieronder)
    public LayerMask waterLayer;
    public float detectRadius = 8.0f;

    public GameObject waterChild;

    [Header("Bewegingsdetectie")]
    public float bewegingsDrempel = 0.05f;
    public float wachtTijd = 0.15f;

    private Vector3 vorigePositie;
    private float stilstaanTijd;

    void Start()
    {
        vorigePositie = transform.position;

        if (waterChild != null)
            waterChild.SetActive(false);
    }

    void Update()
    {
        if (data == null) return;

        if (Input.GetMouseButtonDown(0))
            Damage();

        float snelheid = Vector3.Distance(transform.position, vorigePositie)
                         / Mathf.Max(Time.deltaTime, 0.0001f);

        beweging = snelheid > bewegingsDrempel;
        vorigePositie = transform.position;

        Collider2D hit = Physics2D.OverlapCircle(transform.position, detectRadius, waterLayer);
        dichtbijWater = hit != null;

        if (!beweging && dichtbijWater)
            stilstaanTijd += Time.deltaTime;
        else
            stilstaanTijd = 0f;

        bool moetActiefZijn = !beweging && dichtbijWater && stilstaanTijd >= wachtTijd;

        if (waterChild != null && waterChild.activeSelf != moetActiefZijn)
        {
            waterChild.SetActive(moetActiefZijn);

            if (moetActiefZijn)
                GeefDataAanWater();
        }
    }

    // Dit was de naamloze blok; nu een echte methode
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