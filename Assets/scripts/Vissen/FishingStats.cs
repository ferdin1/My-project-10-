using UnityEngine;

/// <summary>
/// Tijdelijke plek voor speler level en luck. Zet dit op dezelfde GameObject als inventory.
/// Heb je later een eigen player-stats script? Pas dan alleen "Level" en "Luck" in Dobber.cs aan.
/// </summary>
public class FishingStats : MonoBehaviour
{
    public int level = 1;

    [Tooltip("0 = geen invloed. 0.5 = flink meer kans op zeldzame vis.")]
    public float luck = 0f;
}