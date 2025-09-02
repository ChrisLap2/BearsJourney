using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;

public class InventoryCanvasSetup : MonoBehaviour
{
    [Header("UI References")]
    public GameObject fishInventoryPanel;
    public Button closeButton;
    public Button openInventoryButton;
    public Button sellAllButton;
    public Transform fishListContainer;
    public GameObject fishItemPrefab;

    [Header("Text Display")]
    public Text capacityText;
    public Text weightText;
    public Text coinsText;
    public Text totalValueText;

    [Header("Material UI")]
    public Text woodText;
    public Text metalText;
    public Text screwsText;
    public Text nailsText;
    public Text fabricText;
    public Text goldText;
    public Text diamondText;

    [Header("Special Effects")]
    public GameObject ultraRareEffectPrefab;
    public Image rarityGlow;
    public float glowDuration = 2f;
    public AudioClip ultraRareSound;
    public GameObject weightWarningPanel;

    // Reference to data manager
    private EnhancedInventoryManager inventoryManager;
    private List<GameObject> fishUIItems = new List<GameObject>();
    private BoatController boatController;

    public bool isInventoryOpen { get; private set; } = false;
    private AudioSource audioSource;

    void Start()
    {
        Debug.Log("InventoryCanvasSetup Start() called!");

        // Find managers
        inventoryManager = FindObjectOfType<EnhancedInventoryManager>();
        boatController = FindObjectOfType<BoatController>();

        // Setup audio
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        // Hide panel at start
        if (fishInventoryPanel != null)
            fishInventoryPanel.SetActive(false);

        // Setup buttons
        if (closeButton != null)
            closeButton.onClick.AddListener(CloseInventory);

        if (openInventoryButton != null)
            openInventoryButton.onClick.AddListener(ToggleInventory);

        if (sellAllButton != null)
            sellAllButton.onClick.AddListener(OnSellAllClicked);

        // Subscribe to inventory events
        EnhancedInventoryManager.OnInventoryChanged += RefreshInventoryUI;
        EnhancedInventoryManager.OnWeightLimitReached += ShowWeightWarning;

        // Initial update
        RefreshInventoryUI();
    }

    void OnDestroy()
    {
        // Unsubscribe from events
        EnhancedInventoryManager.OnInventoryChanged -= RefreshInventoryUI;
        EnhancedInventoryManager.OnWeightLimitReached -= ShowWeightWarning;
    }

    public void ToggleInventory()
    {
        isInventoryOpen = !isInventoryOpen;

        if (fishInventoryPanel != null)
        {
            fishInventoryPanel.SetActive(isInventoryOpen);

            // NO PAUSE - Keep game running
            Time.timeScale = 1f;

            // Notify boat controller
            if (boatController != null)
            {
                boatController.SetInventoryState(isInventoryOpen);
            }

            // Update display when opening
            if (isInventoryOpen)
            {
                RefreshInventoryUI();
            }

            // Update button text
            UpdateInventoryButtonText(isInventoryOpen ? "Close" : "Inventory");
        }
    }

    public void CloseInventory()
    {
        isInventoryOpen = false;
        if (fishInventoryPanel != null)
            fishInventoryPanel.SetActive(false);

        Time.timeScale = 1f;

        // Notify boat controller
        if (boatController != null)
        {
            boatController.SetInventoryState(false);
        }

        UpdateInventoryButtonText("Inventory");
    }

    public void OpenInventory()
    {
        Debug.Log("OpenInventory called!");
        isInventoryOpen = true;

        if (fishInventoryPanel != null)
        {
            fishInventoryPanel.SetActive(true);
            RefreshInventoryUI();
        }

        // NO PAUSE - Keep game running
        Time.timeScale = 1f;

        // Notify boat controller
        if (boatController != null)
        {
            boatController.SetInventoryState(true);
        }

        UpdateInventoryButtonText("Close");
    }

    void UpdateInventoryButtonText(string text)
    {
        if (openInventoryButton != null)
        {
            // Try Text component first
            var buttonText = openInventoryButton.GetComponentInChildren<Text>();
            if (buttonText != null)
            {
                buttonText.text = text;
            }
            else
            {
                // Try TextMeshPro component
                var tmpText = openInventoryButton.GetComponentInChildren<TextMeshProUGUI>();
                if (tmpText != null)
                {
                    tmpText.text = text;
                }
            }
        }
    }

