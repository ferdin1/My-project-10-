using UnityEngine;
using UnityEngine.UI;

// Zet dit op een object dat ALTIJD aan staat. Het paneel maak je zelf.
public class VerkoopTooltip : MonoBehaviour
{
    public static VerkoopTooltip Instance { get; private set; }

    [SerializeField] private RectTransform paneel;
    [SerializeField] private Text prijsText;
    [SerializeField] private Vector2 offset = new Vector2(15, -15);

    private inventory inv;
    private int slot = -1;

    void Awake()
    {
        Instance = this;

        // Het blokje mag de muis niet blokkeren, anders gaat het knipperen
        CanvasGroup group = paneel.GetComponent<CanvasGroup>();
        if (group == null) group = paneel.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;

        paneel.gameObject.SetActive(false);
    }

    public void Toon(inventory nieuweInv, int nieuwSlot)
    {
        inv = nieuweInv;
        slot = nieuwSlot;
    }

    public void Verberg(int oudSlot)
    {
        if (slot != oudSlot) return;
        slot = -1;
        paneel.gameObject.SetActive(false);
    }

    // Checkt elke frame, dus het klopt ook na verkopen, slepen of shop sluiten
    void LateUpdate()
    {
        bool zichtbaar = inv != null && inv.KanVerkopen(slot);
        paneel.gameObject.SetActive(zichtbaar);
        if (!zichtbaar) return;

        prijsText.text = "Verkoop: " + inv.items[slot].verkoopPrijs;
        paneel.position = (Vector2)Input.mousePosition + offset;
    }
}