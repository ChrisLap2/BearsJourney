using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class SimpleCastButton : MonoBehaviour
{
    [Header("Button Visual")]
    public Image buttonImage;
    public Text buttonText;
    public Color normalColor = Color.white;
    public Color holdingColor = new Color(0.8f, 0.8f, 1f);
    public Color autoCastColor = new Color(0.5f, 1f, 0.5f);
    public Color stoppingColor = new Color(1f, 0.5f, 0.5f);
    public Color fishingColor = new Color(1f, 0.9f, 0.5f);

    [Header("Hold Settings")]
    public float holdDuration = 1f;
    public float stopHoldDuration = 2f;

    [Header("Auto-Cast Settings")]
    public float castInterval = 12f;

    private EnhancedFishingController fishingController;
    private EnhancedInventoryManager inventoryManager;
    private BoatController boatController;
    private InventoryCanvasSetup inventoryCanvas;
    private StaminaFishingSystem staminaSystem;

    private bool isMouseOver = false;
    private bool isHolding = false;
    private float holdTimer = 0f;
    private float nextCastTime = 0f;
    private int castCount = 0;
    private bool isAutoCasting = false;
    private bool isDraggingOutside = false;
    private bool mouseStartedOnButton = false;
    
    // Public properties
    public bool IsAutoCasting => isAutoCasting;
    public bool IsHoldingButton => isHolding || mouseStartedOnButton;

    private RectTransform rectTransform;
    private Camera mainCamera;
    private bool wasInventoryOpen = false;

    void Start()
    {
        fishingController = FindObjectOfType<EnhancedFishingController>();
        inventoryManager = FindObjectOfType<EnhancedInventoryManager>();
        boatController = FindObjectOfType<BoatController>();
        inventoryCanvas = FindObjectOfType<InventoryCanvasSetup>();
        staminaSystem = FindObjectOfType<StaminaFishingSystem>();
        
        rectTransform = GetComponent<RectTransform>();
        mainCamera = Camera.main;

        if (buttonImage == null)
            buttonImage = GetComponent<Image>();

        if (buttonText == null)
            buttonText = GetComponentInChildren<Text>();

        UpdateButtonVisual();
    }

    void Update()
    {
        CheckMouseOver();
        CheckInventoryState();
        HandleHolding();
        HandleAutoCast();
        UpdateButtonVisibility();
        UpdateButtonVisual();
    }

    void CheckMouseOver()
    {
        if (rectTransform == null) return;

        Vector2 localMousePosition = rectTransform.InverseTransformPoint(Input.mousePosition);
        isMouseOver = rectTransform.rect.Contains(localMousePosition);
    }

    void CheckInventoryState()
    {
        // Check if inventory just opened
        if (inventoryCanvas != null && inventoryCanvas.isInventoryOpen)
        {
            if (!wasInventoryOpen)
            {
                // Inventory just opened - cancel everything
                Debug.Log("Inventory opened - cancelling all fishing activities");
                
                // Stop auto-cast if active
                if (isAutoCasting)
                {
                    ForceStopAutoCast();
                }
                
                // Cancel any current fishing
                if (fishingController != null && fishingController.IsFishing)
                {
                    if (staminaSystem != null)
                    {
                        staminaSystem.ForceStop();
                    }
                    fishingController.StopAllCoroutines();
                    fishingController.CleanupFishing();
                }
                
                // Reset button state
                isHolding = false;
                holdTimer = 0f;
                isDraggingOutside = false;
                mouseStartedOnButton = false;
                
                wasInventoryOpen = true;
            }
        }
        else
        {
            wasInventoryOpen = false;
        }
    }

    void UpdateButtonVisibility()
    {
        // Hide button while normal fishing (not auto-cast)
        bool shouldHide = false;
        
        if (!isAutoCasting)
        {
            shouldHide = fishingController != null && fishingController.IsFishing;
        }
        // When auto-casting, always show the button
        
        gameObject.SetActive(!shouldHide);
    }

    void HandleHolding()
    {
        // Block all input if inventory is open
        if (inventoryCanvas != null && inventoryCanvas.isInventoryOpen)
        {
            if (isHolding || mouseStartedOnButton)
            {
                isHolding = false;
                holdTimer = 0f;
                isDraggingOutside = false;
                mouseStartedOnButton = false;
            }
            return;
        }

        // Track mouse down on button
        if (isMouseOver && Input.GetMouseButtonDown(0))
        {
            mouseStartedOnButton = true;
            
            // If auto-casting, allow holding to stop it
            if (isAutoCasting)
            {
                isHolding = true;
                holdTimer = 0f;
                isDraggingOutside = false;
                Debug.Log("Started holding to STOP auto-cast");
                return;
            }
            
            // For normal casting or starting auto-cast
            if (fishingController != null && !fishingController.IsReadyToCast)
            {
                Debug.Log("Currently fishing - ignoring button press");
                mouseStartedOnButton = false;
                return;
            }
            
            isHolding = true;
            holdTimer = 0f;
            isDraggingOutside = false;
            Debug.Log("Started holding cast button");
            
            // Lock boat movement immediately
            if (boatController != null)
            {
                boatController.StartFishing();
            }
        }

        // Stop holding on mouse up
        if (Input.GetMouseButtonUp(0))
        {
            if (mouseStartedOnButton)
            {
                mouseStartedOnButton = false;
                
                if (isHolding)
                {
                    // If we were trying to stop auto-cast
                    if (isAutoCasting && holdTimer < stopHoldDuration)
                    {
                        Debug.Log("Released too early - auto-cast continues");
                    }
                    // If we were trying to start auto-cast or normal cast
                    else if (!isAutoCasting)
                    {
                        // Check for normal cast - only if mouse is still over button and not dragged outside
                        if (holdTimer < holdDuration && isMouseOver && !isDraggingOutside)
                        {
                            PerformNormalCast();
                        }
                        else if (!fishingController.IsFishing && boatController != null)
                        {
                            // Cancelled hold without casting
                            boatController.StopFishing();
                            Debug.Log("Cancelled hold - unlocking boat");
                        }
                    }

                    isHolding = false;
                    holdTimer = 0f;
                    isDraggingOutside = false;
                }
            }
        }

        // Track if mouse moved outside while holding
        if (mouseStartedOnButton && !isMouseOver)
        {
            if (!isDraggingOutside)
            {
                isDraggingOutside = true;
                Debug.Log("Mouse moved outside button - hold cancelled");
                
                // Cancel the hold but keep boat locked if we're starting auto-cast
                if (isHolding && !isAutoCasting)
                {
                    isHolding = false;
                    holdTimer = 0f;
                    
                    // Only unlock boat if not fishing
                    if (fishingController == null || fishingController.IsReadyToCast)
                    {
                        if (boatController != null)
                        {
                            boatController.StopFishing();
                        }
                    }
                }
            }
        }

        // Update hold timer ONLY if mouse is still over button and not dragged outside
        if (isHolding && isMouseOver && !isDraggingOutside)
        {
            holdTimer += Time.deltaTime;

            // Check for auto-cast stop
            if (isAutoCasting && holdTimer >= stopHoldDuration)
            {
                StopAutoCast();
                isHolding = false;
                holdTimer = 0f;
            }
            // Check for auto-cast start
            else if (!isAutoCasting && holdTimer >= holdDuration)
            {
                StartAutoCast();
                isHolding = false;
                holdTimer = 0f;
            }
        }
    }

    void PerformNormalCast()
    {
        if (fishingController != null && fishingController.IsReadyToCast)
        {
            Debug.Log("Performing normal cast");
            fishingController.OnCastButtonPressed();
        }
    }

    void StartAutoCast()
    {
        isAutoCasting = true;
        castCount = 0;
        nextCastTime = Time.time + 2f;
        
        // Use AutoCastManager if available
        if (AutoCastManager.Instance != null)
        {
            AutoCastManager.Instance.StartAutoCast();
        }
        
        Debug.Log("AUTO-CAST: STARTED");
    }

    void StopAutoCast()
    {
        isAutoCasting = false;
        
        Debug.Log($"AUTO-CAST: STOPPING ({castCount} casts) - Cancelling current fishing");
        
        // CANCEL EVERYTHING IMMEDIATELY
        
        // Force stop stamina system FIRST - this is critical
        if (staminaSystem != null)
        {
            staminaSystem.ForceStop();
            Debug.Log("Stamina system force stopped");
        }
        
        // Then force cleanup fishing controller
        if (fishingController != null && fishingController.IsFishing)
        {
            // Stop all coroutines in fishing controller
            fishingController.StopAllCoroutines();
            fishingController.CleanupFishing();
            Debug.Log("Fishing controller cleaned up");
        }
        
        // Finally unlock boat
        if (boatController != null)
        {
            boatController.StopFishing();
            boatController.timeSinceLastMove = 0f;
            Debug.Log("Boat unlocked");
        }
        
        // Use AutoCastManager if available
        if (AutoCastManager.Instance != null)
        {
            AutoCastManager.Instance.StopAutoCast();
        }
        
        castCount = 0;
        
        Debug.Log("Auto-cast stopped and fishing completely cancelled");
    }

    void ForceStopAutoCast()
    {
        // Same as StopAutoCast but without any checks
        isAutoCasting = false;
        castCount = 0;
        
        if (staminaSystem != null)
        {
            staminaSystem.ForceStop();
        }
        
        if (fishingController != null)
        {
            fishingController.StopAllCoroutines();
            fishingController.CleanupFishing();
        }
        
        if (boatController != null)
        {
            boatController.StopFishing();
            boatController.timeSinceLastMove = 0f;
        }
        
        if (AutoCastManager.Instance != null)
        {
            AutoCastManager.Instance.StopAutoCast();
        }
        
        Debug.Log("Auto-cast force stopped due to inventory");
    }

    void HandleAutoCast()
    {
        if (!isAutoCasting) return;
        
        // Block auto-cast if inventory is open
        if (inventoryCanvas != null && inventoryCanvas.isInventoryOpen)
        {
            // Auto-cast should have been stopped when inventory opened
            return;
        }

        if (Time.time >= nextCastTime)
        {
            if (fishingController != null && fishingController.IsReadyToCast)
            {
                if (inventoryManager == null || 
                    (inventoryManager.maxWeight - inventoryManager.currentWeight) > 0.5f)
                {
                    castCount++;
                    Debug.Log($"AUTO-CAST #{castCount}");
                    fishingController.OnCastButtonPressed();
                    nextCastTime = Time.time + castInterval;
                }
                else
                {
                    Debug.Log("Inventory full! Waiting...");
                    nextCastTime = Time.time + 2f;
                }
            }
            else
            {
                // Fishing still in progress, check again soon
                nextCastTime = Time.time + 1f;
            }
        }
    }

    void UpdateButtonVisual()
    {
        if (buttonImage == null) return;

        bool isFishing = fishingController != null && !fishingController.IsReadyToCast;

        // Set color based on state
        if (isAutoCasting)
        {
            if (isHolding && isMouseOver && !isDraggingOutside)
            {
                float stopProgress = holdTimer / stopHoldDuration;
                buttonImage.color = Color.Lerp(autoCastColor, stoppingColor, stopProgress);
            }
            else
            {
                buttonImage.color = autoCastColor;
            }
        }
        else if (isHolding && isMouseOver && !isDraggingOutside && !isFishing)
        {
            float startProgress = holdTimer / holdDuration;
            buttonImage.color = Color.Lerp(normalColor, holdingColor, startProgress);
        }
        else if (isFishing)
        {
            buttonImage.color = fishingColor;
        }
        else
        {
            buttonImage.color = normalColor;
        }

        // Update text
        if (buttonText != null)
        {
            if (isAutoCasting)
            {
                buttonText.text = $"AUTO ({castCount})";
            }
            else if (isFishing)
            {
                buttonText.text = "FISHING...";
            }
            else
            {
                buttonText.text = "CAST";
            }
        }
    }

    void OnGUI()
    {
        if (isAutoCasting)
        {
            GUI.skin.label.fontSize = 20;
            GUI.color = Color.green;
            GUI.Label(new Rect(Screen.width / 2 - 100, 50, 200, 40), "AUTO-FISHING ON");
            GUI.Label(new Rect(Screen.width / 2 - 150, 80, 300, 40), "Hold button 2 sec to stop");

            if (isHolding && isMouseOver && !isDraggingOutside)
            {
                GUI.color = Color.red;
                float stopProgress = (holdTimer / stopHoldDuration) * 100f;
                GUI.Label(new Rect(Screen.width / 2 - 75, 110, 150, 40), $"Stopping... {stopProgress:F0}%");
            }
        }
        else if (isHolding && isMouseOver && !isDraggingOutside)
        {
            GUI.skin.label.fontSize = 16;
            GUI.color = Color.yellow;
            float startProgress = (holdTimer / holdDuration) * 100f;
            GUI.Label(new Rect(Screen.width / 2 - 75, 110, 150, 40), $"Hold for auto: {startProgress:F0}%");
        }
    }
}