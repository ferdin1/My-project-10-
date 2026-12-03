using UnityEngine;

public class PlayerMoney : MonoBehaviour
{
    public int money = 100;

    public bool HeeftGenoegGeld(int bedrag)
    {
        return money >= bedrag;
    }

    public void GeefGeld(int bedrag)
    {
        money += bedrag;
    }

    public bool Betaal(int bedrag)
    {
        if (money < bedrag)
            return false;

        money -= bedrag;
        return true;
    }
}