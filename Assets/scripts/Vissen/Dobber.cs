using UnityEngine;

/// <summary>
/// De dobber wordt gespawnd door je hengel en moet daarna Init(hengelItemData) aanroepen.
/// Vereist een Collider + Rigidbody (3D of 2D) op de dobber, anders werkt de water-detectie niet.
///
/// Verloop:  Idle -> (landt in FishingArea) -> Waiting -> Bite -> Minigame -> vis in inventory
/// </summary>
public class Dobber : MonoBehaviour
{
    public ItemData itemData { get; private set; } // de hengel

    [Header("Timing")]
    public float minWachttijd = 3f;
    public float maxWachttijd = 8f;
    [Tooltip("Zoveel seconden heb je om te haken als het beet is.")]
    public float haakTijd = 1.5f;

    [Header("Input")]
    public KeyCode actieToets = KeyCode.Space; // haken en vasthouden in de minigame

    [Header("Prijs")]
    [Tooltip("Hoeveel de prijs van een vis mag afwijken van zijn verkoopPrijs. 0.2 = tussen 80% (lichtste) en 120% (zwaarste). 0 = altijd dezelfde prijs.")]
    [Range(0f, 1f)] public float prijsVariatie = 0.2f;

    [Header("Minigame moeilijkheid")]
    public MinigameInstellingen minigame = new MinigameInstellingen();

    // De fases van het vissen
    enum State { Idle, Waiting, Bite, Minigame }
    State state = State.Idle;
    float timer;

    // Dingen die we opzoeken
    inventory inv;
    FishDatabase fishDb;
    FishingArea area;
    FishingStats stats;

    // Het aas dat je hebt gebruikt (waardes van het item zelf)
    bool hasBait;              // zonder aas kan er niks bijten
    float baitEffectiveness;
    int baitType;

    // Het aas na het effect van het gebied (kan 0 zijn als het hier niet werkt)
    float activeBaitEffectiveness;
    int activeBaitType;

    // De vis die nu aan de haak zit
    ItemData hookedFish;
    float hookedWeight;

    // Level en luck van de speler. Heb je later een eigen systeem? Pas alleen deze twee regels aan.
    int Level => stats != null ? stats.level : 1;
    float Luck => stats != null ? stats.luck : 0f;

    // =====================================================================
    //  START: wordt aangeroepen door je hengel
    // =====================================================================

    public void Init(ItemData data)
    {
        itemData = data;

        fishDb = FindFirstObjectByType<FishDatabase>();
        if (fishDb == null) Debug.LogError("Dobber: geen FishDatabase in de scene!");

        stats = GetComponentInParent<FishingStats>(); // mag ontbreken
        inv = GetComponentInParent<inventory>();

        if (inv == null)
        {
            Debug.LogWarning("Dobber: geen inventory gevonden in de parents");
            return;
        }

        // Aas zit in slot 2 (index 1)
        const int slotIndex = 1;

        if (inv.items.Count <= slotIndex || inv.items[slotIndex] == null)
        {
            Debug.Log("Dobber: geen aas in slot 2, je kunt niet vissen zonder aas!");
            return;
            
        }

        // Onthoud eerst de waardes van het aas, het item kan zo meteen weg zijn
        ItemData bait = inv.items[slotIndex];
        baitEffectiveness = bait.aasEffectiviteit;
        baitType = bait.aasSoort;
        hasBait = true;

        // Verbruik 1 aas
        bait.amount--;
        if (bait.amount <= 0) inv.DeleteSlot(slotIndex); // op: slot leegmaken
        else inv.NotifyChanged();                        // UI verversen
    }

    // =====================================================================
    //  WATER DETECTIE (3D en 2D)
    // =====================================================================

    void OnTriggerEnter(Collider o) => EnterWater(o.GetComponentInParent<FishingArea>());
    void OnTriggerEnter2D(Collider2D o) => EnterWater(o.GetComponentInParent<FishingArea>());
    void OnTriggerExit(Collider o) => LeaveWater(o.GetComponentInParent<FishingArea>());
    void OnTriggerExit2D(Collider2D o) => LeaveWater(o.GetComponentInParent<FishingArea>());

    void EnterWater(FishingArea a)
    {
        // Geen visgebied, of we zijn al aan het vissen: negeren
        if (a == null || state != State.Idle) return;

        // Zonder aas bijt er nooit een vis
        if (!hasBait)
        {
            Debug.Log("Geen aas! Zonder aas kan er geen vis bijten.");
            return;
        }

        area = a;
        StartWaiting();
    }

    void LeaveWater(FishingArea a)
    {
        if (a == null || a != area || state == State.Minigame) return;

        area = null;
        state = State.Idle;
    }

    // =====================================================================
    //  WACHTEN OP EEN BEET
    // =====================================================================

