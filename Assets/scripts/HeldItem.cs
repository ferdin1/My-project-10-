using UnityEngine;

public class HeldItem : MonoBehaviour
{
    // Dezelfde instance als in de inventory (geen kopie)
    public ItemData data { get; private set; }

    private bool broken;

    public void Init(ItemData itemData)
    {
        data = itemData;
        broken = false;
        OnInit();
        
        
    }

    // Specifieke items kunnen dit overschrijven (bijv. een fakkel die licht aanzet)
    protected virtual void OnInit() { }

    public void Damage(int amount = 1)
    {
        // Niet meer slaan als het al kapot is of nog niet geïnitialiseerd
        if (broken || data == null) return;

        data.maxDurability -= amount;
        Debug.Log("Durability: " + data.maxDurability);

        if (data.maxDurability <= 0)
        {
            broken = true;
            Break();
        }
    }

    protected virtual void Break()
    {
        // Speler met inventory staat boven de spawnPoint in de Hierarchy
        inventory inv = GetComponentInParent<inventory>();
        if (inv != null)
            inv.RemoveItem(data);
    }
}