    public void RefreshInventoryUI()
    {
        if (inventoryManager == null) return;

        // Update capacity and weight
        if (capacityText != null)
            capacityText.text = $"Fish: {inventoryManager.caughtFishList.Count}";

        if (weightText != null)
        {
            weightText.text = $"Weight: {inventoryManager.currentWeight:F1}/{inventoryManager.maxWeight}kg";

            // Change color based on weight
            float percentage = inventoryManager.currentWeight / inventoryManager.maxWeight;
            if (percentage > 0.8f)
                weightText.color = Color.red;
            else if (percentage > 0.6f)
                weightText.color = Color.yellow;
            else
                weightText.color = Color.white;
        }

        // FIXED: Calculate total value from caught fish list
        int totalInventoryValue = 0;
        foreach (var caughtFish in inventoryManager.caughtFishList)
        {
            // Add fish base price
            totalInventoryValue += caughtFish.fishData.sellPrice;
            
            // Add material prices if any
            if (caughtFish.materials != null)
            {
                foreach (var mat in caughtFish.materials)
                {
                    totalInventoryValue += mat.material.sellPrice * mat.amount;
                }
            }
        }

        // Update coins text with calculated total
        if (coinsText != null)
        {
            coinsText.text = $"{totalInventoryValue}";
            Debug.Log($"Updated coins display: {totalInventoryValue}");
        }

        // Also show in total value text if different
        if (totalValueText != null)
        {
            totalValueText.text = $"Value: {totalInventoryValue}";
        }

        // Update materials
        UpdateMaterialsDisplay();

        // Refresh fish list
        RefreshFishList();
    }

    void RefreshFishList()
    {
        // Clear old fish UI items
        foreach (var item in fishUIItems)
        {
            if (item != null)
                Destroy(item);
        }
        fishUIItems.Clear();

        // Create new fish UI items
        if (fishListContainer != null && fishItemPrefab != null && inventoryManager != null)
        {
            for (int i = 0; i < inventoryManager.caughtFishList.Count; i++)
            {
                GameObject fishUI = Instantiate(fishItemPrefab, fishListContainer);
                FishItemUI fishScript = fishUI.GetComponent<FishItemUI>();

                if (fishScript != null)
                {
                    // Setup the fish item - use CaughtFish
                    fishScript.SetupFishItem(inventoryManager.caughtFishList[i], inventoryManager, this);

                    // Setup drop button
                    int index = i;
                    Button dropButton = fishUI.transform.Find("DropButton")?.GetComponent<Button>();
                    if (dropButton != null)
                    {
                        dropButton.onClick.RemoveAllListeners();
                        dropButton.onClick.AddListener(() => OnDropFish(index));
                    }

                    // Setup sell button
                    Button sellButton = fishUI.transform.Find("SellButton")?.GetComponent<Button>();
                    if (sellButton != null)
                    {
                        sellButton.onClick.RemoveAllListeners();
                        sellButton.onClick.AddListener(() => OnSellFish(index));
                    }
                }

                fishUIItems.Add(fishUI);
            }

            Debug.Log($"Created {fishUIItems.Count} fish items in UI");
        }
    }

    void UpdateMaterialsDisplay()
    {
        if (inventoryManager == null) return;

        // Get material counts from inventory manager
        var materials = inventoryManager.GetMaterialCounts();

        // Update each material text
        if (woodText != null)
            woodText.text = GetMaterialCount(materials, "Wood").ToString();

        if (metalText != null)
            metalText.text = GetMaterialCount(materials, "Metal").ToString();

        if (screwsText != null)
            screwsText.text = GetMaterialCount(materials, "Screws").ToString();

        if (nailsText != null)
            nailsText.text = GetMaterialCount(materials, "Nails").ToString();

        if (fabricText != null)
            fabricText.text = GetMaterialCount(materials, "Fabric").ToString();

        if (goldText != null)
            goldText.text = GetMaterialCount(materials, "Gold").ToString();

        if (diamondText != null)
            diamondText.text = GetMaterialCount(materials, "Diamond").ToString();
    }

    int GetMaterialCount(Dictionary<string, int> materials, string materialName)
    {
        if (materials != null && materials.ContainsKey(materialName))
            return materials[materialName];
        return 0;
    }

