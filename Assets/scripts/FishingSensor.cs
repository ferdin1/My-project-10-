using UnityEngine;

public class FishingSensor : MonoBehaviour
{
    public bool raaktWater { get; private set; }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Water"))
            raaktWater = true;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Water"))
            raaktWater = false;
    }

    private void OnDisable()
    {
        raaktWater = false;
    }
}