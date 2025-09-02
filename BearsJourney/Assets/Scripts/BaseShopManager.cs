using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;

[System.Serializable]
public class ShopItem
{
    public string itemName;
    public string itemNameGreek;
    public Sprite itemIcon;
    public int basePrice;
    public int currentLevel = 0;
    public int maxLevel = 10;
    public ShopItemType itemType;
    
    // Requirements for upgrade
    public int coinsRequired;
    public int woodRequired;
    public int metalRequired;
    public int screwsRequired;
    
    public int GetUpgradePrice()
    {
        return basePrice * (currentLevel + 1);
    }
}

public enum ShopItemType
{
    FishingLine,  // Πετονιά
    FishingRod,   // Καλάμι
    Bait,         // Δόλωμα
    Boat,         // Βάρκα
    Engine,       // Μηχανή
    FuelTank,     // Ντεπόζιτο
    Weight        // Βαρίδι
}

public class BaseShopManager : MonoBehaviour
{
    [Header("Shop Items")]
    public List<ShopItem> shopItems = new List<ShopItem>();
    
    [Header("UI References")]
    public GameObject shopPanel;
    public Transform shopItemContainer;
    public GameObject shopItemPrefab;
    
    [Header("Category Tabs")]
    public Button fishingTab;
    public Button boatTab;
    public Button upgradeTab;
    public Button sellTab;
    
    [Header("Info Panel")]
    public TextMeshProUGUI playerCoinsText;
    public TextMeshProUGUI playerWoodText;
    public TextMeshProUGUI playerMetalText;
    public TextMeshProUGUI playerScrewsText;
    
    [Header("Sell Panel")]
    public GameObject sellPanel;
    public TextMeshProUGUI totalFishText;
    public TextMeshProUGUI totalValueText;
    public Button sellAllButton;
    public Button sellSelectedButton;
    
    [Header("Upgrade Panel")]
    public GameObject upgradePanel;
    public Slider boatHealthSlider;
    public Slider enginePowerSlider;
    public Slider fuelCapacitySlider;
    public Button upgradeBoatButton;
    public Button upgradeEngineButton;
    public Button upgradeFuelButton;
    
    // References
    private EnhancedInventoryManager inventoryManager;
    private BoatController boatController;
    private EquipmentManager equipmentManager;
    private List<GameObject> shopUIItems = new List<GameObject>();
    
    // Current state
    private ShopItemType currentCategory = ShopItemType.FishingLine;
    
    void Start()
    {
        // Find references
        inventoryManager = FindObjectOfType<EnhancedInventoryManager>();
        boatController = FindObjectOfType<BoatController>();
        equipmentManager = FindObjectOfType<EquipmentManager>();
        
        // Initialize shop items if empty
        if (shopItems.Count == 0)
        {
            InitializeDefaultShopItems();
        }
        
        // Setup UI buttons
        SetupButtons();
        
        // Initial display
        UpdatePlayerInfo();
    }
    
