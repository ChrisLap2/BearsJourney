using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public enum MaterialRarity
{
    Common,      // Ξύλο, Καρφιά
    Uncommon,    // Μέταλλο, Βίδες
    Rare,        // Ύφασμα, Καλώδια
    Epic,        // Χρυσός, Κρύσταλλοι
    Legendary,   // Διαμάντια, Αρχαίο κράμα
    Mythic       // Κοσμική σκόνη, Πυρήνας δράκου
}

[System.Serializable]
public class MaterialDrop
{
    public string materialName;
    public string materialNameGreek;
    public MaterialRarity rarity;
    public Sprite materialIcon;
    public int sellPrice;

    [Header("Drop Settings")]
    [Range(0f, 1f)]
    public float dropChance; // 0.0001 = 0.01%
    public int minAmount = 1;
    public int maxAmount = 1;
}

[System.Serializable]
public class FishMaterialTable
{
    [Header("Material Drop Table")]
    public List<MaterialDrop> possibleDrops = new List<MaterialDrop>();

    [Header("Rarity Multipliers")]
    [Tooltip("Bonus chance for rare materials based on fish rarity")]
    public float commonFishMultiplier = 0.001f;    // x0.001 για common fish
    public float uncommonFishMultiplier = 0.01f;   // x0.01 για uncommon
    public float rareFishMultiplier = 0.1f;        // x0.1 για rare
    public float legendaryFishMultiplier = 1f;     // x1 για legendary
}

[System.Serializable]
public class MaterialReward
{
    public MaterialDrop material;
    public int amount;
    public bool wasUltraRare; // Flag για special effects
}

[CreateAssetMenu(fileName = "MaterialDatabase", menuName = "Bear's Journey/Material Database")]
public class MaterialDatabase : ScriptableObject
{
    [Header("Global Material List")]
    public List<MaterialDrop> allMaterials = new List<MaterialDrop>();

    [Header("Default Drop Tables by Zone")]
    public FishMaterialTable zone1DefaultTable;
    public FishMaterialTable zone2DefaultTable;
    public FishMaterialTable zone3DefaultTable;
    public FishMaterialTable zone4DefaultTable;
    public FishMaterialTable zone5DefaultTable;
    public FishMaterialTable zone6DefaultTable;

    // Get material table for a zone
    public FishMaterialTable GetZoneTable(int zone)
    {
        switch (zone)
        {
            case 1: return zone1DefaultTable;
            case 2: return zone2DefaultTable;
            case 3: return zone3DefaultTable;
            case 4: return zone4DefaultTable;
            case 5: return zone5DefaultTable;
            case 6: return zone6DefaultTable;
            default: return zone1DefaultTable;
        }
    }

    // Initialize with example materials
    [ContextMenu("Initialize Materials")]
    public void InitializeMaterials()
    {
        allMaterials.Clear();

        // COMMON MATERIALS (High drop rate)
        allMaterials.Add(new MaterialDrop
        {
            materialName = "Wood",
            materialNameGreek = "Ξύλο",
            rarity = MaterialRarity.Common,
            dropChance = 0.5f, // 50%
            sellPrice = 1,
            minAmount = 1,
            maxAmount = 3
        });

        allMaterials.Add(new MaterialDrop
        {
            materialName = "Nails",
            materialNameGreek = "Καρφιά",
            rarity = MaterialRarity.Common,
            dropChance = 0.4f, // 40%
            sellPrice = 2,
            minAmount = 2,
            maxAmount = 5
        });

        // UNCOMMON MATERIALS
        allMaterials.Add(new MaterialDrop
        {
            materialName = "Metal",
            materialNameGreek = "Μέταλλο",
            rarity = MaterialRarity.Uncommon,
            dropChance = 0.2f, // 20%
            sellPrice = 5,
            minAmount = 1,
            maxAmount = 2
        });

        allMaterials.Add(new MaterialDrop
        {
            materialName = "Screws",
            materialNameGreek = "Βίδες",
            rarity = MaterialRarity.Uncommon,
            dropChance = 0.15f, // 15%
            sellPrice = 8,
            minAmount = 1,
            maxAmount = 3
        });

        // RARE MATERIALS
        allMaterials.Add(new MaterialDrop
        {
            materialName = "Fabric",
            materialNameGreek = "Ύφασμα",
            rarity = MaterialRarity.Rare,
            dropChance = 0.05f, // 5%
            sellPrice = 20,
            minAmount = 1,
            maxAmount = 1
        });

        // EPIC MATERIALS
        allMaterials.Add(new MaterialDrop
        {
            materialName = "Gold",
            materialNameGreek = "Χρυσός",
            rarity = MaterialRarity.Epic,
            dropChance = 0.01f, // 1%
            sellPrice = 100,
            minAmount = 1,
            maxAmount = 1
        });

        allMaterials.Add(new MaterialDrop
        {
            materialName = "Crystal",
            materialNameGreek = "Κρύσταλλος",
            rarity = MaterialRarity.Epic,
            dropChance = 0.008f, // 0.8%
            sellPrice = 150,
            minAmount = 1,
            maxAmount = 1
        });

        // LEGENDARY MATERIALS
        allMaterials.Add(new MaterialDrop
        {
            materialName = "Diamond",
            materialNameGreek = "Διαμάντι",
            rarity = MaterialRarity.Legendary,
            dropChance = 0.001f, // 0.1%
            sellPrice = 500,
            minAmount = 1,
            maxAmount = 1
        });

        // MYTHIC MATERIALS (ULTRA RARE)
        allMaterials.Add(new MaterialDrop
        {
            materialName = "Cosmic Dust",
            materialNameGreek = "Κοσμική Σκόνη",
            rarity = MaterialRarity.Mythic,
            dropChance = 0.0001f, // 0.01%
            sellPrice = 5000,
            minAmount = 1,
            maxAmount = 1
        });

        allMaterials.Add(new MaterialDrop
        {
            materialName = "Dragon Core",
            materialNameGreek = "Πυρήνας Δράκου",
            rarity = MaterialRarity.Mythic,
            dropChance = 0.00001f, // 0.001% (1 στις 100,000!)
            sellPrice = 50000,
            minAmount = 1,
            maxAmount = 1
        });

        // Create zone tables
        CreateDefaultZoneTables();
    }

    void CreateDefaultZoneTables()
    {
        // Zone 1 - All materials possible but with low chances
        zone1DefaultTable = new FishMaterialTable();
        zone1DefaultTable.possibleDrops = new List<MaterialDrop>(allMaterials);
        zone1DefaultTable.commonFishMultiplier = 0.001f;
        zone1DefaultTable.uncommonFishMultiplier = 0.01f;
        zone1DefaultTable.rareFishMultiplier = 0.1f;
        zone1DefaultTable.legendaryFishMultiplier = 1f;

        // Copy for other zones (you can customize later)
        zone2DefaultTable = zone1DefaultTable;
        zone3DefaultTable = zone1DefaultTable;
        zone4DefaultTable = zone1DefaultTable;
        zone5DefaultTable = zone1DefaultTable;
        zone6DefaultTable = zone1DefaultTable;
    }
}