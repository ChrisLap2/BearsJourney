using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class FishingLine
{
    public string lineName;
    public string lineNameGreek;
    public int level = 1;
    public int quantity = 0; // Πόσες έχουμε (για level 2+)
    public int currentDurability = 100;
    public int maxDurability = 100;
    public float maxDepth = 10f; // Πόσο βαθιά μπορεί να πάει
    public int upgradeCost = 50; // Κόστος για upgrade
    public int purchaseCost = 20; // Κόστος για να αγοράσεις μία
    
    // Material requirements για upgrade
    public int woodRequired = 0;
    public int metalRequired = 0;
    public int screwsRequired = 0;
    
    public bool IsInfinite() { return level == 1; } // Level 1 είναι άπειρη
    public bool IsBroken() { return currentDurability <= 0; }
}

[System.Serializable]
public class Bait
{
    public string baitName;
    public string baitNameGreek;
    public int level = 1;
    public int quantity = 0; // Πόσα έχουμε
    public float commonChance = 0.8f;
    public float rareChance = 0.2f;
    public int purchaseCost = 5;
    
    public bool IsInfinite() { return level == 1; } // Σκουλήκι είναι άπειρο
}

[System.Serializable]
public class Weight
{
    public string weightName;
    public string weightNameGreek;
    public int level = 1;
    public float maxDepthBonus = 0f; // Extra βάθος που δίνει
    public float sinkSpeed = 1f; // Πόσο γρήγορα βυθίζεται
    public int upgradeCost = 100;
    
    // Material requirements
    public int metalRequired = 0;
    public int screwsRequired = 0;
}

[System.Serializable]
public class FishingRod
{
    public string rodName;
    public string rodNameGreek;
    public int level = 1;
    public float powerBonus = 0f;
    public float staminaReduction = 0f;
    public int upgradeCost = 200;
    
    // Material requirements
    public int woodRequired = 0;
    public int metalRequired = 0;
}

public class EquipmentManager : MonoBehaviour
{
    [Header("=== CURRENT EQUIPPED ===")]
    public FishingLine equippedLine;
    public Bait equippedBait;
    public Weight equippedWeight;
    public FishingRod equippedRod;
    
    [Header("=== OWNED EQUIPMENT ===")]
    [Header("Fishing Lines")]
    public List<FishingLine> ownedLines = new List<FishingLine>();
    
    [Header("Baits")]
    public List<Bait> ownedBaits = new List<Bait>();
    
    [Header("Weights")]
    public List<Weight> ownedWeights = new List<Weight>();
    
    [Header("Rods")]
    public List<FishingRod> ownedRods = new List<FishingRod>();
    
    [Header("=== CALCULATED STATS ===")]
    public float totalMaxDepth = 10f;
    public float totalPowerMultiplier = 1f;
    public float totalStaminaReduction = 0f;
    public float totalRarityBonus = 0f;
    
    // References
    private EnhancedFishingController fishingController;
    private EnhancedInventoryManager inventoryManager;
    private StaminaFishingSystem staminaSystem;
    
    // Events
    public static System.Action<FishingLine> OnLineBreak;
    public static System.Action<string> OnEquipmentChanged;
    public static System.Action<string> OnOutOfEquipment;
    
    void Start()
    {
        // Find references
        fishingController = FindObjectOfType<EnhancedFishingController>();
        inventoryManager = FindObjectOfType<EnhancedInventoryManager>();
        staminaSystem = FindObjectOfType<StaminaFishingSystem>();
        
        // Initialize starter equipment
        InitializeStarterEquipment();
        
        // Calculate initial stats
        CalculateTotalStats();
    }
    
