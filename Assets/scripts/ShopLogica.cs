
using UnityEngine;
using Unity.Netcode;

public class ShopLogica : Interactable
{
    [Header("Shop UI")]
    [SerializeField] private GameObject shopCanvas;
    [SerializeField] private VisshopDataBase shopDataBase;
    [SerializeField] private GameObject shopItemPrefab;
    [SerializeField] private Transform shopContent;

    private PlayerMoney lokaleMoney;
    private inventory lokaleInventory;
    private InventoryUI lokaleInventoryui;

    public bool ShopOpen { get; private set; }

    public override void Interact(GameObject interactor)
    {
        ulong clientId = interactor
            .GetComponent<NetworkObject>().OwnerClientId;

        var sendTo = new ClientRpcParams
        {
            Send = new ClientRpcSendParams
            {
                TargetClientIds = new ulong[] { clientId }
            }
        };

        ToggleShopClientRpc(sendTo);
    }

    [ClientRpc]
    void ToggleShopClientRpc(ClientRpcParams clientRpcParams = default)
    {
        GameObject lokaleSpeler =
            NetworkManager.Singleton.SpawnManager
            .GetLocalPlayerObject().gameObject;

        lokaleInventory = lokaleSpeler.GetComponent<inventory>();
        lokaleMoney = lokaleSpeler.GetComponent<PlayerMoney>();

        lokaleInventoryui =
            lokaleSpeler.GetComponentInChildren<InventoryUI>();

        if (lokaleInventory == null || lokaleInventoryui == null)
        {
            Debug.LogError("Inventory of InventoryUI niet gevonden!");
            return;
        }

        if (ShopOpen)
        {
            SluitShopMetE();
        }
        else
        {
            OpenShop();
        }
    }

    // E sluit ALLEEN de shop.
    // InventoryUI sluit zichzelf via zijn eigen Update().
    void Update()
    {
        if (ShopOpen && Input.GetKeyDown(KeyCode.E))
        {
            SluitShopMetE();
        }
    }

    public void OpenShop()
    {
        ShopOpen = true;

        shopCanvas.SetActive(true);

        lokaleInventoryui.SetOpen(true, true);

        VulShop();
    }

    // Alleen shop sluiten, inventory niet aanraken.
    public void SluitShopMetE()
    {
        ShopOpen = false;

        shopCanvas.SetActive(false);
    }

    // Kruisje sluit zowel shop als inventory.
    public void OnButtonClick()
    {
        ShopOpen = false;

        shopCanvas.SetActive(false);

        if (lokaleInventoryui != null)
        {
            lokaleInventoryui.SetOpen(false, false);
        }
    }

    public void KoopItem(ItemData itemData)
    {
        if (itemData == null)
        {
            Debug.Log("Geen item geselecteerd!");
            return;
        }

        if (lokaleInventory == null || lokaleMoney == null)
        {
            Debug.LogError("Inventory of Money niet gevonden!");
            return;
        }

        if (lokaleMoney.money < itemData.verkoopPrijs)
        {
            Debug.Log("Niet genoeg geld!");
            return;
        }

        ItemData gekochtItem =
            lokaleInventory.sendtoinventory(itemData);

        if (gekochtItem == null)
        {
            Debug.Log("Inventory is vol!");
            return;
        }

        bool betaald =
            lokaleMoney.Betaal(itemData.verkoopPrijs);

        if (!betaald)
        {
            Debug.LogError("Betaling mislukt!");
            return;
        }

        Debug.Log("Je hebt " + itemData.name + " gekocht!");
    }

    void VulShop()
    {
        foreach (Transform child in shopContent)
        {
            Destroy(child.gameObject);
        }

        foreach (VisshopItem shopItem in shopDataBase.items)
        {
            ItemData itemData = shopItem.item;

            if (itemData == null)
                continue;

            GameObject vakje = Instantiate(
                shopItemPrefab,
                shopContent
            );

            ShopItemSlot slot =
                vakje.GetComponent<ShopItemSlot>();

            slot.SetItem(itemData);
            slot.SetShop(this);
        }
    }
}