    void StartWaiting()
    {
        state = State.Waiting;

        // Werkt het aas in dit gebied? (wordt elke wachtronde opnieuw bepaald)
        float baitFactor = area != null ? area.GetBaitFactor(baitType, Luck) : 1f;
        activeBaitEffectiveness = baitEffectiveness * baitFactor;
        activeBaitType = baitFactor > 0f ? baitType : 0;

        if (baitFactor <= 0f) Debug.Log("Dit aas werkt hier niet");
        else if (baitFactor < 1f) Debug.Log("Dit aas werkt hier maar half");

        // Hoe sneller de snelheid, hoe korter we wachten
        float areaSpeed = area != null ? area.bijtMultiplier : 1f;
        float speed = (1f + activeBaitEffectiveness) * areaSpeed * (1f + Level * 0.02f);

        timer = Random.Range(minWachttijd, maxWachttijd) / speed;
    }

    void Update()
    {
        if (state == State.Waiting)
        {
            timer -= Time.deltaTime;

            // Tijd om: er bijt een vis
            if (timer <= 0f)
            {
                state = State.Bite;
                timer = haakTijd;
            }
        }
        else if (state == State.Bite)
        {
            timer -= Time.deltaTime;

            if (Input.GetKeyDown(actieToets))
            {
                StartMinigame(); // op tijd gehaakt
            }
            else if (timer <= 0f)
            {
                Debug.Log("Te laat, de vis is weg");
                StartWaiting(); // opnieuw wachten
            }
        }
    }

    // =====================================================================
    //  MINIGAME
    // =====================================================================

    void StartMinigame()
    {
        if (fishDb == null) return;

        // Pak een vis (ItemData) uit de database
        hookedFish = fishDb.RollFish(activeBaitEffectiveness, activeBaitType, Luck);
        if (hookedFish == null)
        {
            Debug.LogWarning("Dobber: FishDatabase is leeg");
            StartWaiting();
            return;
        }

        // Gewicht tussen min en max. Pow(.., 2) zorgt dat kleine vissen vaker voorkomen.
        hookedWeight = Mathf.Lerp(hookedFish.minimumGewicht, hookedFish.maximumGewicht, Mathf.Pow(Random.value, 2f));

        state = State.Minigame;
        if (inv != null) inv.inputLocked = true; // niet scrollen/wisselen tijdens het vissen
        // LATER: lopen blokkeren, haal de // weg (en zet IsFishing in FishingStats)
        // if (stats != null) stats.IsFishing = true;

        // Sterkte van je hengel (+ bonus per level), maakt de minigame makkelijker
        float rodPower = (itemData != null ? itemData.hengelSterkte : 10f) + Level * 0.5f;

        // De minigame voegt zichzelf toe aan de dobber en roept OnMinigameDone aan als hij klaar is
        gameObject.AddComponent<FishingMinigame>()
                  .Begin(hookedFish, hookedWeight, rodPower, actieToets, OnMinigameDone, minigame);
    }

    void OnMinigameDone(bool won)
    {
        if (inv != null) inv.inputLocked = false;
        // if (stats != null) stats.IsFishing = false;

        if (won)
        {
            // Stuur de vis-ItemData uit de FishDatabase naar de inventory.
            // De inventory maakt de kopie en geeft die terug, zodat we hem uniek kunnen maken.
            ItemData vis = inv != null ? inv.sendtoinventory(hookedFish) : null;

            if (vis != null)
            {
                // Uniek maken: een zwaardere vis (voor ZIJN soort) is iets meer waard.
                // t = 0 bij het laagste gewicht, 1 bij het hoogste gewicht van deze vissoort.
                float t = hookedFish.maximumGewicht > hookedFish.minimumGewicht
                    ? Mathf.InverseLerp(hookedFish.minimumGewicht, hookedFish.maximumGewicht, hookedWeight)
                    : 0.5f;

                // Prijs wordt een factor tussen (1 - variatie) en (1 + variatie)
                float factor = Mathf.Lerp(1f - prijsVariatie, 1f + prijsVariatie, t);
                vis.verkoopPrijs = Mathf.Max(1, Mathf.RoundToInt(vis.verkoopPrijs * factor));
                inv.NotifyChanged(); // UI verversen met de nieuwe waarde

                Debug.Log($"Gevangen: {vis.itemName} ({hookedWeight:F1} kg)");
            }

            Destroy(gameObject); // dobber is klaar
        }
        else
        {
            Debug.Log("De vis is ontsnapt!");
            StartWaiting(); // opnieuw wachten
        }
    }

    void OnDestroy()
    {
        // Wordt de dobber midden in de minigame weggehaald? Dan input weer vrijgeven.
        if (state == State.Minigame)
        {
            if (inv != null) inv.inputLocked = false;
            // if (stats != null) stats.IsFishing = false;
        }
    }

    // Simpele tekst als het beet is
    void OnGUI()
    {
        if (state == State.Bite)
            GUI.Label(new Rect(Screen.width * 0.5f - 100, Screen.height * 0.3f, 200, 30), $"Beet! Druk {actieToets}!");
    }
}