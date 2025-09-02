using UnityEngine;
using UnityEngine.UI;

public class FishItemUI : MonoBehaviour
{
    [Header("UI Elements")]
    public Text fishNameText;
    public Text fishWeightText;
    public Text fishPriceText;
    public Button dropButton;
    public Button sellButton;
    public Image fishIcon;
    public Image rarityBorder;

    [Header("Rarity Colors")]
    public Color commonColor = Color.white;
    public Color uncommonColor = Color.green;
    public Color rareColor = Color.blue;
    public Color epicColor = new Color(0.5f, 0f, 1f);
    public Color legendaryColor = new Color(1f, 0.8f, 0f);
    public Color mythicColor = Color.red;

    private FishData fishData;
    private CaughtFish caughtFish;
    private EnhancedInventoryManager inventoryManager;
    private InventoryCanvasSetup inventoryUI;

    // Setup for CaughtFish
    public void SetupFishItem(CaughtFish caught)
    {
        caughtFish = caught;
        fishData = caught?.fishData;
        UpdateDisplay();
    }

    // Setup for CaughtFish with managers
    public void SetupFishItem(CaughtFish caught, EnhancedInventoryManager manager, InventoryCanvasSetup ui)
    {
        caughtFish = caught;
        fishData = caught?.fishData;
        inventoryManager = manager;
        inventoryUI = ui;
        UpdateDisplay();
    }

    // Setup for FishData (backward compatibility)
    public void SetupFishItem(FishData data)
    {
        fishData = data;
        UpdateDisplay();
    }

    // Setup for FishData with managers
    public void SetupFishItem(FishData data, EnhancedInventoryManager manager, InventoryCanvasSetup ui)
    {
        fishData = data;
        inventoryManager = manager;
        inventoryUI = ui;
        UpdateDisplay();
    }

    // Alias methods for compatibility
    public void SetupFish(CaughtFish caught, EnhancedInventoryManager manager, InventoryCanvasSetup ui)
    {
        SetupFishItem(caught, manager, ui);
    }

    public void SetupFish(FishData data, EnhancedInventoryManager manager, InventoryCanvasSetup ui)
    {
        SetupFishItem(data, manager, ui);
    }

    void UpdateDisplay()
    {
        if (fishData == null) 
        {
            Debug.LogWarning("FishItemUI: FishData is null!");
            return;
        }

        // Update fish name
        if (fishNameText != null)
        {
            fishNameText.text = fishData.fishNameGreek;
            fishNameText.color = GetRarityColor(fishData.rarity);
        }
        else
        {
            // Try to find by name if not assigned
            Transform nameTransform = transform.Find("FishName");
            if (nameTransform == null) nameTransform = transform.Find("NameText");
            if (nameTransform == null) nameTransform = transform.Find("Name");
            
            if (nameTransform != null)
            {
                fishNameText = nameTransform.GetComponent<Text>();
                if (fishNameText != null)
                {
                    fishNameText.text = fishData.fishNameGreek;
                    fishNameText.color = GetRarityColor(fishData.rarity);
                }
            }
        }

        // Update weight - FIXED
        if (fishWeightText != null)
        {
            fishWeightText.text = $"{fishData.weight:F1} kg";
        }
        else
        {
            // Try to find weight text by name
            Transform weightTransform = transform.Find("WeightText");
            if (weightTransform == null) weightTransform = transform.Find("Weight");
            if (weightTransform == null) weightTransform = transform.Find("FishWeight");
            
            if (weightTransform != null)
            {
                fishWeightText = weightTransform.GetComponent<Text>();
                if (fishWeightText != null)
                {
                    fishWeightText.text = $"{fishData.weight:F1} kg";
                }
            }
        }

        // Update price - FIXED with material calculation
        int totalPrice = fishData.sellPrice;
        
        // Add material prices if available
        if (caughtFish != null && caughtFish.materials != null)
        {
            foreach (var mat in caughtFish.materials)
            {
                totalPrice += mat.material.sellPrice * mat.amount;
            }
        }
        
        if (fishPriceText != null)
        {
            fishPriceText.text = $"{totalPrice} coins";
        }
        else
        {
            // Try to find price text by name
            Transform priceTransform = transform.Find("PriceText");
            if (priceTransform == null) priceTransform = transform.Find("Price");
            if (priceTransform == null) priceTransform = transform.Find("FishPrice");
            if (priceTransform == null) priceTransform = transform.Find("Value");
            if (priceTransform == null) priceTransform = transform.Find("Coins");
            
            if (priceTransform != null)
            {
                fishPriceText = priceTransform.GetComponent<Text>();
                if (fishPriceText != null)
                {
                    fishPriceText.text = $"{totalPrice} coins";
                }
            }
        }

        // Update icon
        if (fishIcon != null && fishData.fishSprite != null)
        {
            fishIcon.sprite = fishData.fishSprite;
        }
        else if (fishIcon == null)
        {
            // Try to find icon
            Transform iconTransform = transform.Find("FishIcon");
            if (iconTransform == null) iconTransform = transform.Find("Icon");
            if (iconTransform == null) iconTransform = transform.Find("Image");
            
            if (iconTransform != null)
            {
                fishIcon = iconTransform.GetComponent<Image>();
                if (fishIcon != null && fishData.fishSprite != null)
                {
                    fishIcon.sprite = fishData.fishSprite;
                }
            }
        }

        // Update rarity border
        if (rarityBorder != null)
        {
            rarityBorder.color = GetRarityColor(fishData.rarity);
        }
        else
        {
            // Try to find border
            Transform borderTransform = transform.Find("RarityBorder");
            if (borderTransform == null) borderTransform = transform.Find("Border");
            if (borderTransform == null) borderTransform = transform.Find("Frame");
            
            if (borderTransform != null)
            {
                rarityBorder = borderTransform.GetComponent<Image>();
                if (rarityBorder != null)
                {
                    rarityBorder.color = GetRarityColor(fishData.rarity);
                }
            }
        }

        // Setup drop button
        if (dropButton != null)
        {
            dropButton.onClick.RemoveAllListeners();
            dropButton.onClick.AddListener(OnDropButtonClicked);
        }
        else
        {
            // Try to find drop button
            Transform dropTransform = transform.Find("DropButton");
            if (dropTransform == null) dropTransform = transform.Find("Drop");
            if (dropTransform == null) dropTransform = transform.Find("BtnDrop");
            
            if (dropTransform != null)
            {
                dropButton = dropTransform.GetComponent<Button>();
                if (dropButton != null)
                {
                    dropButton.onClick.RemoveAllListeners();
                    dropButton.onClick.AddListener(OnDropButtonClicked);
                }
            }
        }

        // Setup sell button
        if (sellButton != null)
        {
            sellButton.onClick.RemoveAllListeners();
            sellButton.onClick.AddListener(OnSellButtonClicked);
        }
        else
        {
            // Try to find sell button
            Transform sellTransform = transform.Find("SellButton");
            if (sellTransform == null) sellTransform = transform.Find("Sell");
            if (sellTransform == null) sellTransform = transform.Find("BtnSell");
            
            if (sellTransform != null)
            {
                sellButton = sellTransform.GetComponent<Button>();
                if (sellButton != null)
                {
                    sellButton.onClick.RemoveAllListeners();
                    sellButton.onClick.AddListener(OnSellButtonClicked);
                }
            }
        }

        // Debug log to verify values
        Debug.Log($"FishItemUI Setup: {fishData.fishNameGreek} - Weight: {fishData.weight}kg - Price: {totalPrice} coins");
    }