    void InitializeDefaultShopItems()
    {
        // FISHING LINES (Πετονιές) - Consumables for Level 2+
        shopItems.Add(new ShopItem
        {
            itemName = "Strong Fishing Line x10",
            itemNameGreek = "Ενισχυμένη Πετονιά x10",
            basePrice = 50,
            itemType = ShopItemType.FishingLine,
            coinsRequired = 50,
            woodRequired = 5,
            metalRequired = 2,
            maxLevel = 99 // Consumable
        });
        
        shopItems.Add(new ShopItem
        {
            itemName = "Professional Line x10",
            itemNameGreek = "Επαγγελματική Πετονιά x10",
            basePrice = 150,
            itemType = ShopItemType.FishingLine,
            coinsRequired = 150,
            woodRequired = 10,
            metalRequired = 5,
            screwsRequired = 3,
            maxLevel = 99 // Consumable
        });
        
        // BAITS (Δολώματα) - Consumables
        shopItems.Add(new ShopItem
        {
            itemName = "Bread x20",
            itemNameGreek = "Ψωμί x20",
            basePrice = 60,
            itemType = ShopItemType.Bait,
            coinsRequired = 60,
            maxLevel = 99 // Consumable
        });
        
        shopItems.Add(new ShopItem
        {
            itemName = "Shrimp x10",
            itemNameGreek = "Γαρίδα x10",
            basePrice = 100,
            itemType = ShopItemType.Bait,
            coinsRequired = 100,
            maxLevel = 99 // Consumable
        });
        
        // WEIGHTS (Βαρίδια) - Upgrades
        shopItems.Add(new ShopItem
        {
            itemName = "Heavy Weight",
            itemNameGreek = "Βαρύ Βαρίδι",
            basePrice = 100,
            itemType = ShopItemType.Weight,
            coinsRequired = 100,
            metalRequired = 10,
            currentLevel = 0,
            maxLevel = 1
        });
        
        shopItems.Add(new ShopItem
        {
            itemName = "Professional Weight",
            itemNameGreek = "Επαγγελματικό Βαρίδι",
            basePrice = 300,
            itemType = ShopItemType.Weight,
            coinsRequired = 300,
            metalRequired = 20,
            screwsRequired = 5,
            currentLevel = 0,
            maxLevel = 1
        });
        
        // FISHING RODS (Καλάμια) - Upgrades
        shopItems.Add(new ShopItem
        {
            itemName = "Bamboo Rod",
            itemNameGreek = "Καλάμι Μπαμπού",
            basePrice = 150,
            itemType = ShopItemType.FishingRod,
            coinsRequired = 150,
            woodRequired = 15,
            currentLevel = 0,
            maxLevel = 1
        });
        
        shopItems.Add(new ShopItem
        {
            itemName = "Professional Rod",
            itemNameGreek = "Επαγγελματικό Καλάμι",
            basePrice = 500,
            itemType = ShopItemType.FishingRod,
            coinsRequired = 500,
            woodRequired = 30,
            metalRequired = 15,
            currentLevel = 0,
            maxLevel = 1
        });
        
        // BOAT UPGRADES
        shopItems.Add(new ShopItem
        {
            itemName = "Reinforced Hull",
            itemNameGreek = "Ενισχυμένη Γάστρα",
            basePrice = 200,
            itemType = ShopItemType.Boat,
            coinsRequired = 200,
            woodRequired = 20,
            metalRequired = 10,
            currentLevel = 0,
            maxLevel = 5
        });
        
        // ENGINE UPGRADES
        shopItems.Add(new ShopItem
        {
            itemName = "Engine Upgrade",
            itemNameGreek = "Αναβάθμιση Μηχανής",
            basePrice = 300,
            itemType = ShopItemType.Engine,
            coinsRequired = 300,
            metalRequired = 15,
            screwsRequired = 10,
            currentLevel = 0,
            maxLevel = 5
        });
        
        // FUEL TANK UPGRADES
        shopItems.Add(new ShopItem
        {
            itemName = "Larger Fuel Tank",
            itemNameGreek = "Μεγαλύτερο Ντεπόζιτο",
            basePrice = 150,
            itemType = ShopItemType.FuelTank,
            coinsRequired = 150,
            metalRequired = 10,
            currentLevel = 0,
            maxLevel = 5
        });
        
        Debug.Log($"[BaseShopManager] Initialized {shopItems.Count} shop items!");
    }
    
