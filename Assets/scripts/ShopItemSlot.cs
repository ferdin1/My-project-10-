using UnityEngine;
using UnityEngine.UI;

public class ShopItemSlot : MonoBehaviour
{
    [SerializeField] private Button koopButton;

    private ItemData itemData;
    private ShopLogica shopLogica;

    public void SetItem(ItemData item)
    {
        itemData = item;
    }

    public void SetShop(ShopLogica shop)
    {
        shopLogica = shop;

        koopButton.onClick.RemoveAllListeners();

        koopButton.onClick.AddListener(() =>
        {
            shopLogica.KoopItem(itemData);
        });
    }
}