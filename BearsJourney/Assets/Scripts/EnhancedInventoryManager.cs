using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;
using System.Collections.Generic;

[System.Serializable]
public class CaughtFish
{
    public FishData fishData;
    public float caughtTime;
    public List<MaterialReward> materials;

    public CaughtFish(FishData data, List<MaterialReward> mats = null)
    {
        fishData = data;
        caughtTime = Time.time;
        materials = mats ?? new List<MaterialReward>();
    }
}

public class EnhancedInventoryManager : MonoBehaviour
{
    [Header("Inventory Settings")]
    public float maxWeight = 50f;  // Only weight limit matters
    public int maxCapacity = 999;
    
    [Header("Current Inventory")]
    public List<CaughtFish> caughtFishList = new List<CaughtFish>();
    public float currentWeight = 0f;
    public int totalCoins = 0;
    
    [Header("UI References")]
    public GameObject inventoryCanvas;
    public Transform fishListContainer;
    public GameObject fishItemPrefab;
    public Button inventoryButton;
    public Button closeInventoryButton;
    public Text capacityText;
    public Text weightText;
    public Text coinsText;
    
    [Header("Material UI")]
    public Text woodText;
    public Text metalText;
    public Text screwsText;
    public Text nailsText;
    public Text fabricText;
    public Text goldText;
    public Text diamondText;
    
    [Header("Rarity Effects")]
    public Image rarityGlow;
    public float glowDuration = 2f;
    public GameObject ultraRareEffectPrefab;
    public AudioClip ultraRareSound;
    
    // Reference to InventoryCanvasSetup for UI updates
    private InventoryCanvasSetup inventoryCanvasSetup;

    // 🔹 Events για UI updates
    public static System.Action OnInventoryChanged;
    public static System.Action OnWeightLimitReached;
    public static System.Action<FishData> OnFishAdded;
    public static System.Action<FishData> OnFishRemoved;
    public static System.Action<int> OnAllFishSold;

    // 🔹 Property για backward compatibility
    public int coins => totalCoins;
    
    void Start()
    {
        // Find InventoryCanvasSetup
        inventoryCanvasSetup = FindObjectOfType<InventoryCanvasSetup>();
        
        if (inventoryCanvas != null)
            inventoryCanvas.SetActive(false);
            
        if (inventoryButton != null)
            inventoryButton.onClick.AddListener(ToggleInventory);
            
        if (closeInventoryButton != null)
            closeInventoryButton.onClick.AddListener(CloseInventory);
            
        UpdateInventoryUI();
    }
    
    public bool AddFish(FishData fish, List<MaterialReward> materials = null)
    {
        // Only check weight limit
        if (currentWeight + fish.weight > maxWeight)
        {
            Debug.LogWarning($"Too heavy! Cannot add {fish.fishNameGreek} ({fish.weight}kg). Current: {currentWeight:F1}/{maxWeight}kg");
            ShowWeightWarning();
            OnWeightLimitReached?.Invoke(); // 🔹 Event
            return false;
        }
        
        // Warning if getting close to limit
        float remainingCapacity = maxWeight - currentWeight;
        if (remainingCapacity < 10f && remainingCapacity > fish.weight)
        {
            Debug.LogWarning($"⚠️ Warning: Only {remainingCapacity:F1}kg remaining!");
        }
        
        // Add the fish
        CaughtFish newCatch = new CaughtFish(fish, materials);
        caughtFishList.Add(newCatch);
        currentWeight += fish.weight;
        
        // Check for ultra-rare materials
        if (materials != null)
        {
            foreach (var mat in materials)
            {
                if (mat.wasUltraRare)
                {
                    ShowUltraRareEffect(mat);
                }
            }
        }
        
        Debug.Log($"Added {fish.fishNameGreek} to inventory! Total fish: {caughtFishList.Count}, Weight: {currentWeight:F1}/{maxWeight}kg");
        
        UpdateInventoryUI();
        OnFishAdded?.Invoke(fish);       // 🔹 Event
        OnInventoryChanged?.Invoke();    // 🔹 Event
        return true;
    }
    