    void SetupButtons()
    {
        // Category tabs
        if (fishingTab != null)
            fishingTab.onClick.AddListener(() => ShowCategory(ShopItemType.FishingLine));
            
        if (boatTab != null)
            boatTab.onClick.AddListener(() => ShowCategory(ShopItemType.Boat));
            
        if (upgradeTab != null)
            upgradeTab.onClick.AddListener(() => ShowUpgradePanel());
            
        if (sellTab != null)
            sellTab.onClick.AddListener(() => ShowSellPanel());
            
        // Sell buttons
        if (sellAllButton != null)
            sellAllButton.onClick.AddListener(() => SellAllFish());
            
        // Upgrade buttons
        if (upgradeBoatButton != null)
            upgradeBoatButton.onClick.AddListener(() => UpgradeBoat());
            
        if (upgradeEngineButton != null)
            upgradeEngineButton.onClick.AddListener(() => UpgradeEngine());
            
        if (upgradeFuelButton != null)
            upgradeFuelButton.onClick.AddListener(() => UpgradeFuel());
    }
    
    public void OnShopOpened()
    {
        Debug.Log("[BaseShopManager] Shop opened!");
        UpdatePlayerInfo();
        ShowCategory(ShopItemType.FishingLine); // Default to fishing items
        
        // Auto-show sell panel if inventory is full
        if (inventoryManager != null && inventoryManager.currentWeight >= inventoryManager.maxWeight * 0.9f)
        {
            ShowSellPanel();
            Debug.Log("[BaseShopManager] Inventory nearly full - showing sell panel!");
        }
    }
    
    public void OnShopClosed()
    {
        Debug.Log("[BaseShopManager] Shop closed!");
    }
    
    public void ShowCategory(ShopItemType category)
    {
        currentCategory = category;
        
        // Hide all panels
        if (sellPanel != null) sellPanel.SetActive(false);
        if (upgradePanel != null) upgradePanel.SetActive(false);
        
        // Clear old items
        foreach (var item in shopUIItems)
        {
            if (item != null) Destroy(item);
        }
        shopUIItems.Clear();
        
        // Show items of this category
        foreach (var shopItem in shopItems)
        {
            if (shopItem.itemType == category || 
                (category == ShopItemType.FishingLine && 
                 (shopItem.itemType == ShopItemType.FishingLine || 
                  shopItem.itemType == ShopItemType.FishingRod || 
                  shopItem.itemType == ShopItemType.Bait ||
                  shopItem.itemType == ShopItemType.Weight)))
            {
                CreateShopItemUI(shopItem);
            }
        }
        
        UpdatePlayerInfo();
    }
    
    void CreateShopItemUI(ShopItem item)
    {
        if (shopItemContainer == null || shopItemPrefab == null) return;
        
        GameObject itemUI = Instantiate(shopItemPrefab, shopItemContainer);
        shopUIItems.Add(itemUI);
        
        // Setup item display
        TextMeshProUGUI nameText = itemUI.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>();
        TextMeshProUGUI priceText = itemUI.transform.Find("PriceText")?.GetComponent<TextMeshProUGUI>();
        TextMeshProUGUI levelText = itemUI.transform.Find("LevelText")?.GetComponent<TextMeshProUGUI>();
        Button buyButton = itemUI.transform.Find("BuyButton")?.GetComponent<Button>();
        Image icon = itemUI.transform.Find("Icon")?.GetComponent<Image>();
        
        if (nameText != null)
            nameText.text = item.itemNameGreek;
            
        if (priceText != null)
        {
            string priceStr = $"{item.coinsRequired} coins";
            if (item.woodRequired > 0) priceStr += $"\n{item.woodRequired} wood";
            if (item.metalRequired > 0) priceStr += $"\n{item.metalRequired} metal";
            if (item.screwsRequired > 0) priceStr += $"\n{item.screwsRequired} screws";
            priceText.text = priceStr;
        }
        
        if (levelText != null)
        {
            if (item.itemType == ShopItemType.Bait || item.itemType == ShopItemType.FishingLine)
                levelText.text = "Consumable";
            else if (item.currentLevel >= item.maxLevel)
                levelText.text = "OWNED";
            else
                levelText.text = $"Upgrade";
        }
        
        if (icon != null && item.itemIcon != null)
            icon.sprite = item.itemIcon;
            
        if (buyButton != null)
        {
            buyButton.onClick.AddListener(() => PurchaseItem(item));
            
            // Check if can afford
            bool canAfford = CanAffordItem(item);
            buyButton.interactable = canAfford && item.currentLevel < item.maxLevel;
            
            // Change button text
            TextMeshProUGUI buttonText = buyButton.GetComponentInChildren<TextMeshProUGUI>();
            if (buttonText != null)
            {
                if (item.currentLevel >= item.maxLevel && 
                    item.itemType != ShopItemType.Bait && 
                    item.itemType != ShopItemType.FishingLine)
                {
                    buttonText.text = "OWNED";
                }
                else
                {
                    buttonText.text = "Buy";
                }
            }
        }
    }
    
