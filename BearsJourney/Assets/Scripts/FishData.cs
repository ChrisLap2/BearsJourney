using UnityEngine;
using System.Collections.Generic;



[System.Serializable]
public enum FishRarity
{
    Common,     // Άσπρο - 60% chance
    Uncommon,   // Κίτρινο - 30% chance  
    Rare,       // Μωβ - 8% chance
    Epic,       // Σκούρο Μωβ - 2% chance
    Legendary,   // Χρυσό - 2% chance
    Mythic      // Κόκκινο/Rainbow - 0.5% chance
}

[System.Serializable]
public enum MaterialType
{
    None,
    Wood,       // Ξύλο
    Metal,      // Μέταλλο
    Screws,     // Βίδες
    Nails,      // Καρφιά
    Fabric,     // Ύφασμα
    RareAlloy   // Σπάνιο κράμα
}

[System.Serializable]
public class FishData
{
    [Header("Basic Info")]
    public string fishName;
    public string fishNameGreek;
    public Sprite fishSprite;
    public int fishID;

    [Header("Zone & Rarity")]
    public int zoneLevel = 1;  // 1-6
    public FishRarity rarity = FishRarity.Common;

    [Header("Stats")]
    public float weight = 1f;  // Βάρος σε kg
    public int sellPrice = 10; // Τιμή πώλησης σε coins
    public int expValue = 5;   // EXP που δίνει
    public float strength = 10f; // Δύναμη αντίστασης (stamina consumption)

    [Header("Materials")]
    public bool hasMaterial = false;
    public MaterialType materialType = MaterialType.None;
    public int materialAmount = 1;
    public float materialChance = 0.3f; // 30% chance να έχει υλικό

    [Header("Catch Settings")]
    public float catchDifficulty = 1f; // Πολλαπλασιαστής δυσκολίας
    public float staminaDrainRate = 2f; // Πόσο γρήγορα καταναλώνει stamina
    public float lineDamage = 1f; // Ζημιά στην πετονιά

    // Constructor για εύκολη δημιουργία
    public FishData(string name, string greekName, int id, int zone, FishRarity rare, float wt, int price)
    {
        fishName = name;
        fishNameGreek = greekName;
        fishID = id;
        zoneLevel = zone;
        rarity = rare;
        weight = wt;
        sellPrice = price;
        expValue = price / 2;

        // Auto-calculate stats based on rarity
        switch (rarity)
        {
            case FishRarity.Common:
                strength = 10f;
                staminaDrainRate = 2f;
                lineDamage = 1f;
                break;
            case FishRarity.Uncommon:
                strength = 20f;
                staminaDrainRate = 3f;
                lineDamage = 2f;
                break;
            case FishRarity.Rare:
                strength = 35f;
                staminaDrainRate = 5f;
                lineDamage = 4f;
                break;
            case FishRarity.Epic:
                strength = 45f;
                staminaDrainRate = 6f;
                lineDamage = 5f;
                break;
            case FishRarity.Legendary:
                strength = 50f;
                staminaDrainRate = 8f;
                lineDamage = 7f;
                break;
            case FishRarity.Mythic:
                strength = 75f;
                staminaDrainRate = 10f;
                lineDamage = 10f;
                break;
        }
    }
}

[CreateAssetMenu(fileName = "FishDatabase", menuName = "Bear's Journey/Fish Database")]
public class FishDatabase : ScriptableObject
{
    [Header("Zone 1 - Γαλάζια Θάλασσα")]
    public List<FishData> zone1Fish = new List<FishData>();

    [Header("Zone 2 - Τυρκουάζ")]
    public List<FishData> zone2Fish = new List<FishData>();

    [Header("Zone 3 - Βαθύ Μπλε")]
    public List<FishData> zone3Fish = new List<FishData>();

    [Header("Zone 4 - Μωβ Άβυσσος")]
    public List<FishData> zone4Fish = new List<FishData>();

