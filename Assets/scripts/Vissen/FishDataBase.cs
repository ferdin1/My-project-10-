using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Zet dit script op een leeg GameObject in je scene.
/// Sleep al je vissen erin: dat zijn gewone ItemData assets (met visSoort,
/// visZeldzaamheid, minimumGewicht, enz. ingevuld). Er is niks speciaals aan.
/// </summary>
public class FishDatabase : MonoBehaviour
{
    // Alle vissen die gevangen kunnen worden
    public List<ItemData> vissen = new List<ItemData>();

    /// <summary>
    /// Kiest willekeurig een vis uit de lijst en geeft de ItemData (template) terug.
    /// - Zeldzame vissen hebben minder kans.
    /// - Goed aas en luck vergroten de kans op zeldzame vis.
    /// - Past aasSoort bij visSoort, dan is de kans x3.
    /// </summary>
    public ItemData RollFish(float aasEffectiviteit, int aasSoort, float luck)
    {
        // Stap 1: bereken per vis hoe groot zijn kans is
        float totaal = 0f;
        float[] kansen = new float[vissen.Count];

        for (int i = 0; i < vissen.Count; i++)
        {
            ItemData vis = vissen[i];
            if (vis == null) continue;

            // Basiskans: elke zeldzaamheidsstap halveert de kans
            float kans = Mathf.Pow(0.5f, vis.visZeldzaamheid);

            // Goed aas en luck maken zeldzame vis weer wat waarschijnlijker
            kans *= 1f + (aasEffectiviteit * 0.5f + luck) * vis.visZeldzaamheid;

            // Aas dat bij deze vis past (0 = geen soort, dus telt niet)
            if (aasSoort != 0 && aasSoort == vis.visSoort) kans *= 3f;

            kansen[i] = kans;
            totaal += kans;
        }

        if (totaal <= 0f) return null; // lege lijst

        // Stap 2: trek een willekeurig getal en kijk welke vis erbij hoort
        float worp = Random.value * totaal;

        for (int i = 0; i < vissen.Count; i++)
        {
            if (kansen[i] <= 0f) continue;

            worp -= kansen[i];
            if (worp <= 0f) return vissen[i];
        }

        // Vangnet (afrondingsfout): geef de laatste geldige vis
        for (int i = vissen.Count - 1; i >= 0; i--)
            if (kansen[i] > 0f) return vissen[i];

        return null;
    }
}