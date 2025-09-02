using UnityEngine;
using UnityEngine.UI;

public class BaseInteraction : MonoBehaviour
{
    [Header("Base Settings")]
    public float interactionDistance = 3f;
    public GameObject baseModel; // Το 3D model της βάσης
    public Canvas baseShopCanvas; // Το UI Canvas του shop
    
    [Header("Visual Feedback")]
    public GameObject interactionPrompt; // "Press E to enter Base" UI
    public Color highlightColor = new Color(1f, 1f, 0.5f, 1f);
    public bool showDebugGizmos = true;
    
    [Header("References")]
    private BoatController boatController;
    private EnhancedFishingController fishingController;
    private BaseShopManager shopManager;
    private EnhancedInventoryManager inventoryManager;
    
    private bool isNearBase = false;
    private bool isShopOpen = false;
    private SpriteRenderer baseRenderer;
    private Color originalColor;
    
    void Start()
    {
        // Find references
        boatController = FindObjectOfType<BoatController>();
        fishingController = FindObjectOfType<EnhancedFishingController>();
        inventoryManager = FindObjectOfType<EnhancedInventoryManager>();
        shopManager = GetComponent<BaseShopManager>();
        
        if (shopManager == null)
        {
            shopManager = gameObject.AddComponent<BaseShopManager>();
        }
        
        // Setup visuals
        if (baseModel != null)
        {
            baseRenderer = baseModel.GetComponent<SpriteRenderer>();
            if (baseRenderer != null)
            {
                originalColor = baseRenderer.color;
            }
        }
        
        // Hide shop canvas initially
        if (baseShopCanvas != null)
        {
            baseShopCanvas.gameObject.SetActive(false);
        }
        
        if (interactionPrompt != null)
        {
            interactionPrompt.SetActive(false);
        }
        
        Debug.Log("[BaseInteraction] Initialized!");
    }
    
    void Update()
    {
        CheckProximity();
        HandleInput();
        UpdateVisuals();
        if (isNearBase && Input.GetKeyDown(KeyCode.E))
        {
        Debug.Log("[DEBUG] E pressed while near base!");
        Debug.Log($"[DEBUG] Shop Canvas assigned: {baseShopCanvas != null}");
        Debug.Log($"[DEBUG] Shop Canvas active: {baseShopCanvas?.gameObject.activeSelf}");
        }
    }
    
    void CheckProximity()
    {
        if (boatController == null) return;
        
        float distance = Mathf.Abs(boatController.transform.position.x - transform.position.x);
        bool wasNearBase = isNearBase;
        isNearBase = distance <= interactionDistance && !boatController.isMoving;
        
        // State change detection
        if (isNearBase != wasNearBase)
        {
            if (isNearBase)
            {
                OnEnterBaseRange();
            }
            else
            {
                OnExitBaseRange();
            }
        }
    }
    