    public void DropFish(int index)
    {
        if (index >= 0 && index < caughtFishList.Count)
        {
            CaughtFish droppedFish = caughtFishList[index];
            
            Debug.Log($"Dropping {droppedFish.fishData.fishNameGreek} - Weight: {droppedFish.fishData.weight}kg");
            
            // Remove weight
            currentWeight -= droppedFish.fishData.weight;
            currentWeight = Mathf.Max(0f, currentWeight); // Ensure non-negative
            
            // Remove from list
            caughtFishList.RemoveAt(index);
            
            // Update UI
            UpdateInventoryUI();
            
            // Refresh the inventory display if it's open
            if (inventoryCanvasSetup != null)
            {
                inventoryCanvasSetup.RefreshInventoryUI();
            }
            
            Debug.Log($"Fish dropped! Remaining fish: {caughtFishList.Count}, Weight: {currentWeight:F1}/{maxWeight}kg");
        }
        else
        {
            Debug.LogError($"Invalid fish index: {index}. List count: {caughtFishList.Count}");
        }
    }
    
    public void RemoveFish(int index)
    {
        if (index >= 0 && index < caughtFishList.Count)
        {
            CaughtFish fish = caughtFishList[index];
            currentWeight -= fish.fishData.weight;
            caughtFishList.RemoveAt(index);
            UpdateInventoryUI();
            OnFishRemoved?.Invoke(fish.fishData);    // 🔹 Event
            OnInventoryChanged?.Invoke();            // 🔹 Event
        }
    }
    
    public void SellFish(int index)
    {
        if (index >= 0 && index < caughtFishList.Count)
        {
            CaughtFish fish = caughtFishList[index];
            int sellPrice = fish.fishData.sellPrice;
            
            // Add material prices
            if (fish.materials != null)
            {
                foreach (var mat in fish.materials)
                {
                    sellPrice += mat.material.sellPrice * mat.amount;
                }
            }
            
            totalCoins += sellPrice;
            Debug.Log($"Sold {fish.fishData.fishNameGreek} for {sellPrice} coins!");
            
            RemoveFish(index);
            UpdateInventoryUI();
        }
    }
    
    public void SellAllFish()
    {
        int totalSale = 0;
        
        foreach (var fish in caughtFishList)
        {
            int fishPrice = fish.fishData.sellPrice;
            
            // Add material prices
            if (fish.materials != null)
            {
                foreach (var mat in fish.materials)
                {
                    fishPrice += mat.material.sellPrice * mat.amount;
                }
            }
            
            totalSale += fishPrice;
        }
        
        totalCoins += totalSale;
        Debug.Log($"Sold all fish for {totalSale} coins! Total: {totalCoins}");
        
        caughtFishList.Clear();
        currentWeight = 0f;
        UpdateInventoryUI();
        OnAllFishSold?.Invoke(totalSale); // 🔹 Event
        OnInventoryChanged?.Invoke();     // 🔹 Event
    }

    // 🔹 Νέα μέθοδος: Συνολική αξία inventory
    public int GetTotalInventoryValue()
    {
        int totalValue = 0;
        
        foreach (var fish in caughtFishList)
        {
            totalValue += fish.fishData.sellPrice;
            
            if (fish.materials != null)
            {
                foreach (var mat in fish.materials)
                {
                    totalValue += mat.material.sellPrice * mat.amount;
                }
            }
        }
        return totalValue;
    }

    // 🔹 Νέα μέθοδος: Count για συγκεκριμένο υλικό
    public int GetMaterialCount(string materialName)
    {
        var materials = GetMaterialCounts();
        if (materials.ContainsKey(materialName))
            return materials[materialName];
        return 0;
    }
    
    public Dictionary<string, int> GetMaterialCounts()
    {
        Dictionary<string, int> materialCounts = new Dictionary<string, int>();
        
        // Initialize all material types to 0
        materialCounts["Wood"] = 0;
        materialCounts["Metal"] = 0;
        materialCounts["Screws"] = 0;
        materialCounts["Nails"] = 0;
        materialCounts["Fabric"] = 0;
        materialCounts["Gold"] = 0;
        materialCounts["Diamond"] = 0;
        materialCounts["Crystal"] = 0;
        materialCounts["Cosmic Dust"] = 0;
        materialCounts["Dragon Core"] = 0;
        
        // Count materials from all caught fish
        foreach (var caughtFish in caughtFishList)
        {
            if (caughtFish.materials != null)
            {
                foreach (var materialReward in caughtFish.materials)
                {
                    string materialName = materialReward.material.materialName;
                    
                    if (materialCounts.ContainsKey(materialName))
                    {
                        materialCounts[materialName] += materialReward.amount;
                    }
                    else
                    {
                        materialCounts[materialName] = materialReward.amount;
                    }
                }
            }
        }
        
        return materialCounts;
    }
    