    [Header("Zone 5 - Προϊστορική")]
    public List<FishData> zone5Fish = new List<FishData>();

    [Header("Zone 6 - Κοσμική")]
    public List<FishData> zone6Fish = new List<FishData>();

    // Get all fish for a specific zone
    public List<FishData> GetFishForZone(int zoneNumber)
    {
        switch (zoneNumber)
        {
            case 1: return zone1Fish;
            case 2: return zone2Fish;
            case 3: return zone3Fish;
            case 4: return zone4Fish;
            case 5: return zone5Fish;
            case 6: return zone6Fish;
            default: return zone1Fish;
        }
    }

    // Get random fish based on zone and rarity bonus
    public FishData GetRandomFish(int zoneNumber, float rarityBonus = 0f)
    {
        List<FishData> availableFish = GetFishForZone(zoneNumber);
        if (availableFish.Count == 0)
        {
            Debug.LogError($"No fish in zone {zoneNumber}! Call InitializeAllZones first!");
            return null;
        }

        // Improved rarity calculation with bonus
        float roll = Random.Range(0f, 100f);

        // Adjust roll based on bonus (0 to 1)
        roll = roll - (rarityBonus * 50f); // Bonus can shift roll by up to 50 points

        FishRarity targetRarity;

        // Better distribution
        if (roll < 5f)  // 5% base (up to 55% with max bonus)
            targetRarity = FishRarity.Legendary;
        else if (roll < 15f)  // 10% base
            targetRarity = FishRarity.Epic;
        else if (roll < 35f)  // 20% base
            targetRarity = FishRarity.Rare;
        else if (roll < 60f)  // 25% base
            targetRarity = FishRarity.Uncommon;
        else  // 40% base
            targetRarity = FishRarity.Common;

        Debug.Log($"Roll: {roll:F1}, Target: {targetRarity}, Bonus: {rarityBonus:F2}");

        // Filter fish by rarity
        List<FishData> rarityFiltered = new List<FishData>();
        foreach (var fish in availableFish)
        {
            if (fish.rarity == targetRarity)
                rarityFiltered.Add(fish);
        }

        // If no fish of that rarity, get closest rarity
        if (rarityFiltered.Count == 0)
        {
            Debug.Log($"No {targetRarity} fish in zone {zoneNumber}, finding closest...");

            // Try adjacent rarities
            int targetInt = (int)targetRarity;
            for (int offset = 1; offset < 6; offset++)
            {
                // Try higher first
                if (targetInt + offset < 6)
                {
                    FishRarity higherRarity = (FishRarity)(targetInt + offset);
                    foreach (var fish in availableFish)
                    {
                        if (fish.rarity == higherRarity)
                            rarityFiltered.Add(fish);
                    }
                }

                // Try lower
                if (rarityFiltered.Count == 0 && targetInt - offset >= 0)
                {
                    FishRarity lowerRarity = (FishRarity)(targetInt - offset);
                    foreach (var fish in availableFish)
                    {
                        if (fish.rarity == lowerRarity)
                            rarityFiltered.Add(fish);
                    }
                }

                if (rarityFiltered.Count > 0) break;
            }
        }

        // Last resort - any fish
        if (rarityFiltered.Count == 0)
            rarityFiltered = availableFish;

        // Return random fish from filtered list
        return rarityFiltered[Random.Range(0, rarityFiltered.Count)];
    }