    void InitializeStarterEquipment()
    {
        Debug.Log("[EquipmentManager] Initializing starter equipment...");
        
        // === FISHING LINES ===
        // Level 1 - Basic (Infinite)
        FishingLine basicLine = new FishingLine
        {
            lineName = "Basic Line",
            lineNameGreek = "Βασική Πετονιά",
            level = 1,
            quantity = -1, // -1 means infinite
            maxDurability = 50,
            currentDurability = 50,
            maxDepth = 10f,
            upgradeCost = 0 // Cannot upgrade
        };
        ownedLines.Add(basicLine);
        equippedLine = basicLine;
        
        // Level 2 - Strong Line (Purchasable)
        FishingLine strongLine = new FishingLine
        {
            lineName = "Strong Line",
            lineNameGreek = "Ενισχυμένη Πετονιά",
            level = 2,
            quantity = 0, // Start with 0
            maxDurability = 100,
            currentDurability = 100,
            maxDepth = 20f,
            purchaseCost = 50,
            woodRequired = 5,
            metalRequired = 2
        };
        ownedLines.Add(strongLine);
        
        // Level 3 - Professional Line
        FishingLine proLine = new FishingLine
        {
            lineName = "Professional Line",
            lineNameGreek = "Επαγγελματική Πετονιά",
            level = 3,
            quantity = 0,
            maxDurability = 200,
            currentDurability = 200,
            maxDepth = 30f,
            purchaseCost = 150,
            woodRequired = 10,
            metalRequired = 5,
            screwsRequired = 3
        };
        ownedLines.Add(proLine);
        
        // === BAITS ===
        // Level 1 - Worm (Infinite)
        Bait wormBait = new Bait
        {
            baitName = "Worm",
            baitNameGreek = "Σκουλήκι",
            level = 1,
            quantity = -1, // Infinite
            commonChance = 0.8f,
            rareChance = 0.2f
        };
        ownedBaits.Add(wormBait);
        equippedBait = wormBait;
        
        // Level 2 - Bread (Purchasable)
        Bait breadBait = new Bait
        {
            baitName = "Bread",
            baitNameGreek = "Ψωμί",
            level = 2,
            quantity = 10, // Start with 10
            commonChance = 0.6f,
            rareChance = 0.4f,
            purchaseCost = 3
        };
        ownedBaits.Add(breadBait);
        
        // Level 3 - Shrimp
        Bait shrimpBait = new Bait
        {
            baitName = "Shrimp",
            baitNameGreek = "Γαρίδα",
            level = 3,
            quantity = 0,
            commonChance = 0.4f,
            rareChance = 0.6f,
            purchaseCost = 10
        };
        ownedBaits.Add(shrimpBait);
        
        // === WEIGHTS ===
        // Level 1 - Basic Weight
        Weight basicWeight = new Weight
        {
            weightName = "Basic Weight",
            weightNameGreek = "Βασικό Βαρίδι",
            level = 1,
            maxDepthBonus = 0f,
            sinkSpeed = 1f
        };
        ownedWeights.Add(basicWeight);
        equippedWeight = basicWeight;
        
        // Level 2 - Heavy Weight
        Weight heavyWeight = new Weight
        {
            weightName = "Heavy Weight",
            weightNameGreek = "Βαρύ Βαρίδι",
            level = 2,
            maxDepthBonus = 10f,
            sinkSpeed = 1.5f,
            upgradeCost = 100,
            metalRequired = 10
        };
        ownedWeights.Add(heavyWeight);
        
        // === FISHING RODS ===
        // Level 1 - Wooden Rod
        FishingRod woodenRod = new FishingRod
        {
            rodName = "Wooden Rod",
            rodNameGreek = "Ξύλινο Καλάμι",
            level = 1,
            powerBonus = 0f,
            staminaReduction = 0f
        };
        ownedRods.Add(woodenRod);
        equippedRod = woodenRod;
        
        // Level 2 - Bamboo Rod
        FishingRod bambooRod = new FishingRod
        {
            rodName = "Bamboo Rod",
            rodNameGreek = "Καλάμι Μπαμπού",
            level = 2,
            powerBonus = 0.2f,
            staminaReduction = 0.1f,
            upgradeCost = 150,
            woodRequired = 15
        };
        ownedRods.Add(bambooRod);
        
        Debug.Log("[EquipmentManager] Equipment initialized!");
    }
    
    public bool CanFish()
    {
        // Check equipped line
        if (equippedLine == null)
        {
            Debug.LogWarning("[EquipmentManager] No line equipped!");
            return false;
        }
        
        // Check if line is broken (unless it's infinite)
        if (!equippedLine.IsInfinite() && equippedLine.IsBroken())
        {
            Debug.LogWarning("[EquipmentManager] Line is broken! Switch to another!");
            return false;
        }
        
        // Check if we have line quantity (unless infinite)
        if (!equippedLine.IsInfinite() && equippedLine.quantity <= 0)
        {
            Debug.LogWarning("[EquipmentManager] No lines of this type left!");
            // Auto-switch to basic line
            SwitchToBasicLine();
            return true; // Can fish with basic
        }
        
        // Check bait
        if (equippedBait == null)
        {
            Debug.LogWarning("[EquipmentManager] No bait equipped!");
            return false;
        }
        
        // Check bait quantity (unless infinite)
        if (!equippedBait.IsInfinite() && equippedBait.quantity <= 0)
        {
            Debug.LogWarning("[EquipmentManager] Out of bait! Switching to worm...");
            SwitchToBasicBait();
            return true; // Can fish with worm
        }
        
        return true;
    }
    