    // Button callbacks
    void OnDropFish(int index)
    {
        if (inventoryManager != null && index < inventoryManager.caughtFishList.Count)
        {
            inventoryManager.DropFish(index);
            RefreshInventoryUI(); // Refresh immediately after drop
        }
        
        // Ensure no pause
        Time.timeScale = 1f;
    }

    void OnSellFish(int index)
    {
        if (inventoryManager != null && index < inventoryManager.caughtFishList.Count)
        {
            // Get the fish before selling
            var fish = inventoryManager.caughtFishList[index];
            int sellPrice = fish.fishData.sellPrice;
            
            // Add material prices
            if (fish.materials != null)
            {
                foreach (var mat in fish.materials)
                {
                    sellPrice += mat.material.sellPrice * mat.amount;
                }
            }
            
            // Add to actual coins
            inventoryManager.totalCoins += sellPrice;
            
            // Remove the fish
            inventoryManager.RemoveFish(index);
            
            Debug.Log($"Sold fish for {sellPrice} coins. Total coins now: {inventoryManager.totalCoins}");
            
            RefreshInventoryUI(); // Refresh immediately after sell
        }
        
        // Ensure no pause
        Time.timeScale = 1f;
    }

    void OnSellAllClicked()
    {
        if (inventoryManager != null)
        {
            // Calculate total sale value
            int totalSale = 0;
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
            
            // Add to coins
            inventoryManager.totalCoins += totalSale;
            
            // Clear inventory
            inventoryManager.caughtFishList.Clear();
            inventoryManager.currentWeight = 0f;
            
            Debug.Log($"Sold all fish for {totalSale} coins. Total coins now: {inventoryManager.totalCoins}");
            
            RefreshInventoryUI(); // Refresh immediately
        }
        
        // Ensure no pause
        Time.timeScale = 1f;
    }

    // Special effects
    public void ShowWeightWarning()
    {
        if (weightWarningPanel != null)
        {
            weightWarningPanel.SetActive(true);
            Invoke("HideWeightWarning", 3f);
        }
        else
        {
            // Create temporary warning
            GameObject warning = new GameObject("WeightWarning");
            warning.transform.SetParent(fishInventoryPanel.transform);

            Text warningText = warning.AddComponent<Text>();
            warningText.text = "WEIGHT LIMIT!\nCannot carry more!\nSell or drop some fish!";
            warningText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            warningText.fontSize = 30;
            warningText.color = Color.red;
            warningText.alignment = TextAnchor.MiddleCenter;

            RectTransform rect = warning.GetComponent<RectTransform>();
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(400, 150);

            Destroy(warning, 3f);
        }
    }

    void HideWeightWarning()
    {
        if (weightWarningPanel != null)
            weightWarningPanel.SetActive(false);
    }

    public void ShowUltraRareNotification(MaterialReward reward)
    {
        Debug.Log($"UI: ULTRA RARE! {reward.material.materialNameGreek} x{reward.amount}!");

        // Show glow effect
        if (rarityGlow != null)
        {
            rarityGlow.gameObject.SetActive(true);
            rarityGlow.color = new Color(1f, 0f, 1f, 0.5f);
            Invoke("HideRarityGlow", glowDuration);
        }

        // Spawn effect prefab
        if (ultraRareEffectPrefab != null)
        {
            GameObject effect = Instantiate(ultraRareEffectPrefab, transform.position, Quaternion.identity);
            effect.transform.SetParent(fishInventoryPanel.transform);
            effect.transform.localPosition = Vector3.zero;
            Destroy(effect, 3f);
        }

        // Play sound
        if (ultraRareSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(ultraRareSound);
        }
    }

    void HideRarityGlow()
    {
        if (rarityGlow != null)
            rarityGlow.gameObject.SetActive(false);
    }

    void Update()
    {
        // Keyboard shortcut for inventory (I key)
        if (Input.GetKeyDown(KeyCode.I))
        {
            ToggleInventory();
        }

        // ESC to close if open
        if (Input.GetKeyDown(KeyCode.Escape) && isInventoryOpen)
        {
            CloseInventory();
        }
        
        // Anti-pause safety check
        if (Time.timeScale != 1f && !Input.GetKey(KeyCode.Escape))
        {
            Time.timeScale = 1f;
        }
    }
}