    void HandleInput()
    {
        if (!isNearBase) return;
        
        // Keyboard input
        if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return))
        {
            ToggleShop();
        }
        
        // Mouse click on base
        if (Input.GetMouseButtonDown(0) && !isShopOpen)
        {
            Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            mousePos.z = 0;
            
            // Check if clicking on base
            if (baseModel != null)
            {
                Collider2D baseCollider = baseModel.GetComponent<Collider2D>();
                if (baseCollider != null && baseCollider.OverlapPoint(mousePos))
                {
                    OpenShop();
                }
            }
        }
        
        // ESC to close
        if (Input.GetKeyDown(KeyCode.Escape) && isShopOpen)
        {
            CloseShop();
        }
    }
    
    void OnEnterBaseRange()
    {
        Debug.Log("[BaseInteraction] Boat entered base range!");
        
        // Show interaction prompt
        if (interactionPrompt != null)
        {
            interactionPrompt.SetActive(true);
        }
        
        // Highlight base
        if (baseRenderer != null)
        {
            baseRenderer.color = highlightColor;
        }
        
        // Auto-repair boat
        AutoRepairBoat();
        
        // Auto-sell fish if inventory is full
        CheckAutoSell();
    }
    
    void OnExitBaseRange()
    {
        Debug.Log("[BaseInteraction] Boat left base range!");
        
        // Hide interaction prompt
        if (interactionPrompt != null)
        {
            interactionPrompt.SetActive(false);
        }
        
        // Reset base color
        if (baseRenderer != null)
        {
            baseRenderer.color = originalColor;
        }
        
        // Close shop if open
        if (isShopOpen)
        {
            CloseShop();
        }
    }
    
    void AutoRepairBoat()
    {
        // Free auto-repair when at base
        if (boatController != null)
        {
            // Restore boat health if you have that system
            Debug.Log("[BaseInteraction] Boat auto-repaired!");
        }
        
        // Refill some fuel as bonus
        if (boatController != null && boatController.currentFuel < boatController.maxFuel * 0.2f)
        {
            boatController.currentFuel = boatController.maxFuel * 0.2f; // 20% free fuel
            Debug.Log("[BaseInteraction] Added 20% emergency fuel!");
        }
    }
    
    void CheckAutoSell()
    {
        if (inventoryManager == null) return;
        
        // If inventory is at max weight, prompt to sell
        if (inventoryManager.currentWeight >= inventoryManager.maxWeight * 0.95f)
        {
            Debug.Log("[BaseInteraction] Inventory almost full! Opening shop to sell fish...");
            // Could auto-open shop or show warning
        }
    }
    
    public void ToggleShop()
    {
        if (isShopOpen)
            CloseShop();
        else
            OpenShop();
    }
    
    public void OpenShop()
    {
        if (!isNearBase || isShopOpen) return;
        
        isShopOpen = true;
        
        // Open shop UI
        if (baseShopCanvas != null)
        {
            baseShopCanvas.gameObject.SetActive(true);
        }
        
        // Pause boat movement
        if (boatController != null)
        {
            boatController.enabled = false;
        }
        
        // Stop any active fishing
        if (fishingController != null && fishingController.IsFishing)
        {
            fishingController.ForceStopFishing();
        }
        
        // Notify shop manager
        if (shopManager != null)
        {
            shopManager.OnShopOpened();
        }
        
        // Don't pause time - keep it real-time
        Time.timeScale = 1f;
        
        Debug.Log("[BaseInteraction] Shop opened!");
    }
    
    public void CloseShop()
    {
        if (!isShopOpen) return;
        
        isShopOpen = false;
        
        // Close shop UI
        if (baseShopCanvas != null)
        {
            baseShopCanvas.gameObject.SetActive(false);
        }
        
        // Re-enable boat movement
        if (boatController != null)
        {
            boatController.enabled = true;
        }
        
        // Notify shop manager
        if (shopManager != null)
        {
            shopManager.OnShopClosed();
        }
        
        Debug.Log("[BaseInteraction] Shop closed!");
    }
    
    void UpdateVisuals()
    {
        // Pulse effect when near
        if (isNearBase && baseRenderer != null && !isShopOpen)
        {
            float pulse = Mathf.Sin(Time.time * 3f) * 0.1f + 1f;
            baseRenderer.transform.localScale = Vector3.one * pulse;
        }
        else if (baseRenderer != null)
        {
            baseRenderer.transform.localScale = Vector3.one;
        }
    }
    
    void OnDrawGizmos()
    {
        if (!showDebugGizmos) return;
        
        // Draw interaction range
        Gizmos.color = isNearBase ? Color.green : Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactionDistance);
        
        // Draw base position
        Gizmos.color = Color.red;
        Gizmos.DrawCube(transform.position, Vector3.one * 0.5f);
    }
    
    // Public methods for UI buttons
    public void OnSellAllButtonClicked()
    {
        if (shopManager != null)
        {
            shopManager.SellAllFish();
        }
    }
    
    public void OnCloseButtonClicked()
    {
        CloseShop();
    }
}