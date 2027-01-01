using UnityEngine;

[CreateAssetMenu(fileName = "NewItemData", menuName = "Inventory/Item Data")]
public class ItemData : ScriptableObject
{
    [Header("Basis Informatie")]
    [Tooltip("Unieke code voor dit item, bijv. 'iron_sword' of 'wood_block'.")]
    public int id;

    [Tooltip("De naam die in de UI getoond wordt.")]
    public string itemName;

    [TextArea]
    public string description;

    [Tooltip("Bepaalt in welke shop je dit kunt verkopen.")]
    public ItemType type = ItemType.Overig;

    [Header("Visuele Weergave")]
    [Tooltip("Het 2D icoontje voor in de UI.")]
    public Sprite icon;

    [Tooltip("Optionele sprite voor als je geen prefab gebruikt.")]
    public Sprite holdItem;

    [Header("Eigenschappen")]
    [Tooltip("Maximale duurzaamheid. 0 betekent dat het item niet stuk kan.")]
    public int maxDurability = 0;
    public int durability = 100;
    [Tooltip("Mag dit item gestapeld worden in 1 slot?")]
    public bool stackable = false;

    [Tooltip("Maximale aantal per slot als het stackable is.")]
    public int maxStack = 1;
    public int amount = 1; // standaardwaarde, pas aan in de Inspector of per item

    [Tooltip("Hét fysieke GameObject (prefab) met jouw eigen logica-script (zoals SwordItem, BuildingItem). Wordt in de speler gespawnd!")]
    public GameObject itemPrefab;

    [Header("Plaatsen")]
    public bool plaatsbaar = false;
    [Tooltip("Netwerk-prefab dat op het slot komt: NetworkObject + PlacedItem + je chest-script. Moet in de NetworkPrefabs-lijst staan.")]
    public GameObject geplaatstPrefab;

    [Header("Vishengel")]
    public float hengelLengte = 2f;
    public float werpAfstand = 5f;
    public float hengelSterkte = 10f;

    [Header("Visaas")]
    public int aasSoort = 0;
    public float aasEffectiviteit = 1f;

    [Header("Vis")]
    public int visSoort = 0;
    public float minimumGewicht = 0.1f;
    public float maximumGewicht = 5f;
    public int visZeldzaamheid = 0;
    public int verkoopPrijs = 10;
}