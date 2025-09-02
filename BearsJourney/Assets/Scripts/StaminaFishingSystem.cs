using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class StaminaFishingSystem : MonoBehaviour
{
    [Header("Stamina Settings")]
    public float maxStamina = 100f;
    public float currentStamina;
    public float staminaDrainRate = 10f;
    public float staminaBoostPerTap = 5f;
    public float staminaRegenRate = 20f;
    public float regenDelay = 2f;

    [Header("Pulling Settings")]
    public float pullSpeed = 15f;
    public float pullResistance = 5f;
    public float pullProgress = 0f;
    public float maxPullProgress = 100f;

    [Header("UI Elements")]
    public Slider staminaBar;
    public Text staminaText;
    public Text progressText;
    public GameObject tapPrompt;

    [Header("Fish Settings")]
    private FishData currentFish;
    private float fishStrength;
    private float currentDepth;

    [Header("State")]
    public bool isFishingActive = false;
    public bool fishCaught = false;
    private bool canRegenStamina = false;
    private float regenTimer = 0f;
    private bool allowTapping = true;
    
    // Store coroutine reference
    private Coroutine fishingCoroutine = null;

    // References
    private BoatController boatController;
    private InventoryCanvasSetup inventoryCanvas;
    private SimpleCastButton castButton;

    void Start()
    {
        currentStamina = maxStamina;
        UpdateUI();
        
        boatController = FindObjectOfType<BoatController>();
        inventoryCanvas = FindObjectOfType<InventoryCanvasSetup>();
        castButton = FindObjectOfType<SimpleCastButton>();
        
        if (staminaBar != null)
        {
            staminaBar.maxValue = maxStamina;
            staminaBar.value = currentStamina;
        }
        
        // Make sure UI is hidden at start
        HideUI();
    }

    public void StartFishing(float depth, FishData fish)
    {
        if (fish == null)
        {
            Debug.LogError("Cannot start fishing with null fish!");
            return;
        }

        currentFish = fish;
        currentDepth = depth;
        fishStrength = CalculateFishStrength(fish, depth);
        
        isFishingActive = true;
        fishCaught = false;
        pullProgress = 0f;
        currentStamina = maxStamina;
        canRegenStamina = false;
        regenTimer = 0f;
        allowTapping = true;

        // Lock boat movement
        if (boatController != null)
        {
            boatController.StartFishing();
        }

        ShowUI();

        Debug.Log($"Started fishing: {fish.fishNameGreek} at {depth}m depth");
        Debug.Log($"Fish strength: {fishStrength}, Drain rate: {staminaDrainRate * fishStrength}");

        // Stop any existing coroutine before starting new one
        if (fishingCoroutine != null)
        {
            StopCoroutine(fishingCoroutine);
        }
        fishingCoroutine = StartCoroutine(FishingMinigame());
    }

    float CalculateFishStrength(FishData fish, float depth)
    {
        float baseStrength = 1f;
        
        switch(fish.rarity)
        {
            case FishRarity.Common:
                baseStrength = 0.8f;
                break;
            case FishRarity.Uncommon:
                baseStrength = 1.0f;
                break;
            case FishRarity.Rare:
                baseStrength = 1.3f;
                break;
            case FishRarity.Epic:
                baseStrength = 1.6f;
                break;
            case FishRarity.Legendary:
                baseStrength = 2.0f;
                break;
            case FishRarity.Mythic:
                baseStrength = 2.5f;
                break;
        }

        float depthMultiplier = 1f + (depth / 30f) * 0.5f;
        
        return baseStrength * depthMultiplier;
    }

    public void OnTapHelp()
    {
        if (!isFishingActive || !allowTapping) return;
        
        // Block tapping if inventory is open
        if (inventoryCanvas != null && inventoryCanvas.isInventoryOpen) return;
        
        // Block tapping if cast button is being held
        if (castButton != null && castButton.IsHoldingButton) return;

        currentStamina = Mathf.Min(currentStamina + staminaBoostPerTap, maxStamina);
        
        canRegenStamina = false;
        regenTimer = 0f;
        
        Debug.Log($"TAP! Stamina boosted to {currentStamina:F1}");
    }

    void Update()
    {
        if (!isFishingActive) return;

        // Check if inventory is open - pause fishing mechanics
        if (inventoryCanvas != null && inventoryCanvas.isInventoryOpen)
        {
            allowTapping = false;
            return;
        }
        else
        {
            allowTapping = true;
        }

        // Stamina regen logic
        if (!canRegenStamina)
        {
            regenTimer += Time.deltaTime;
            if (regenTimer >= regenDelay)
            {
                canRegenStamina = true;
                regenTimer = 0f;
            }
        }
        else
        {
            currentStamina = Mathf.Min(currentStamina + staminaRegenRate * Time.deltaTime, maxStamina);
        }

        UpdateUI();
    }

    IEnumerator FishingMinigame()
    {
        Debug.Log("Fishing minigame started!");

        while (isFishingActive && pullProgress < maxPullProgress && currentStamina > 0)
        {
            // Pause if inventory is open
            if (inventoryCanvas != null && inventoryCanvas.isInventoryOpen)
            {
                yield return null;
                continue;
            }

            // Drain stamina based on fish strength
            float drainAmount = staminaDrainRate * fishStrength * Time.deltaTime;
            currentStamina = Mathf.Max(0, currentStamina - drainAmount);

            // Calculate pull speed based on stamina
            float staminaPercent = currentStamina / maxStamina;
            float effectivePullSpeed = pullSpeed * staminaPercent;

            // Apply resistance based on fish strength
            float resistance = pullResistance * fishStrength;

            // Update progress
            float progressDelta = (effectivePullSpeed - resistance) * Time.deltaTime;
            pullProgress = Mathf.Clamp(pullProgress + progressDelta, 0, maxPullProgress);

            // Check win/lose conditions
            if (pullProgress >= maxPullProgress)
            {
                fishCaught = true;
                break;
            }

            if (currentStamina <= 0)
            {
                fishCaught = false;
                break;
            }

            UpdateUI();
            yield return null;
        }

        // Fishing complete
        StopFishing();
    }

    public void StopFishing()
    {
        isFishingActive = false;
        allowTapping = false;
        fishingCoroutine = null;

        HideUI();

        // Don't call boatController.StopFishing() here!
        // EnhancedFishingController will handle cleanup

        if (fishCaught)
        {
            Debug.Log($"FISH CAUGHT! {currentFish.fishNameGreek}");
        }
        else
        {
            Debug.Log("Fish escaped!");
        }

        // Reset for next fishing
        currentStamina = maxStamina;
        pullProgress = 0f;
        currentFish = null;

        Debug.Log("Stopped fishing!");
    }

    public void ForceStop()
    {
        Debug.Log("[StaminaSystem] ForceStop called!");
        
        // Stop the coroutine immediately
        if (fishingCoroutine != null)
        {
            StopCoroutine(fishingCoroutine);
            fishingCoroutine = null;
        }
        
        // Stop all coroutines just to be safe
        StopAllCoroutines();
        
        // Reset everything
        isFishingActive = false;
        allowTapping = false;
        fishCaught = false;
        currentFish = null;
        
        // Reset values
        currentStamina = maxStamina;
        pullProgress = 0f;
        canRegenStamina = false;
        regenTimer = 0f;
        
        // Hide all UI
        HideUI();
        
        Debug.Log("[StaminaSystem] Force stopped - all UI hidden!");
    }

    void ShowUI()
    {
        if (tapPrompt != null)
            tapPrompt.SetActive(true);
            
        if (staminaBar != null)
            staminaBar.gameObject.SetActive(true);
            
        if (staminaText != null)
            staminaText.gameObject.SetActive(true);
            
        if (progressText != null)
            progressText.gameObject.SetActive(true);
    }

    void HideUI()
    {
        if (tapPrompt != null)
            tapPrompt.SetActive(false);
            
        if (staminaBar != null)
            staminaBar.gameObject.SetActive(false);
            
        if (staminaText != null)
            staminaText.gameObject.SetActive(false);
            
        if (progressText != null)
            progressText.gameObject.SetActive(false);
    }

    void UpdateUI()
    {
        if (!isFishingActive) return;
        
        if (staminaBar != null)
        {
            staminaBar.value = currentStamina;
        }

        if (staminaText != null)
        {
            staminaText.text = $"Stamina: {currentStamina:F0}/{maxStamina}";
            
            if (currentStamina < maxStamina * 0.3f)
                staminaText.color = Color.red;
            else if (currentStamina < maxStamina * 0.6f)
                staminaText.color = Color.yellow;
            else
                staminaText.color = Color.green;
        }

        if (progressText != null)
        {
            progressText.text = $"Progress: {pullProgress:F0}%";
            
            if (pullProgress > 75)
                progressText.color = Color.green;
            else if (pullProgress > 40)
                progressText.color = Color.yellow;
            else
                progressText.color = Color.white;
        }
    }

    void OnGUI()
    {
        if (!isFishingActive) return;

        // Don't show UI if inventory is open
        if (inventoryCanvas != null && inventoryCanvas.isInventoryOpen) return;

        // Visual stamina bar on screen
        float barWidth = 400;
        float barHeight = 30;
        float x = (Screen.width - barWidth) / 2;
        float y = Screen.height - 150;

        // Background
        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(x - 2, y - 2, barWidth + 4, barHeight + 4), Texture2D.whiteTexture);

        // Stamina bar
        float staminaPercent = currentStamina / maxStamina;
        if (staminaPercent < 0.3f)
            GUI.color = Color.red;
        else if (staminaPercent < 0.6f)
            GUI.color = Color.yellow;
        else
            GUI.color = Color.green;

        GUI.DrawTexture(new Rect(x, y, barWidth * staminaPercent, barHeight), Texture2D.whiteTexture);

        // Progress bar
        y -= 40;
        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(x - 2, y - 2, barWidth + 4, barHeight + 4), Texture2D.whiteTexture);

        float progressPercent = pullProgress / maxPullProgress;
        GUI.color = new Color(0, 0.5f, 1f);
        GUI.DrawTexture(new Rect(x, y, barWidth * progressPercent, barHeight), Texture2D.whiteTexture);

        // Instructions
        GUI.color = Color.white;
        GUI.skin.label.fontSize = 24;
        GUI.skin.label.alignment = TextAnchor.MiddleCenter;

        string fishInfo = currentFish != null ? 
            $"Catching: {currentFish.fishNameGreek} ({currentFish.rarity})" : 
            "Catching fish...";

        GUI.Label(new Rect(0, Screen.height - 250, Screen.width, 40), fishInfo);
        
        if (allowTapping)
        {
            GUI.Label(new Rect(0, Screen.height - 210, Screen.width, 40), 
                "TAP/CLICK anywhere to boost stamina!");
        }

        GUI.color = Color.white;
    }
    
    void OnDestroy()
    {
        // Clean up when destroyed
        if (fishingCoroutine != null)
        {
            StopCoroutine(fishingCoroutine);
        }
        StopAllCoroutines();
    }
}