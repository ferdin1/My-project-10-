using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class VisshopItem
{
    public ItemData item;

    public int requiredFishingLevel;

    public List<int> requiredMissions = new List<int>();
}

public class VisshopDataBase : MonoBehaviour
{
    public List<VisshopItem> items = new List<VisshopItem>();
}