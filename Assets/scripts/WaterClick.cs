using System.Collections.Generic;
using UnityEngine;

public class WaterClick : MonoBehaviour
{
    [Header("Dobbers")]
    public List<Dobber> dobberPrefabs = new List<Dobber>();
    public int gekozenDobber = 0;

    [Header("Klik cirkel")]
    [Tooltip("Straal van de cirkel waarin je mag klikken. Als er een CircleCollider2D op dit object zit, wordt die gebruikt.")]
    public float klikRadius = 8f;

    private Camera cam;
    private int waterLayer;
    private ItemData itemData;
    private Dobber huidigeDobber;   // maar 1 tegelijk
    private CircleCollider2D cirkelCollider;

    public void SetItemData(ItemData data)
    {
        itemData = data;

        if (itemData != null)
            Debug.Log("Item ontvangen: " + itemData.itemName);

        // Als er al een dobber is, geef hem meteen de nieuwe data
        if (huidigeDobber != null)
            huidigeDobber.Init(itemData);
    }

    public void SelectDobber(int index)
    {
        if (index >= 0 && index < dobberPrefabs.Count)
            gekozenDobber = index;
    }

    void Start()
    {
        cam = Camera.main;
        cirkelCollider = GetComponent<CircleCollider2D>();
        waterLayer = LayerMask.NameToLayer("Water");

        if (waterLayer == -1)
            Debug.LogError("De layer Water bestaat niet!");
    }

    // Echte straal in wereldeenheden
    float HuidigeRadius()
    {
        if (cirkelCollider != null)
        {
            float schaal = Mathf.Max(
                Mathf.Abs(transform.lossyScale.x),
                Mathf.Abs(transform.lossyScale.y)
            );
            return cirkelCollider.radius * schaal;
        }

        return klikRadius;
    }

    // Midden van de cirkel
    Vector2 CirkelMidden()
    {
        if (cirkelCollider != null)
            return cirkelCollider.bounds.center;

        return transform.position;
    }

    bool BinnenCirkel(Vector2 punt)
    {
        return Vector2.Distance(punt, CirkelMidden()) <= HuidigeRadius();
    }

    void Update()
    {
        if (!Input.GetMouseButtonDown(0)) return;
        if (cam == null || waterLayer == -1) return;

        // Is er al een dobber? Dan alleen binnenhalen, niets nieuws plaatsen
        if (huidigeDobber != null)
        {
            DobberOpruimen();
            return;
        }

        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        RaycastHit2D[] hits = Physics2D.GetRayIntersectionAll(ray, Mathf.Infinity);

        // Zoek het object dat het dichtst bij de camera ligt
        RaycastHit2D dichtsteHit = new RaycastHit2D();
        bool ietsGeraakt = false;

        foreach (RaycastHit2D hit in hits)
        {
            if (!ietsGeraakt || hit.distance < dichtsteHit.distance)
            {
                dichtsteHit = hit;
                ietsGeraakt = true;
            }
        }

        if (!ietsGeraakt) return;

        // Moet water zijn
        if (dichtsteHit.collider.gameObject.layer != waterLayer) return;

        // En moet binnen de cirkel zijn
        if (!BinnenCirkel(dichtsteHit.point))
        {
            Debug.Log("Te ver weg, buiten de cirkel");
            return;
        }

        SpawnDobber(dichtsteHit.point);
    }

    void SpawnDobber(Vector2 positie)
    {
        if (dobberPrefabs.Count == 0)
        {
            Debug.LogWarning("Geen dobber prefabs ingesteld!");
            return;
        }

        Dobber prefab = dobberPrefabs[Mathf.Clamp(gekozenDobber, 0, dobberPrefabs.Count - 1)];

        // Child van het rondje (dit object), op de plek waar je klikt
        huidigeDobber = Instantiate(prefab, positie, Quaternion.identity, transform);
        huidigeDobber.Init(itemData);
    }

    public void DobberOpruimen()
    {
        if (huidigeDobber != null)
        {
            Destroy(huidigeDobber.gameObject);
            huidigeDobber = null;
        }
    }

    // waterChild gaat uit (je beweegt) = dobber binnenhalen
    void OnDisable()
    {
        DobberOpruimen();
    }

    // Cirkel zichtbaar in de Scene view
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Vector3 midden = transform.position;
        float radius = klikRadius;

        CircleCollider2D col = GetComponent<CircleCollider2D>();
        if (col != null)
        {
            midden = col.bounds.center;
            radius = col.radius * Mathf.Max(
                Mathf.Abs(transform.lossyScale.x),
                Mathf.Abs(transform.lossyScale.y)
            );
        }

        Gizmos.DrawWireSphere(midden, radius);
    }
}