    bool CanAffordItem(ShopItem item)
    {
        if (inventoryManager == null) return false;
        
        // Check coins
        if (inventoryManager.totalCoins < item.coinsRequired)
            return false;
            
        // Check materials
        var materials = inventoryManager.GetMaterialCounts();
        
        if (item.woodRequired > 0 && materials["Wood"] < item.woodRequired)
            return false;
            
        if (item.metalRequired > 0 && materials["Metal"] < item.metalRequired)
            return false;
            
        if (item.screwsRequired > 0 && materials["Screws"] < item.screwsRequired)
            return false;
            
        return true;
    }
    
    void PurchaseItem(ShopItem item)
    {
        if (!CanAffordItem(item)) 
        {
            Debug.Log("[BaseShopManager] Cannot afford this item!");
            ShowNotEnoughResourcesMessage();
            return;
        }
        
        // Deduct costs
        inventoryManager.totalCoins -= item.coinsRequired;
        
        // TODO: Deduct materials when material system is fully implemented
        Debug.Log($"[BaseShopManager] Purchased {item.itemNameGreek}!");
        Debug.Log($"  Cost: {item.coinsRequired} coins");
        if (item.woodRequired > 0) Debug.Log($"  Wood: {item.woodRequired}");
        if (item.metalRequired > 0) Debug.Log($"  Metal: {item.metalRequired}");
        if (item.screwsRequired > 0) Debug.Log($"  Screws: {item.screwsRequired}");
        
        // Apply purchase based on type
        ApplyPurchase(item);
        
        // Mark as purchased if not consumable
        if (item.itemType != ShopItemType.Bait && item.itemType != ShopItemType.FishingLine)
        {
            item.currentLevel = item.maxLevel;
        }
        
        // Refresh display
        ShowCategory(currentCategory);
        UpdatePlayerInfo();
        
        // Show success message
        ShowPurchaseSuccess(item);
    }
    