    Color GetRarityColor(FishRarity rarity)
    {
        switch (rarity)
        {
            case FishRarity.Common:
                return commonColor;
            case FishRarity.Uncommon:
                return uncommonColor;
            case FishRarity.Rare:
                return rareColor;
            case FishRarity.Epic:
                return epicColor;
            case FishRarity.Legendary:
                return legendaryColor;
            case FishRarity.Mythic:
                return mythicColor;
            default:
                return Color.white;
        }
    }

    void OnDropButtonClicked()
    {
        // Prevent pause
        Time.timeScale = 1f;

        if (inventoryManager != null)
        {
            Debug.Log($"Dropping fish: {fishData?.fishNameGreek}");

            // Find the index using CaughtFish
            if (caughtFish != null)
            {
                int fishIndex = inventoryManager.caughtFishList.IndexOf(caughtFish);
                if (fishIndex >= 0)
                {
                    inventoryManager.DropFish(fishIndex);
                }
            }
            else if (fishData != null)
            {
                // Try to find by matching FishData
                for (int i = 0; i < inventoryManager.caughtFishList.Count; i++)
                {
                    if (inventoryManager.caughtFishList[i].fishData == fishData)
                    {
                        inventoryManager.DropFish(i);
                        break;
                    }
                }
            }

            // Refresh UI
            if (inventoryUI != null)
            {
                inventoryUI.RefreshInventoryUI();
            }
        }

        // Ensure no pause
        Time.timeScale = 1f;
    }

    void OnSellButtonClicked()
    {
        // Prevent pause
        Time.timeScale = 1f;

        if (inventoryManager != null && fishData != null)
        {
            Debug.Log($"Selling fish: {fishData.fishNameGreek}");

            // Find the index using CaughtFish
            if (caughtFish != null)
            {
                int fishIndex = inventoryManager.caughtFishList.IndexOf(caughtFish);
                if (fishIndex >= 0)
                {
                    inventoryManager.SellFish(fishIndex);
                }
            }
            else
            {
                // Try to find by matching FishData
                for (int i = 0; i < inventoryManager.caughtFishList.Count; i++)
                {
                    if (inventoryManager.caughtFishList[i].fishData == fishData)
                    {
                        inventoryManager.SellFish(i);
                        break;
                    }
                }
            }

            // Refresh UI
            if (inventoryUI != null)
            {
                inventoryUI.RefreshInventoryUI();
            }
        }

        // Ensure no pause
        Time.timeScale = 1f;
    }

    void Update()
    {
        // Emergency anti-pause check
        if (Time.timeScale != 1f)
        {
            Time.timeScale = 1f;
        }
    }

    // Helper method to display materials (optional)
    public void ShowMaterials()
    {
        if (caughtFish != null && caughtFish.materials != null && caughtFish.materials.Count > 0)
        {
            string matList = "Materials: ";
            foreach (var mat in caughtFish.materials)
            {
                matList += $"{mat.material.materialNameGreek} x{mat.amount}, ";
            }
            Debug.Log(matList);
        }
    }
}