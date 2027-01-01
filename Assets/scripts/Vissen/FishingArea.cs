using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Zet dit op een GameObject met een Collider over het water (Is Trigger aan).
/// Werkt met 3D en 2D colliders.
/// </summary>
public class FishingArea : MonoBehaviour
{
    [Tooltip("Hoger = vissen bijten sneller in dit gebied.")]
    public float bijtMultiplier = 1f;

    [Header("Aas")]
    [Tooltip("Aassoorten (aasSoort) die hier goed werken. Leeg = elk aas werkt gewoon.")]
    public List<int> goedeAasSoorten = new List<int>();

    [Tooltip("Aaseffectiviteit wordt hiermee vermenigvuldigd als het aas past.")]
    public float matchMultiplier = 1.5f;

    [Tooltip("Kans (0-1) dat aas dat NIET past toch een beetje werkt.")]
    [Range(0f, 1f)] public float mismatchWerkKans = 0.3f;

    [Tooltip("Multiplier als niet-passend aas toch werkt.")]
    public float mismatchMultiplier = 0.5f;

    /// <summary>
    /// Geeft een multiplier voor de aaseffectiviteit:
    /// - past het aas: matchMultiplier (bijv. 1.5)
    /// - past niet: soms mismatchMultiplier (bijv. 0.5), soms 0 (werkt niet)
    /// Luck verhoogt de kans dat niet-passend aas toch werkt.
    /// </summary>
    public float GetBaitFactor(int aasSoort, float luck)
    {
        // Geen voorkeur ingesteld: alles werkt
        if (goedeAasSoorten.Count == 0) return 1f;

        // Aas past bij dit gebied
        if (goedeAasSoorten.Contains(aasSoort)) return matchMultiplier;

        // Aas past niet: gooi een dobbelsteen
        float kans = Mathf.Clamp01(mismatchWerkKans + luck * 0.1f);
        return Random.value < kans ? mismatchMultiplier : 0f;
    }
}