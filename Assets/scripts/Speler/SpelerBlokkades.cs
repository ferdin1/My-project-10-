using System;
using System.Collections.Generic;
using UnityEngine;

// Alles wat een interactable van de speler kan blokkeren.
// In de Inspector verschijnt dit als een dropdown waar je meerdere dingen kunt aanvinken.
// Nieuwe dingen toevoegen? Gewoon een regel erbij met de volgende macht van 2.
[Flags]
public enum SpelerBlokkade
{
    Geen     = 0,
    Beweging = 1 << 0,
    Chat     = 1 << 1,
    // Springen  = 1 << 2,
    // Inventory = 1 << 3,
}

// Zet dit op de speler-prefab (PlayerMovement voegt het anders zelf toe).
// Elke bron (bv. een Zijl of Shop) meldt zijn eigen blokkades aan en af,
// zodat twee interactables elkaar niet per ongeluk opheffen.
public class SpelerBlokkades : MonoBehaviour
{
    readonly Dictionary<object, SpelerBlokkade> bronnen = new Dictionary<object, SpelerBlokkade>();
    SpelerBlokkade actief = SpelerBlokkade.Geen;

    public bool IsGeblokkeerd(SpelerBlokkade blokkade) => (actief & blokkade) != 0;

    public void Blokkeer(object bron, SpelerBlokkade blokkade)
    {
        if (blokkade == SpelerBlokkade.Geen) bronnen.Remove(bron);
        else bronnen[bron] = blokkade;
        Herbereken();
    }

    public void Deblokkeer(object bron)
    {
        if (bronnen.Remove(bron)) Herbereken();
    }

    void Herbereken()
    {
        actief = SpelerBlokkade.Geen;
        foreach (var b in bronnen.Values) actief |= b;
    }
}