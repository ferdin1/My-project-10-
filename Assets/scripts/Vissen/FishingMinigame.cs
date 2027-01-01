using System;
using UnityEngine;

/// <summary>
/// Alle getallen van de minigame op een rij. Staat in de Inspector van de Dobber,
/// dus je kunt het live aanpassen zonder code.
/// </summary>
[Serializable]
public class MinigameInstellingen
{
    [Header("Hoe sterk is de vis?")]
    [Tooltip("Per zeldzaamheidsstap wordt de vis zoveel sterker.")]
    public float rarityInvloed = 0.5f;
    [Tooltip("Per kilo wordt de vis zoveel sterker.")]
    public float gewichtInvloed = 0.1f;

    [Header("Vis beweging")]
    [Tooltip("Basissnelheid van de vis.")]
    public float visSnelheidBasis = 0.25f;
    [Tooltip("Extra snelheid per punt moeilijkheid.")]
    public float visSnelheidPerMoeilijkheid = 0.12f;

    [Header("Voortgang")]
    [Tooltip("Begin voortgang (0 tot 1). Bij 0 ben je verloren, bij 1 gewonnen.")]
    public float startVoortgang = 0.3f;
    [Tooltip("Voortgang per seconde als de vis in de balk zit.")]
    public float winstPerSeconde = 0.3f;
    [Tooltip("Hoeveel langer een moeilijkere vis duurt. 0 = even lang, 0,5 = bij moeilijkheid 3 twee keer zo lang, 1 = drie keer zo lang.")]
    public float duurInvloed = 0.5f;
    [Tooltip("Voortgang verlies per seconde, per punt moeilijkheid, als de vis buiten de balk zit.")]
    public float verliesPerMoeilijkheid = 0.1f;

    [Header("Balk")]
    [Tooltip("Hoe hard de balk omhoog gaat als je de toets ingedrukt houdt.")]
    public float balkOmhoogKracht = 2.5f;
    [Tooltip("Hoe hard de balk zakt als je loslaat.")]
    public float zwaartekracht = 2f;
}

/// <summary>
/// Minigame: houd de toets ingedrukt om de groene balk omhoog te laten gaan, laat los om te zakken.
/// Houd de vis (rood) in de balk om de gele voortgangsbalk te vullen.
/// Vol = gevangen, leeg = ontsnapt.
///
/// Wordt automatisch door de Dobber aangemaakt, je hoeft zelf niks in te stellen.
/// Het tekenen gebeurt met OnGUI (simpel). Later kun je dit vervangen door een eigen UI.
/// </summary>
public class FishingMinigame : MonoBehaviour
{
    Action<bool> onFinished; // wordt aangeroepen met true (gevangen) of false (ontsnapt)
    KeyCode key;
    string fishName;

    // Instellingen die uit de vis en de hengel komen
    float difficulty;   // 1 = normaal, hoger = lastiger
    float barSize;      // hoogte van de groene balk (0 tot 1)
    float fishSpeed;    // hoe snel de vis beweegt
    float drain;        // voortgang die je per seconde verliest als de vis buiten de balk zit
    float gain;         // voortgang die je per seconde wint als de vis in de balk zit

    // Posities op de balk: 0 = onderkant, 1 = bovenkant
    float fishPos = 0.5f, fishTarget = 0.5f, targetTimer;
    float barPos = 0.5f, barVel;
    float progress;
    MinigameInstellingen cfg;

    public void Begin(ItemData fish, float weight, float rodPower, KeyCode holdKey, Action<bool> finished, MinigameInstellingen instellingen = null)
    {
        cfg = instellingen ?? new MinigameInstellingen();
        progress = cfg.startVoortgang;
        onFinished = finished;
        key = holdKey;
        fishName = fish.itemName;

        // Zeldzame en zware vissen zijn sterker
        float fishPower = 1f + fish.visZeldzaamheid * cfg.rarityInvloed + weight * cfg.gewichtInvloed;

        // Een sterke hengel maakt het makkelijker
        rodPower = Mathf.Max(1f, rodPower);
        difficulty = fishPower / (rodPower / 10f);

        barSize = Mathf.Clamp(0.15f + rodPower * 0.01f, 0.15f, 0.5f); // sterkere hengel = grotere balk
        fishSpeed = cfg.visSnelheidBasis + cfg.visSnelheidPerMoeilijkheid * difficulty;
        drain = cfg.verliesPerMoeilijkheid * difficulty;

        // Moeilijkere vis = langzamer vullen = de minigame duurt langer
        gain = cfg.winstPerSeconde / Mathf.Max(0.5f, 1f + (difficulty - 1f) * cfg.duurInvloed);
    }

    void Update()
    {
        float dt = Time.deltaTime;

        // --- Balk bewegen: ingedrukt = omhoog, losgelaten = zwaartekracht ---
        barVel += (Input.GetKey(key) ? cfg.balkOmhoogKracht : -cfg.zwaartekracht) * dt;
        barVel = Mathf.Clamp(barVel, -1.5f, 1.5f);
        barPos += barVel * dt;

        // Balk mag niet buiten de baan
        float half = barSize * 0.5f;
        if (barPos < half) { barPos = half; barVel = 0f; }
        if (barPos > 1f - half) { barPos = 1f - half; barVel = 0f; }

        // --- Vis bewegen: zwemt naar een willekeurig doel, sterkere vis wisselt vaker ---
        targetTimer -= dt;
        if (targetTimer <= 0f)
        {
            fishTarget = UnityEngine.Random.value;
            targetTimer = UnityEngine.Random.Range(0.4f, 1.2f) / (1f + 0.2f * difficulty);
        }
        fishPos = Mathf.MoveTowards(fishPos, fishTarget, fishSpeed * dt);

        // --- Voortgang: zit de vis in de balk? ---
        bool inside = Mathf.Abs(fishPos - barPos) <= half;
        progress += (inside ? gain : -drain) * dt;

        if (progress >= 1f) Finish(true);
        else if (progress <= 0f) Finish(false);
    }

    void Finish(bool won)
    {
        enabled = false;
        onFinished?.Invoke(won);
        Destroy(this); // minigame opruimen
    }

    // =====================================================================
    //  TEKENEN (simpele OnGUI blokjes)
    // =====================================================================

    void OnGUI()
    {
        const float w = 40f, h = 300f;
        Rect track = new Rect(Screen.width * 0.5f + 150f, Screen.height * 0.5f - h * 0.5f, w, h);

        // Achtergrond van de baan
        Draw(track, new Color(0f, 0f, 0f, 0.6f));

        // Groene balk
        float barH = barSize * h;
        Draw(new Rect(track.x, track.yMax - (barPos + barSize * 0.5f) * h, w, barH), new Color(0.2f, 0.9f, 0.3f, 0.8f));

        // Rode vis
        Draw(new Rect(track.x + 8f, track.yMax - fishPos * h - 8f, 24f, 16f), Color.red);

        // Gele voortgangsbalk ernaast
        Rect prog = new Rect(track.xMax + 10f, track.y, 12f, h);
        Draw(prog, new Color(0f, 0f, 0f, 0.6f));
        Draw(new Rect(prog.x, prog.yMax - progress * h, prog.width, progress * h), Color.yellow);

        GUI.Label(new Rect(track.x - 80f, track.y - 25f, 260f, 20f), $"{fishName}! Houd {key} ingedrukt");
    }

    // Hulpfunctie: teken een gekleurd vierkant
    static void Draw(Rect r, Color c)
    {
        Color old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }
}