// Tweede deel van de inventory class: alles voor verkopen
public partial class inventory
{
    public bool VerkoopActief { get; private set; }
    public ItemType VerkoopType { get; private set; }

    // De shop geeft hier zijn type door
    public void StartVerkoop(ItemType type)
    {
        VerkoopType = type;
        VerkoopActief = true;
    }

    public void StopVerkoop() => VerkoopActief = false;

    public bool KanVerkopen(int slot) =>
        VerkoopActief
        && slot >= 0 && slot < items.Count
        && items[slot] != null
        && items[slot].type == VerkoopType;

    // Verkoopt 1 stuk uit dit slot
    public void Verkoop(int slot)
    {
        if (!KanVerkopen(slot)) return;

        PlayerMoney money = GetComponent<PlayerMoney>();
        if (money == null) return;

        ItemData item = items[slot];
        money.GeefGeld(item.verkoopPrijs);

        if (item.amount > 1)
        {
            item.amount--;
            NotifyChanged();
        }
        else DeleteSlot(slot); // maakt je hand alleen leeg als je dit slot vasthoudt
    }
}