    public void OnCastLine()
    {
        // Called when player casts
        if (!CanFish()) return;
        
        // Use a line if not infinite
        if (!equippedLine.IsInfinite() && equippedLine.quantity > 0)
        {
            // Don't consume here, only when it breaks
            Debug.Log($"[EquipmentManager] Using {equippedLine.lineNameGreek} (Remaining: {equippedLine.quantity})");
        }
        
        // Update fishing controller max depth
        if (fishingController != null)
        {
            fishingController.maxDepth = totalMaxDepth;
            Debug.Log($"[EquipmentManager] Max fishing depth: {totalMaxDepth}m");
        }
    }
    
    public void OnFishCaught(FishData fish)
    {
        if (fish == null) return;
        
        Debug.Log($"[EquipmentManager] Fish caught: {fish.fishNameGreek}");
        
        // Damage the line
        if (equippedLine != null)
        {
            float damage = fish.lineDamage;
            equippedLine.currentDurability -= Mathf.RoundToInt(damage);
            
            Debug.Log($"[EquipmentManager] Line damaged by {damage}. Durability: {equippedLine.currentDurability}/{equippedLine.maxDurability}");
            
            // Check if line broke
            if (equippedLine.currentDurability <= 0)
            {
                OnLineBreaks();
            }
        }
        
        // Consume bait
        if (equippedBait != null && !equippedBait.IsInfinite())
        {
            equippedBait.quantity--;
            Debug.Log($"[EquipmentManager] Used bait. {equippedBait.baitNameGreek} remaining: {equippedBait.quantity}");
            
            if (equippedBait.quantity <= 0)
            {
                SwitchToBasicBait();
            }
        }
    }
    
    void OnLineBreaks()
    {
        Debug.LogWarning($"[EquipmentManager] {equippedLine.lineNameGreek} BROKE!");
        
        OnLineBreak?.Invoke(equippedLine);
        
        if (equippedLine.IsInfinite())
        {
            // Basic line just resets
            equippedLine.currentDurability = equippedLine.maxDurability;
            Debug.Log("[EquipmentManager] Basic line reset!");
        }
        else
        {
            // Consume one line
            equippedLine.quantity--;
            
            if (equippedLine.quantity > 0)
            {
                // Use next line of same type
                equippedLine.currentDurability = equippedLine.maxDurability;
                Debug.Log($"[EquipmentManager] Using next {equippedLine.lineNameGreek}. Remaining: {equippedLine.quantity}");
            }
            else
            {
                // Out of this line type, switch to basic
                Debug.LogWarning($"[EquipmentManager] Out of {equippedLine.lineNameGreek}! Switching to basic...");
                SwitchToBasicLine();
            }
        }
        
        // Stop current fishing
        if (fishingController != null && fishingController.IsFishing)
        {
            fishingController.ForceStopFishing();
        }
    }
    
    void SwitchToBasicLine()
    {
        // Find level 1 line
        foreach (var line in ownedLines)
        {
            if (line.level == 1)
            {
                equippedLine = line;
                line.currentDurability = line.maxDurability;
                Debug.Log("[EquipmentManager] Switched to basic line!");
                OnEquipmentChanged?.Invoke("Switched to Basic Line!");
                CalculateTotalStats();
                return;
            }
        }
    }
    
    void SwitchToBasicBait()
    {
        // Find level 1 bait (worm)
        foreach (var bait in ownedBaits)
        {
            if (bait.level == 1)
            {
                equippedBait = bait;
                Debug.Log("[EquipmentManager] Switched to worm bait!");
                OnEquipmentChanged?.Invoke("Switched to Worm Bait!");
                return;
            }
        }
    }
    