    // Quick initialization for Zone 1 with all rarities
    public void InitializeZone1WithAllRarities()
    {
        zone1Fish.Clear();

        // Common fish (40%)
        zone1Fish.Add(new FishData("Sardine", "Σαρδέλα", 1, 1, FishRarity.Common, 0.1f, 5));
        zone1Fish.Add(new FishData("Mackerel", "Σκουμπρί", 2, 1, FishRarity.Common, 0.3f, 8));
        zone1Fish.Add(new FishData("Bogue", "Γόπα", 3, 1, FishRarity.Common, 0.2f, 6));
        zone1Fish.Add(new FishData("Anchovy", "Αντζούγια", 4, 1, FishRarity.Common, 0.05f, 4));

        // Uncommon fish (25%)
        zone1Fish.Add(new FishData("Mullet", "Κέφαλος", 5, 1, FishRarity.Uncommon, 0.5f, 15));
        zone1Fish.Add(new FishData("Sea Bass", "Λαβράκι", 6, 1, FishRarity.Uncommon, 2f, 40));
        zone1Fish.Add(new FishData("Perch", "Πέρκα", 7, 1, FishRarity.Uncommon, 0.8f, 25));

        // Rare fish (20%)
        zone1Fish.Add(new FishData("Smelt", "Αθερίνα", 8, 1, FishRarity.Rare, 0.15f, 50));
        zone1Fish.Add(new FishData("Red Mullet", "Μπαρμπούνι", 9, 1, FishRarity.Rare, 0.3f, 75));
        zone1Fish.Add(new FishData("Sea Bream", "Τσιπούρα", 10, 1, FishRarity.Rare, 1f, 100));

        // Epic fish (10%)
        zone1Fish.Add(new FishData("Small Tuna", "Μικρός Τόνος", 11, 1, FishRarity.Epic, 5f, 200));
        zone1Fish.Add(new FishData("Swordfish Baby", "Μωρό Ξιφίας", 12, 1, FishRarity.Epic, 3f, 250));

        // Legendary fish (5%)
        zone1Fish.Add(new FishData("Golden Bass", "Χρυσό Λαβράκι", 13, 1, FishRarity.Legendary, 3f, 500));
        zone1Fish.Add(new FishData("Crystal Fish", "Κρυστάλλινο Ψάρι", 14, 1, FishRarity.Legendary, 2f, 750));

        Debug.Log($"Zone 1 initialized with {zone1Fish.Count} fish of all rarities!");
    }

    // Initialize all zones
    public void InitializeAllZones()
    {
        InitializeZone1WithAllRarities();

        // Zone 2-6 initialization
        zone2Fish.Clear();
        zone2Fish.Add(new FishData("Tuna", "Τόνος", 15, 2, FishRarity.Uncommon, 5f, 50));
        zone2Fish.Add(new FishData("Large Bass", "Μεγάλο Λαβράκι", 16, 2, FishRarity.Rare, 4f, 100));
        zone2Fish.Add(new FishData("Dolphinfish", "Δελφινόψαρο", 17, 2, FishRarity.Epic, 8f, 300));

        zone3Fish.Clear();
        zone3Fish.Add(new FishData("Swordfish", "Ξιφίας", 18, 3, FishRarity.Rare, 50f, 200));
        zone3Fish.Add(new FishData("Marlin", "Μάρλιν", 19, 3, FishRarity.Epic, 80f, 400));

        zone4Fish.Clear();
        zone4Fish.Add(new FishData("Small Shark", "Μικρός Καρχαρίας", 20, 4, FishRarity.Epic, 100f, 500));
        zone4Fish.Add(new FishData("Giant Squid", "Γιγάντιο Καλαμάρι", 21, 4, FishRarity.Legendary, 50f, 1000));

        zone5Fish.Clear();
        zone5Fish.Add(new FishData("Megalodon", "Μεγαλόδοντας", 22, 5, FishRarity.Legendary, 1000f, 5000));
        zone5Fish.Add(new FishData("Mosasaurus", "Μοσάσαυρος", 23, 5, FishRarity.Mythic, 1500f, 8000));

        zone6Fish.Clear();
        zone6Fish.Add(new FishData("Cosmic Fish", "Κοσμικό Ψάρι", 24, 6, FishRarity.Mythic, 10f, 10000));
        zone6Fish.Add(new FishData("Black Hole Fish", "Μαύρη Τρύπα", 25, 6, FishRarity.Mythic, 100f, 50000));

        Debug.Log("All zones initialized!");
    }
}