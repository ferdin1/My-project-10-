using UnityEngine;
using Unity.Netcode;

public class ShopLogica : Interactable
{
    [Header("Shop UI")]
    [SerializeField] private GameObject shopCanvas;
    [SerializeField] private VisshopDataBase shopDataBase;
    [SerializeField] private GameObject shopItemPrefab;
    [SerializeField] private Transform shopContent;

    [Header("Verkopen")]
    [SerializeField] private ItemType verkoopType = ItemType.Vis;

    private PlayerMoney lokaleMoney;
    private inventory lokaleInventory;
    private InventoryUI lokaleInventoryui;

    public bool ShopOpen { get; private set; }

    private int geopendOpFrame;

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
            OnButtonClick();
        }
        else
        {
            OpenShop();
        }
    }

    // Wordt aangeroepen als de speler na een interactie uit de radius loopt
    public override void OnInteractLeave(GameObject interactor)
    {
        if (!ShopOpen) return;
        OnButtonClick();
    }

    // LateUpdate draait na alle Update()s, dus ook na InventoryUI
    void LateUpdate()
    {
        if (ShopOpen &&
            Time.frameCount > geopendOpFrame &&
            Input.GetKeyDown(KeyCode.E))
        {
            OnButtonClick();
        }
    }

    public void OpenShop()
    {
        geopendOpFrame = Time.frameCount;

        ShopOpen = true;

        shopCanvas.SetActive(true);

        lokaleInventoryui.SetOpen(true, true);

        lokaleInventory.StartVerkoop(verkoopType);

        BlokkeerLokaleSpeler();

        VulShop();
    }

    // Sluit shop én inventory (kruisje, E en weglopen)
    public void OnButtonClick()
    {
        ShopOpen = false;

        if (lokaleInventory != null)
        {
            lokaleInventory.StopVerkoop();
        }

        shopCanvas.SetActive(false);

        if (lokaleInventoryui != null)
        {
            lokaleInventoryui.SetOpen(false, false);
        }

        Release(); // prompt terug + blokkades uit
    }

    // Koop logica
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