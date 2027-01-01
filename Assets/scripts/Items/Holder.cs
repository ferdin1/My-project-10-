using UnityEngine;

public class Holder : MonoBehaviour
{
    public Transform spawnPoint;

    private GameObject currentObject;

    public void SetItem(ItemData item)
    {
        Clear(); // altijd eerst de hand leegmaken

        if (item == null || item.itemPrefab == null)
            return;

        currentObject = Instantiate(item.itemPrefab, spawnPoint);
        currentObject.transform.localPosition = Vector3.zero;
        currentObject.transform.localRotation = Quaternion.identity;
        // localScale blijft de scale van de prefab

        foreach (HeldItem held in currentObject.GetComponentsInChildren<HeldItem>(true))
            held.Init(item);
    }

    public void Clear()
    {
        if (currentObject != null)
        {
            Destroy(currentObject);
            currentObject = null;
        }
    }
}