    void UpdateInventoryUI()
    {
        // Update capacity text - now just a counter
        if (capacityText != null)
            capacityText.text = $"Fish: {caughtFishList.Count}";
            
        // Update weight text
        if (weightText != null)
        {
            weightText.text = $"Weight: {currentWeight:F1}/{maxWeight}kg";
            if (currentWeight > maxWeight * 0.8f)
                weightText.color = Color.red;
            else if (currentWeight > maxWeight * 0.6f)
                weightText.color = Color.yellow;
            else
                weightText.color = Color.white;
        }
            
        if (coinsText != null)
            coinsText.text = $"{totalCoins}";
            
        UpdateMaterialTexts();
        
        if (inventoryCanvas != null && inventoryCanvas.activeSelf)
        {
            RefreshFishList();
        }
    }
    
    void UpdateMaterialTexts()
    {
        var materials = GetMaterialCounts();
        
        if (woodText != null)
            woodText.text = materials["Wood"].ToString();
        if (metalText != null)
            metalText.text = materials["Metal"].ToString();
        if (screwsText != null)
            screwsText.text = materials["Screws"].ToString();
        if (nailsText != null)
            nailsText.text = materials["Nails"].ToString();
        if (fabricText != null)
            fabricText.text = materials["Fabric"].ToString();
        if (goldText != null)
            goldText.text = materials["Gold"].ToString();
        if (diamondText != null)
            diamondText.text = materials["Diamond"].ToString();
    }
    
    void RefreshFishList()
    {
        foreach (Transform child in fishListContainer)
        {
            Destroy(child.gameObject);
        }
        
        for (int i = 0; i < caughtFishList.Count; i++)
        {
            GameObject fishUI = Instantiate(fishItemPrefab, fishListContainer);
            FishItemUI fishScript = fishUI.GetComponent<FishItemUI>();
            
            if (fishScript != null)
            {
                fishScript.SetupFishItem(caughtFishList[i]);
                
                int index = i;
                Button sellButton = fishUI.GetComponentInChildren<Button>();
                if (sellButton != null)
                {
                    sellButton.onClick.AddListener(() => SellFish(index));
                }
            }
        }
    }
    
    public void ToggleInventory()
    {
        if (inventoryCanvas != null)
        {
            bool isActive = !inventoryCanvas.activeSelf;
            inventoryCanvas.SetActive(isActive);
            
            if (isActive)
            {
                UpdateInventoryUI();
                RefreshFishList();
                Time.timeScale = 0f;
            }
            else
            {
                Time.timeScale = 1f;
            }
        }
    }
    
    public void CloseInventory()
    {
        if (inventoryCanvas != null)
        {
            inventoryCanvas.SetActive(false);
            Time.timeScale = 1f;
        }
    }
    
    void ShowWeightWarning()
    {
        if (inventoryCanvas != null)
        {
            GameObject warning = new GameObject("WeightWarning");
            warning.transform.SetParent(inventoryCanvas.transform);
            
            Text warningText = warning.AddComponent<Text>();
            warningText.text = "WEIGHT LIMIT!\nCannot carry more!\nSell some fish!";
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
    
    void ShowUltraRareEffect(MaterialReward reward)
    {
        Debug.Log($"ULTRA RARE! {reward.material.materialNameGreek} x{reward.amount}!");
        
        if (rarityGlow != null)
        {
            rarityGlow.gameObject.SetActive(true);
            rarityGlow.color = new Color(1f, 0f, 1f, 0.5f);
            Invoke("HideRarityGlow", glowDuration);
        }
        
        if (ultraRareEffectPrefab != null)
        {
            GameObject effect = Instantiate(ultraRareEffectPrefab, transform.position, Quaternion.identity);
            Destroy(effect, 3f);
        }
        
        if (ultraRareSound != null)
        {
            AudioSource.PlayClipAtPoint(ultraRareSound, transform.position);
        }
        
        #if UNITY_ANDROID || UNITY_IOS
        Handheld.Vibrate();
        #endif
    }
    
    void HideRarityGlow()
    {
        if (rarityGlow != null)
            rarityGlow.gameObject.SetActive(false);
    }
    
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.T))
        {
            FishData testFish = new FishData("Test", "Τεστ", 999, 1, FishRarity.Common, 1f, 10);
            AddFish(testFish);
        }
    }
}