    public void EquipLine(int level)
    {
        foreach (var line in ownedLines)
        {
            if (line.level == level)
            {
                // Check if we have any
                if (line.IsInfinite() || line.quantity > 0)
                {
                    equippedLine = line;
                    Debug.Log($"[EquipmentManager] Equipped {line.lineNameGreek}");
                    OnEquipmentChanged?.Invoke($"Equipped {line.lineNameGreek}");
                    CalculateTotalStats();
                }
                else
                {
                    Debug.LogWarning($"[EquipmentManager] Don't have any {line.lineNameGreek}!");
                }
                return;
            }
        }
    }
    
    public void EquipBait(int level)
    {
        foreach (var bait in ownedBaits)
        {
            if (bait.level == level)
            {
                if (bait.IsInfinite() || bait.quantity > 0)
                {
                    equippedBait = bait;
                    Debug.Log($"[EquipmentManager] Equipped {bait.baitNameGreek}");
                    OnEquipmentChanged?.Invoke($"Equipped {bait.baitNameGreek}");
                }
                else
                {
                    Debug.LogWarning($"[EquipmentManager] Don't have any {bait.baitNameGreek}!");
                }
                return;
            }
        }
    }
    
    public void EquipWeight(int level)
    {
        foreach (var weight in ownedWeights)
        {
            if (weight.level == level)
            {
                equippedWeight = weight;
                Debug.Log($"[EquipmentManager] Equipped {weight.weightNameGreek}");
                OnEquipmentChanged?.Invoke($"Equipped {weight.weightNameGreek}");
                CalculateTotalStats();
                return;
            }
        }
    }
    
    public void EquipRod(int level)
    {
        foreach (var rod in ownedRods)
        {
            if (rod.level == level)
            {
                equippedRod = rod;
                Debug.Log($"[EquipmentManager] Equipped {rod.rodNameGreek}");
                OnEquipmentChanged?.Invoke($"Equipped {rod.rodNameGreek}");
                CalculateTotalStats();
                return;
            }
        }
    }
    
    public void PurchaseLines(int level, int quantity)
    {
        foreach (var line in ownedLines)
        {
            if (line.level == level)
            {
                int totalCost = line.purchaseCost * quantity;
                
                if (inventoryManager != null && inventoryManager.totalCoins >= totalCost)
                {
                    inventoryManager.totalCoins -= totalCost;
                    line.quantity += quantity;
                    Debug.Log($"[EquipmentManager] Purchased {quantity}x {line.lineNameGreek} for {totalCost} coins!");
                }
                else
                {
                    Debug.LogWarning("[EquipmentManager] Not enough coins!");
                }
                return;
            }
        }
    }
    
    public void PurchaseBait(int level, int quantity)
    {
        foreach (var bait in ownedBaits)
        {
            if (bait.level == level)
            {
                int totalCost = bait.purchaseCost * quantity;
                
                if (inventoryManager != null && inventoryManager.totalCoins >= totalCost)
                {
                    inventoryManager.totalCoins -= totalCost;
                    bait.quantity += quantity;
                    Debug.Log($"[EquipmentManager] Purchased {quantity}x {bait.baitNameGreek} for {totalCost} coins!");
                }
                else
                {
                    Debug.LogWarning("[EquipmentManager] Not enough coins!");
                }
                return;
            }
        }
    }
    
    public void UpgradeWeight(int level)
    {
        // Find and purchase the weight upgrade
        foreach (var weight in ownedWeights)
        {
            if (weight.level == level)
            {
                if (CanAffordUpgrade(weight.upgradeCost, 0, weight.metalRequired, weight.screwsRequired))
                {
                    // Pay costs
                    PayUpgradeCost(weight.upgradeCost, 0, weight.metalRequired, weight.screwsRequired);
                    
                    // Equip it
                    equippedWeight = weight;
                    Debug.Log($"[EquipmentManager] Upgraded to {weight.weightNameGreek}!");
                    CalculateTotalStats();
                }
                return;
            }
        }
    }
    
    public void UpgradeRod(int level)
    {
        foreach (var rod in ownedRods)
        {
            if (rod.level == level)
            {
                if (CanAffordUpgrade(rod.upgradeCost, rod.woodRequired, rod.metalRequired, 0))
                {
                    PayUpgradeCost(rod.upgradeCost, rod.woodRequired, rod.metalRequired, 0);
                    equippedRod = rod;
                    Debug.Log($"[EquipmentManager] Upgraded to {rod.rodNameGreek}!");
                    CalculateTotalStats();
                }
                return;
            }
        }
    }
    