    void ApplyPurchase(ShopItem item)
    {
        if (equipmentManager == null)
        {
            Debug.LogWarning("[BaseShopManager] Equipment Manager not found!");
            return;
        }
        
        switch (item.itemType)
        {
            case ShopItemType.FishingLine:
                // Purchase fishing lines
                if (item.itemName.Contains("Strong"))
                {
                    equipmentManager.PurchaseLines(2, 10); // Level 2, quantity 10
                }
                else if (item.itemName.Contains("Professional"))
                {
                    equipmentManager.PurchaseLines(3, 10); // Level 3, quantity 10
                }
                break;
                
            case ShopItemType.Bait:
                // Purchase baits
                if (item.itemName.Contains("Bread"))
                {
                    equipmentManager.PurchaseBait(2, 20); // Level 2, quantity 20
                }
                else if (item.itemName.Contains("Shrimp"))
                {
                    equipmentManager.PurchaseBait(3, 10); // Level 3, quantity 10
                }
                break;
                
            case ShopItemType.Weight:
                // Upgrade weight
                if (item.itemName.Contains("Heavy"))
                {
                    equipmentManager.UpgradeWeight(2); // Level 2
                }
                else if (item.itemName.Contains("Professional"))
                {
                    equipmentManager.UpgradeWeight(3); // Level 3
                }
                break;
                
            case ShopItemType.FishingRod:
                // Upgrade rod
                if (item.itemName.Contains("Bamboo"))
                {
                    equipmentManager.UpgradeRod(2); // Level 2
                }
                else if (item.itemName.Contains("Professional"))
                {
                    equipmentManager.UpgradeRod(3); // Level 3
                }
                break;
                
            case ShopItemType.Boat:
                // Increase boat capacity
                if (inventoryManager != null)
                {
                    inventoryManager.maxWeight += 10f;
                    Debug.Log($"[BaseShopManager] Boat upgraded! Max weight: {inventoryManager.maxWeight}kg");
                }
                break;
                
            case ShopItemType.Engine:
                // Increase boat speed
                if (boatController != null)
                {
                    boatController.maxSpeed += 2f;
                    boatController.acceleration += 1f;
                    Debug.Log($"[BaseShopManager] Engine upgraded! Max speed: {boatController.maxSpeed}");
                }
                break;
                
            case ShopItemType.FuelTank:
                // Increase fuel capacity
                if (boatController != null)
                {
                    boatController.maxFuel += 25f;
                    boatController.currentFuel = boatController.maxFuel; // Fill tank
                    Debug.Log($"[BaseShopManager] Fuel tank upgraded! Max fuel: {boatController.maxFuel}");
                }
                break;
        }
    }
    
    public void ShowSellPanel()
    {
        if (sellPanel == null) return;
        
        // Hide other panels
        if (upgradePanel != null) upgradePanel.SetActive(false);
        
        // Show sell panel
        sellPanel.SetActive(true);
        
        // Update sell info
        if (inventoryManager != null)
        {
            if (totalFishText != null)
                totalFishText.text = $"Fish in inventory: {inventoryManager.caughtFishList.Count}";
                
            int totalValue = inventoryManager.GetTotalInventoryValue();
            if (totalValueText != null)
                totalValueText.text = $"Total value: {totalValue} coins";
        }
    }
    
    public void SellAllFish()
    {
        if (inventoryManager == null) return;
        
        int totalSale = 0;
        int fishCount = inventoryManager.caughtFishList.Count;
        
        // Calculate total value
        foreach (var caughtFish in inventoryManager.caughtFishList)
        {
            totalSale += caughtFish.fishData.sellPrice;
            
            if (caughtFish.materials != null)
            {
                foreach (var mat in caughtFish.materials)
                {
                    totalSale += mat.material.sellPrice * mat.amount;
                }
            }
        }
        
        // Add coins
        inventoryManager.totalCoins += totalSale;
        
        // Clear inventory
        inventoryManager.caughtFishList.Clear();
        inventoryManager.currentWeight = 0f;
        
        Debug.Log($"[BaseShopManager] Sold {fishCount} fish for {totalSale} coins!");
        Debug.Log($"[BaseShopManager] Total coins: {inventoryManager.totalCoins}");
        
        // Update displays
        UpdatePlayerInfo();
        ShowSellPanel(); // Refresh sell panel
        
        // Show success message
        ShowSaleSuccess(fishCount, totalSale);
    }
    
    void ShowSaleSuccess(int fishCount, int coins)
    {
        // Create temporary success message
        GameObject successMsg = new GameObject("SaleSuccess");
        successMsg.transform.SetParent(shopPanel.transform);
        
        TextMeshProUGUI msgText = successMsg.AddComponent<TextMeshProUGUI>();
        msgText.text = $"SOLD {fishCount} FISH FOR {coins} COINS!";
        msgText.fontSize = 30;
        msgText.color = Color.green;
        msgText.alignment = TextAlignmentOptions.Center;
        
        RectTransform rect = successMsg.GetComponent<RectTransform>();
        rect.anchoredPosition = Vector2.up * 100;
        rect.sizeDelta = new Vector2(400, 60);
        
        Destroy(successMsg, 3f);
    }
    
