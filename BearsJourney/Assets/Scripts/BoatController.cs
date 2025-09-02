using UnityEngine;
using UnityEngine.EventSystems;

public class BoatController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float maxSpeed = 8f;
    public float acceleration = 5f;
    public float deceleration = 10f;

    [Header("Boundaries")]
    public float leftBoundary = -4f;
    public float rightBoundary = 100f; // Extended for multiple zones

    [Header("Boat State")]
    public bool isMoving = false;
    public bool hasFuel = true;
    public float currentFuel = 100f;
    public float maxFuel = 100f;

    [Header("UI References")]
    public GameObject castingButton;

    [Header("Fishing State")]
    public bool isFishing = false;

    [Header("Base Interaction")]
    public bool isNearBase = false;
    public float basePositionX = -5f;
    public float baseInteractionDistance = 3f;

    // Movement variables
    private float currentSpeed = 0f;
    private Vector3 currentVelocity = Vector3.zero;
    private Vector3 lastDirection = Vector3.zero;
    private bool touchingLeft = false;
    private bool touchingRight = false;

    // Better state tracking
    public float timeSinceLastMove { get; set; } = 0f;
    private const float STOP_DELAY = 0.2f;

    // Inventory state tracking
    private bool isInventoryOpen = false;
    
    // References
    private SimpleCastButton castButton;
    private EnhancedFishingController fishingController;
    private BaseInteraction baseInteraction;
    private EnhancedInventoryManager inventoryManager;

    void Start()
    {
        // Start near base
        transform.position = new Vector3(leftBoundary + 1f, transform.position.y, transform.position.z);

        if (castingButton != null)
        {
            castingButton.SetActive(false);
        }

        lastDirection = Vector3.right;
        
        // Find references
        castButton = FindObjectOfType<SimpleCastButton>();
        fishingController = FindObjectOfType<EnhancedFishingController>();
        baseInteraction = FindObjectOfType<BaseInteraction>();
        inventoryManager = FindObjectOfType<EnhancedInventoryManager>();
        
        // Initialize fuel
        currentFuel = maxFuel;
    }

    void Update()
    {
        if (!isFishing)
        {
            HandleInput();
            HandleAcceleration();
            ApplyMovement();
        }

        CheckBoundaries();
        CheckBaseProximity();
        UpdateUI();
        UpdateMovementState();
        HandleShopOpening(); // NEW: Handle shop opening
    }

    [Header("Input Settings")]
    public float inputDeadzone = 1f;

    void HandleInput()
    {
        if (isFishing || isInventoryOpen)
        {
            touchingLeft = false;
            touchingRight = false;
            return;
        }
        
        // Check if cast button is being held or if mouse started on button
        if (castButton != null && castButton.IsHoldingButton)
        {
            touchingLeft = false;
            touchingRight = false;
            return;
        }

        touchingLeft = false;
        touchingRight = false;

        // Only accept input if mouse button is pressed AND not over UI
        if (Input.GetMouseButton(0))
        {
            // IMPORTANT: Check if pointer is over ANY UI element
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                // Mouse is over UI - don't move boat
                return;
            }
            
            Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            float boatX = transform.position.x;
            float distance = Mathf.Abs(mousePos.x - boatX);

            if (distance > inputDeadzone)
            {
                if (mousePos.x < boatX - inputDeadzone)
                {
                    touchingLeft = true;
                }
                else if (mousePos.x > boatX + inputDeadzone)
                {
                    touchingRight = true;
                }
            }
        }

        // Keyboard input
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))
        {
            touchingLeft = true;
        }
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))
        {
            touchingRight = true;
        }
    }

    void HandleAcceleration()
    {
        float targetSpeed = 0f;
        Vector3 inputDirection = Vector3.zero;

        if (hasFuel)
        {
            if (touchingRight)
            {
                targetSpeed = maxSpeed;
                inputDirection = Vector3.right;
            }
            else if (touchingLeft)
            {
                targetSpeed = maxSpeed;
                inputDirection = Vector3.left;
            }
        }

        // Check for direction change
        bool changingDirection = false;
        if (inputDirection != Vector3.zero && lastDirection != Vector3.zero)
        {
            if (Vector3.Dot(inputDirection, lastDirection) < 0)
            {
                changingDirection = true;
            }
        }

        // If changing direction, stop first
        if (changingDirection && currentSpeed > 0.1f)
        {
            targetSpeed = 0f;
        }
        else if (inputDirection != Vector3.zero)
        {
            lastDirection = inputDirection;
        }

        // Smooth acceleration/deceleration
        float speedChange = (targetSpeed > currentSpeed && hasFuel) ? acceleration : deceleration;
        currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, speedChange * Time.deltaTime);

        // Apply direction to velocity
        if (currentSpeed > 0.01f)
        {
            currentVelocity = lastDirection * currentSpeed;
        }
        else
        {
            currentVelocity = Vector3.zero;
            currentSpeed = 0f;
        }
    }

    void ApplyMovement()
    {
        if (isFishing)
        {
            isMoving = false;
            currentSpeed = 0f;
            currentVelocity = Vector3.zero;
            return;
        }

        bool wasMoving = isMoving;

        if (currentSpeed > 0.1f)
        {
            Vector3 newPosition = transform.position + currentVelocity * Time.deltaTime;
            transform.position = newPosition;

            if (hasFuel)
            {
                ConsumeFuel();
            }

            isMoving = true;
            timeSinceLastMove = 0f;
        }
        else
        {
            timeSinceLastMove += Time.deltaTime;

            if (timeSinceLastMove > STOP_DELAY)
            {
                isMoving = false;
            }
        }

        if (wasMoving != isMoving)
        {
            Debug.Log($"[Boat] Movement changed: {wasMoving} -> {isMoving}");
        }
    }

    void UpdateMovementState()
    {
        if (isFishing && isMoving)
        {
            Debug.LogWarning("[Boat] Forcing stop - fishing active!");
            isMoving = false;
            currentSpeed = 0f;
            currentVelocity = Vector3.zero;
            touchingLeft = false;
            touchingRight = false;
        }
    }

    void CheckBoundaries()
    {
        Vector3 pos = transform.position;
        bool hitBoundary = false;

        // Left boundary
        if (pos.x < leftBoundary)
        {
            pos.x = leftBoundary;
            transform.position = pos;
            hitBoundary = true;

            if (lastDirection.x < 0)
            {
                currentSpeed = 0f;
                currentVelocity = Vector3.zero;
            }
        }
        
        // Right boundary (for extended zones)
        if (pos.x > rightBoundary)
        {
            pos.x = rightBoundary;
            transform.position = pos;
            hitBoundary = true;

            if (lastDirection.x > 0)
            {
                currentSpeed = 0f;
                currentVelocity = Vector3.zero;
            }
        }

        if (hitBoundary)
        {
            Debug.Log($"[Boat] Hit boundary at X: {pos.x}");
        }
    }

    void CheckBaseProximity()
    {
        // Check distance to base
        float distanceToBase = Mathf.Abs(transform.position.x - basePositionX);
        bool wasNearBase = isNearBase;
        
        // Only consider near base if stopped
        isNearBase = distanceToBase <= baseInteractionDistance && !isMoving;
        
        // State change detection
        if (isNearBase != wasNearBase)
        {
            if (isNearBase)
            {
                Debug.Log("[Boat] Entered base range - repairs available!");
                
                // Auto-repair when reaching base
                AutoRepairAtBase();
            }
            else
            {
                Debug.Log("[Boat] Left base range");
            }
        }
    }

    void AutoRepairAtBase()
    {
        // Free fuel refill if very low
        if (currentFuel < maxFuel * 0.1f)
        {
            currentFuel = maxFuel * 0.2f; // Give 20% fuel for free
            Debug.Log("[Boat] Emergency fuel added at base!");
        }
        
        // Future: Repair boat hull, fix equipment, etc.
        Debug.Log("[Boat] Boat repaired at base!");
    }

    // NEW METHOD: Handle shop opening
    void HandleShopOpening()
    {
        if (!isNearBase || isMoving) return;
    
        if (Input.GetKeyDown(KeyCode.E))
        {
            // Find ALL canvases and check which one is the shop
            Canvas[] allCanvases = FindObjectsOfType<Canvas>(true); // true = include inactive
        
            foreach (Canvas canvas in allCanvases)
            {
                if (canvas.name.Contains("Shop") || canvas.name.Contains("Base"))
                {
                    canvas.gameObject.SetActive(true);
                    Debug.Log($"[Boat] Activated canvas: {canvas.name}");
                }
            }
        }
    
    
        
        // Also check for mouse click on base
        if (Input.GetMouseButtonDown(0))
        {
            Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            mousePos.z = 0;
            
            // Check if clicking near base position
            if (Mathf.Abs(mousePos.x - basePositionX) < 2f)
            {
                Debug.Log("[Boat] Clicked near base!");
                
                if (baseInteraction != null)
                {
                    baseInteraction.OpenShop();
                }
                else
                {
                    GameObject shopCanvas = GameObject.Find("BaseShopCanvas");
                    if (shopCanvas != null)
                    {
                        shopCanvas.SetActive(true);
                        Debug.Log("[Boat] Opened shop via click!");
                    }
                }
            }
        }
    }

    void ConsumeFuel()
    {
        if (hasFuel && !isFishing)
        {
            float fuelConsumption = 10f * (currentSpeed / maxSpeed);
            currentFuel -= fuelConsumption * Time.deltaTime;

            if (currentFuel <= 0)
            {
                currentFuel = 0;
                hasFuel = false;
                Debug.Log("Τέλειωσαν τα καύσιμα! Η βάρκα σταμάτησε.");
                
                // Force stop
                currentSpeed = 0f;
                currentVelocity = Vector3.zero;
            }
        }
    }

    public void RefillFuel()
    {
        currentFuel = maxFuel;
        hasFuel = true;
        Debug.Log("Καύσιμα γεμάτα!");
    }

    public void StartFishing()
    {
        Debug.Log("[Boat] StartFishing called!");
        isFishing = true;
        isMoving = false;
        currentSpeed = 0f;
        currentVelocity = Vector3.zero;
        touchingLeft = false;
        touchingRight = false;
    }

    public void StopFishing()
    {
        Debug.Log("[Boat] StopFishing called!");
        isFishing = false;
        timeSinceLastMove = 0f;
        UpdateUI();
    }

    public void SetInventoryState(bool inventoryOpen)
    {
        isInventoryOpen = inventoryOpen;
        UpdateUI();
    }

    void UpdateUI()
    {
        if (castingButton == null) return;

        // Check fishing state
        bool currentlyFishing = false;
        if (fishingController != null)
        {
            currentlyFishing = fishingController.IsFishing;
        }

        // Check auto-cast state
        bool isAutoCasting = false;
        if (castButton != null)
        {
            isAutoCasting = castButton.IsAutoCasting;
        }
        else if (AutoCastManager.Instance != null)
        {
            isAutoCasting = AutoCastManager.Instance.IsAutoCasting;
        }

        // Button visibility logic
        bool shouldShowButton = false;

        if (isAutoCasting)
        {
            // Always show during auto-cast
            shouldShowButton = true;
        }
        else if (currentlyFishing)
        {
            // Hide during normal fishing
            shouldShowButton = false;
        }
        else if (!isMoving && !isInventoryOpen && timeSinceLastMove > STOP_DELAY)
        {
            // Show when stopped and ready
            shouldShowButton = true;
        }

        // Apply visibility
        if (castingButton.activeSelf != shouldShowButton)
        {
            Debug.Log($"[Boat] Cast button visibility: {castingButton.activeSelf} -> {shouldShowButton}");
            Debug.Log($"  States: moving={isMoving}, fishing={currentlyFishing}, inventory={isInventoryOpen}, autocast={isAutoCasting}");
        }

        castingButton.SetActive(shouldShowButton);
    }

    // Public method to get current zone based on position
    public int GetCurrentZone()
    {
        float x = transform.position.x;
        
        // Each zone is approximately 50 units wide
        if (x < 50) return 1;
        else if (x < 100) return 2;
        else if (x < 150) return 3;
        else if (x < 200) return 4;
        else if (x < 250) return 5;
        else return 6;
    }

    // Public method to check if boat can move
    public bool CanMove()
    {
        return !isFishing && !isInventoryOpen && hasFuel;
    }

    // Public method to teleport boat (for debug or special events)
    public void TeleportTo(Vector3 position)
    {
        transform.position = position;
        currentSpeed = 0f;
        currentVelocity = Vector3.zero;
        Debug.Log($"[Boat] Teleported to {position}");
    }

    // Upgrade methods (called from shop)
    public void UpgradeSpeed(float amount)
    {
        maxSpeed += amount;
        Debug.Log($"[Boat] Speed upgraded! New max speed: {maxSpeed}");
    }

    public void UpgradeFuelCapacity(float amount)
    {
        maxFuel += amount;
        currentFuel = maxFuel; // Fill tank on upgrade
        Debug.Log($"[Boat] Fuel capacity upgraded! New max: {maxFuel}");
    }

    void OnGUI()
    {
        if (isInventoryOpen) return;

        float scaleFactor = Screen.width / 1920f;

        int scaledFontSize = Mathf.RoundToInt(64 * scaleFactor);
        int labelWidth = Mathf.RoundToInt(600 * scaleFactor);
        int labelHeight = Mathf.RoundToInt(100 * scaleFactor);
        int buttonWidth = Mathf.RoundToInt(560 * scaleFactor);
        int buttonHeight = Mathf.RoundToInt(90 * scaleFactor);
        int xPos = Mathf.RoundToInt(30 * scaleFactor);
        int yPos = Mathf.RoundToInt(30 * scaleFactor);
        int ySpacing = Mathf.RoundToInt(90 * scaleFactor);

        GUI.skin.label.fontSize = scaledFontSize;
        GUI.skin.button.fontSize = scaledFontSize;

        // Fuel display
        GUI.Label(new Rect(xPos, yPos, labelWidth, labelHeight),
            $"Καύσιμα: {currentFuel:F1}/{maxFuel}");

        // Fuel refill button
        yPos += ySpacing;
        if (GUI.Button(new Rect(xPos, yPos, buttonWidth, buttonHeight), "Γέμισμα Καυσίμων"))
        {
            RefillFuel();
        }

        // Movement status
        yPos += ySpacing + Mathf.RoundToInt(10 * scaleFactor);
        GUI.Label(new Rect(xPos, yPos, labelWidth, labelHeight),
            isMoving ? "Κινείται" : "Σταματημένη");

        // Speed display
        yPos += labelHeight + Mathf.RoundToInt(5 * scaleFactor);
        GUI.Label(new Rect(xPos, yPos, labelWidth, labelHeight),
            $"Ταχύτητα: {currentSpeed:F1}/{maxSpeed}");

        // Position display
        yPos += labelHeight + Mathf.RoundToInt(5 * scaleFactor);
        GUI.Label(new Rect(xPos, yPos, labelWidth, labelHeight),
            $"Θέση X: {transform.position.x:F1}");

        // Zone display
        yPos += labelHeight + Mathf.RoundToInt(5 * scaleFactor);
        GUI.Label(new Rect(xPos, yPos, labelWidth, labelHeight),
            $"Ζώνη: {GetCurrentZone()}");

        // Direction display
        yPos += labelHeight + Mathf.RoundToInt(5 * scaleFactor);
        GUI.Label(new Rect(xPos, yPos, labelWidth, labelHeight),
            $"Κατεύθυνση: {(lastDirection.x > 0 ? "Δεξιά" : lastDirection.x < 0 ? "Αριστερά" : "Καμία")}");

        // Fishing status
        yPos += labelHeight + Mathf.RoundToInt(5 * scaleFactor);
        GUI.Label(new Rect(xPos, yPos, labelWidth, labelHeight),
            isFishing ? "ΨΑΡΕΥΕΙ" : "Ελεύθερη");

        // Base proximity indicator
        if (isNearBase)
        {
            yPos += labelHeight + Mathf.RoundToInt(5 * scaleFactor);
            GUI.color = Color.green;
            GUI.Label(new Rect(xPos, yPos, labelWidth, labelHeight),
                "📍 ΣΤΗΝ ΒΑΣΗ - Press E για Shop");
            GUI.color = Color.white;
        }

        // Debug info για το κουμπί
        yPos += labelHeight + Mathf.RoundToInt(5 * scaleFactor);
        GUI.color = castingButton != null && castingButton.activeSelf ? Color.green : Color.red;
        GUI.Label(new Rect(xPos, yPos, labelWidth, labelHeight),
            $"Cast Button: {(castingButton != null && castingButton.activeSelf ? "VISIBLE" : "HIDDEN")}");
        GUI.color = Color.white;
        
        // Auto-cast status
        if (castButton != null && castButton.IsAutoCasting)
        {
            yPos += labelHeight + Mathf.RoundToInt(5 * scaleFactor);
            GUI.color = Color.green;
            GUI.Label(new Rect(xPos, yPos, labelWidth, labelHeight), "AUTO-CAST ACTIVE");
            GUI.color = Color.white;
        }
        
        // Weight warning if nearly full
        if (inventoryManager != null && inventoryManager.currentWeight > inventoryManager.maxWeight * 0.8f)
        {
            yPos += labelHeight + Mathf.RoundToInt(5 * scaleFactor);
            GUI.color = Color.yellow;
            GUI.Label(new Rect(xPos, yPos, labelWidth, labelHeight), 
                $"⚠️ WEIGHT: {inventoryManager.currentWeight:F1}/{inventoryManager.maxWeight}kg");
            GUI.color = Color.white;
        }
    }
    
    void OnDrawGizmos()
    {
        // Draw boundaries
        Gizmos.color = Color.red;
        Gizmos.DrawLine(new Vector3(leftBoundary, -10, 0), new Vector3(leftBoundary, 10, 0));
        Gizmos.DrawLine(new Vector3(rightBoundary, -10, 0), new Vector3(rightBoundary, 10, 0));
        
        // Draw base position
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(new Vector3(basePositionX, transform.position.y, 0), baseInteractionDistance);
        
        // Draw current position
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, 0.5f);
    }
}