    bool CanAffordUpgrade(int coins, int wood, int metal, int screws)
    {
        if (inventoryManager == null) return false;
        
        if (inventoryManager.totalCoins < coins) return false;
        
        var materials = inventoryManager.GetMaterialCounts();
        if (materials["Wood"] < wood) return false;
        if (materials["Metal"] < metal) return false;
        if (materials["Screws"] < screws) return false;
        
        return true;
    }
    
    void PayUpgradeCost(int coins, int wood, int metal, int screws)
    {
        if (inventoryManager == null) return;
        
        inventoryManager.totalCoins -= coins;
        
        // TODO: Deduct materials when material system is fully implemented
        Debug.Log($"[EquipmentManager] Paid: {coins} coins, {wood} wood, {metal} metal, {screws} screws");
    }
    
    void CalculateTotalStats()
    {
        // Reset stats
        totalMaxDepth = 10f;
        totalPowerMultiplier = 1f;
        totalStaminaReduction = 0f;
        totalRarityBonus = 0f;
        
        // Add line depth
        if (equippedLine != null)
        {
            totalMaxDepth = equippedLine.maxDepth;
        }
        
        // Add weight depth bonus
        if (equippedWeight != null)
        {
            totalMaxDepth += equippedWeight.maxDepthBonus;
        }
        
        // Add rod bonuses
        if (equippedRod != null)
        {
            totalPowerMultiplier += equippedRod.powerBonus;
            totalStaminaReduction += equippedRod.staminaReduction;
        }
        
        // Add bait rarity bonus
        if (equippedBait != null)
        {
            totalRarityBonus = equippedBait.rareChance - 0.2f; // Base is 0.2
        }
        
        Debug.Log($"[EquipmentManager] Stats Updated:");
        Debug.Log($"  Max Depth: {totalMaxDepth}m");
        Debug.Log($"  Power: {totalPowerMultiplier:F1}x");
        Debug.Log($"  Stamina Reduction: {totalStaminaReduction:F1}");
        Debug.Log($"  Rarity Bonus: +{totalRarityBonus:P0}");
        
        // Apply to systems
        ApplyStatsToSystems();
    }
    
    void ApplyStatsToSystems()
    {
        // Update fishing controller
        if (fishingController != null)
        {
            fishingController.maxDepth = totalMaxDepth;
            
            // Update depth slider if exists
            if (fishingController.depthSlider != null)
            {
                fishingController.depthSlider.maxValue = totalMaxDepth;
            }
        }
        
        // Update stamina system
        if (staminaSystem != null)
        {
            staminaSystem.pullSpeed = 15f * totalPowerMultiplier;
            float baseDrain = 10f;
            staminaSystem.staminaDrainRate = baseDrain * (1f - totalStaminaReduction);
        }
    }
    
    public float GetRarityModifier()
    {
        return totalRarityBonus;
    }
    
    // UI Helper
    public string GetEquipmentStatus()
    {
        string status = "=== ΕΞΟΠΛΙΣΜΟΣ ===\n";
        
        if (equippedLine != null)
        {
            status += $"Πετονιά: {equippedLine.lineNameGreek} Lv.{equippedLine.level}";
            if (!equippedLine.IsInfinite())
            {
                status += $" ({equippedLine.quantity}x)";
                status += $" [{equippedLine.currentDurability}/{equippedLine.maxDurability}]";
            }
            status += "\n";
        }
        
        if (equippedBait != null)
        {
            status += $"Δόλωμα: {equippedBait.baitNameGreek} Lv.{equippedBait.level}";
            if (!equippedBait.IsInfinite())
            {
                status += $" ({equippedBait.quantity}x)";
            }
            status += "\n";
        }
        
        if (equippedWeight != null)
        {
            status += $"Βαρίδι: {equippedWeight.weightNameGreek} Lv.{equippedWeight.level}\n";
        }
        
        if (equippedRod != null)
        {
            status += $"Καλάμι: {equippedRod.rodNameGreek} Lv.{equippedRod.level}\n";
        }
        
        status += $"\nΜέγιστο Βάθος: {totalMaxDepth}m";
        
        return status;
    }
    
    void OnGUI()
    {
        // Debug display
        GUI.skin.label.fontSize = 14;
        GUI.color = Color.white;
        
        GUILayout.BeginArea(new Rect(10, 450, 350, 250));
        GUILayout.Label(GetEquipmentStatus());
        GUILayout.EndArea();
    }
}