    void ShowPurchaseSuccess(ShopItem item)
    {
        GameObject successMsg = new GameObject("PurchaseSuccess");
        successMsg.transform.SetParent(shopPanel.transform);
        
        TextMeshProUGUI msgText = successMsg.AddComponent<TextMeshProUGUI>();
        msgText.text = $"PURCHASED: {item.itemNameGreek}!";
        msgText.fontSize = 24;
        msgText.color = Color.cyan;
        msgText.alignment = TextAlignmentOptions.Center;
        
        RectTransform rect = successMsg.GetComponent<RectTransform>();
        rect.anchoredPosition = Vector2.up * 50;
        rect.sizeDelta = new Vector2(400, 50);
        
        Destroy(successMsg, 2f);
    }
    
    void ShowNotEnoughResourcesMessage()
    {
        GameObject errorMsg = new GameObject("ErrorMessage");
        errorMsg.transform.SetParent(shopPanel.transform);
        
        TextMeshProUGUI msgText = errorMsg.AddComponent<TextMeshProUGUI>();
        msgText.text = "NOT ENOUGH RESOURCES!";
        msgText.fontSize = 24;
        msgText.color = Color.red;
        msgText.alignment = TextAlignmentOptions.Center;
        
        RectTransform rect = errorMsg.GetComponent<RectTransform>();
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(400, 50);
        
        Destroy(errorMsg, 2f);
    }
    
    public void ShowUpgradePanel()
    {
        if (upgradePanel == null) return;
        
        // Hide other panels
        if (sellPanel != null) sellPanel.SetActive(false);
        
        // Show upgrade panel
        upgradePanel.SetActive(true);
        
        // Update sliders
        UpdateUpgradeSliders();
    }
    
    void UpdateUpgradeSliders()
    {
        // Example upgrade levels (you can store these properly)
        if (boatHealthSlider != null)
        {
            boatHealthSlider.value = 0.3f; // 30% upgraded
        }
        
        if (enginePowerSlider != null)
        {
            enginePowerSlider.value = 0.2f; // 20% upgraded
        }
        
        if (fuelCapacitySlider != null)
        {
            fuelCapacitySlider.value = 0.5f; // 50% upgraded
        }
    }
    
    void UpgradeBoat()
    {
        Debug.Log("[BaseShopManager] Upgrading boat...");
        
        // Find boat upgrade item
        foreach (var item in shopItems)
        {
            if (item.itemType == ShopItemType.Boat && item.currentLevel < item.maxLevel)
            {
                PurchaseItem(item);
                break;
            }
        }
    }
    
    void UpgradeEngine()
    {
        Debug.Log("[BaseShopManager] Upgrading engine...");
        
        // Find engine upgrade item
        foreach (var item in shopItems)
        {
            if (item.itemType == ShopItemType.Engine && item.currentLevel < item.maxLevel)
            {
                PurchaseItem(item);
                break;
            }
        }
    }
    
    void UpgradeFuel()
    {
        Debug.Log("[BaseShopManager] Upgrading fuel tank...");
        
        // Find fuel upgrade item
        foreach (var item in shopItems)
        {
            if (item.itemType == ShopItemType.FuelTank && item.currentLevel < item.maxLevel)
            {
                PurchaseItem(item);
                break;
            }
        }
    }
    
    void UpdatePlayerInfo()
    {
        if (inventoryManager == null) return;
        
        // Update coin display
        if (playerCoinsText != null)
            playerCoinsText.text = $"Coins: {inventoryManager.totalCoins}";
            
        // Update materials
        var materials = inventoryManager.GetMaterialCounts();
        
        if (playerWoodText != null)
            playerWoodText.text = $"Wood: {materials["Wood"]}";
            
        if (playerMetalText != null)
            playerMetalText.text = $"Metal: {materials["Metal"]}";
            
        if (playerScrewsText != null)
            playerScrewsText.text = $"Screws: {materials["Screws"]}";
    }
}