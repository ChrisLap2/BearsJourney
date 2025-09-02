using UnityEngine;
using System.Collections;
using UnityEngine.UI;

public class FishingController : MonoBehaviour
{
    [Header("Fishing Settings")]
    public BoatController boatController;
    public LineRenderer fishingLine;
    public GameObject fishingRod;
    public Transform rodTip;

    [Header("Casting Settings")]
    public float castingTime = 2f;
    public float lineLength = 5f;
    public float castingSpeed = 3f;

    [Header("Visual Settings")]
    public float lineWidth = 0.05f;
    public Color lineColor = Color.white;

    [Header("Hook & Bait")]
    public GameObject hookPrefab;

    [Header("Rod Render Settings")]
    public string rodSortingLayer = "Default";
    public int rodSortingOrder = 500;

    [Header("Line Curve (set 0 for vertical)")]
    public float curveAmount = 0f;

    [Header("Debug")]
    public bool showDebugHUD = true;
    public bool useNuclearOption = true; // Enable dynamic line creation

    // State
    private bool isCasting = false;
    private bool isFishing = false;
    private bool isReeling = false;
    private Vector3 hookPosition;
    private GameObject currentHook;
    private float currentCastProgress = 0f;
    private Coroutine currentCastingCoroutine = null;
    private Coroutine currentReelingCoroutine = null;

    private bool isInitialized = false;
    private Button castingUIButton = null;
    private bool hasPerformedFirstCast = false;

    // Storage for original local transform
    private Vector3 savedLocalPos;
    private Quaternion savedLocalRot;
    private Vector3 savedLocalScale;

    void Start()
    {
        // NUCLEAR OPTION: Create line renderer dynamically if enabled
        if (useNuclearOption)
        {
            CreateNewLineRenderer();
        }
        
        StartCoroutine(DelayedInitialization());
    }
    
    // CREATE LINE RENDERER FROM SCRATCH (NUCLEAR OPTION)
    void CreateNewLineRenderer()
    {
        Debug.Log("🔴 NUCLEAR OPTION: Creating line renderer dynamically!");
        
        // Destroy old one if exists
        if (fishingLine != null && fishingLine.gameObject != null)
        {
            Destroy(fishingLine.gameObject);
        }
        
        // Create new GameObject
        GameObject lineObj = new GameObject("DynamicFishingLine");
        
        // Parent it to this object so it doesn't get lost
        lineObj.transform.SetParent(this.transform);
        lineObj.transform.localPosition = Vector3.zero;
        
        // Add Line Renderer component
        fishingLine = lineObj.AddComponent<LineRenderer>();
        
        // Force setup with aggressive settings
        fishingLine.material = new Material(Shader.Find("Sprites/Default"));
        fishingLine.startColor = lineColor;
        fishingLine.endColor = lineColor;
        fishingLine.startWidth = lineWidth;
        fishingLine.endWidth = lineWidth * 0.5f;
        fishingLine.useWorldSpace = true;
        fishingLine.sortingLayerName = "Default";
        fishingLine.sortingOrder = 999;
        
        // Initial setup
        fishingLine.positionCount = 2;
        fishingLine.SetPosition(0, Vector3.zero);
        fishingLine.SetPosition(1, Vector3.down);
        
        // Start disabled
        fishingLine.enabled = false;
        
        Debug.Log("✅ Dynamic line renderer created!");
    }

    IEnumerator DelayedInitialization()
    {
        // Wait for everything to settle
        yield return new WaitForEndOfFrame();
        
        InitializeEverything();
        SetupLineRenderer();
        
        // Force initialization with multiple test renders
        Debug.Log("[INIT] Starting line renderer initialization...");
        for (int i = 0; i < 3; i++)
        {
            yield return StartCoroutine(ForceLineRendererInit());
            yield return new WaitForEndOfFrame();
        }
        hasPerformedFirstCast = true;
        
        ConnectCastingButton();
        isInitialized = true;
        
        if (castingUIButton != null) 
            castingUIButton.interactable = true;
            
        Debug.Log("[FishingController] Fully initialized.");
    }

    IEnumerator ForceLineRendererInit()
    {
        if (fishingLine == null) yield break;
        
        // Force material recreation
        Material newMat = new Material(Shader.Find("Sprites/Default"));
        newMat.color = lineColor;
        fishingLine.material = newMat;
        
        // Force multiple enables/disables
        fishingLine.enabled = false;
        yield return null;
        
        fishingLine.enabled = true;
        fishingLine.positionCount = 2;
        
        // Do multiple position updates
        for (int i = 0; i < 5; i++)
        {
            float t = i / 4f;
            Vector3 start = CalculateRodTipPosition();
            Vector3 end = start + Vector3.down * lineLength * t;
            
            fishingLine.SetPosition(0, start);
            fishingLine.SetPosition(1, end);
            
            // Force Unity to update
            if (Camera.main != null)
                fishingLine.BakeMesh(new Mesh(), Camera.main, true);
            
            yield return null;
        }
        
        fishingLine.enabled = false;
        Debug.Log("[INIT] Force render cycle complete.");
    }

    void InitializeEverything()
    {
        isCasting = false;
        isFishing = false;
        isReeling = false;
        currentCastProgress = 0f;
        currentCastingCoroutine = null;
        currentReelingCoroutine = null;
        currentHook = null;

        // Store original local transform
        if (fishingRod != null)
        {
            savedLocalPos = fishingRod.transform.localPosition;
            savedLocalRot = fishingRod.transform.localRotation;
            savedLocalScale = fishingRod.transform.localScale;
            
            // Hide rod initially
            fishingRod.SetActive(false);
        }

        if (fishingLine != null)
        {
            fishingLine.enabled = false;
            fishingLine.positionCount = 2;
            Vector3 startPos = CalculateRodTipPosition();
            fishingLine.SetPosition(0, startPos);
            fishingLine.SetPosition(1, startPos);
        }

        CleanupAllHooks();
    }

    void SetupLineRenderer()
    {
        if (fishingLine == null) return;
        
        fishingLine.startWidth = lineWidth;
        fishingLine.endWidth = lineWidth * 0.5f;
        fishingLine.startColor = lineColor;
        fishingLine.endColor = lineColor;

        if (fishingLine.material == null)
        {
            Material mat = new Material(Shader.Find("Sprites/Default"));
            mat.color = lineColor;
            fishingLine.material = mat;
        }

        fishingLine.useWorldSpace = true;
        fishingLine.positionCount = 2;
        fishingLine.sortingLayerName = "Default";
        fishingLine.sortingOrder = 999;
    }

    void ConnectCastingButton()
    {
        if (boatController == null || boatController.castingButton == null) return;
        
        castingUIButton = boatController.castingButton.GetComponent<Button>();
        if (castingUIButton != null)
        {
            castingUIButton.onClick.RemoveAllListeners();
            castingUIButton.onClick.AddListener(OnCastButtonPressed);
        }
    }

    public void OnCastButtonPressed()
    {
        // EXTRA SAFETY: Check boat state
        if (boatController != null && boatController.isMoving)
        {
            Debug.LogWarning("[Fishing] Cannot cast while boat is moving!");
            return;
        }
        
        if (!isInitialized) 
        {
            Debug.LogWarning("[Fishing] Not initialized yet!");
            return;
        }
        
        if (isReeling) 
        {
            Debug.LogWarning("[Fishing] Still reeling in!");
            return;
        }

        if (!isCasting && !isFishing && !isReeling)
        {
            FullCleanup();
            currentCastingCoroutine = StartCoroutine(CastingAnimation());
        }
        else if (isFishing)
        {
            OnTapHelp();
        }
    }

    IEnumerator CastingAnimation()
    {
        if (isCasting || isFishing) yield break;
        
        isCasting = true;
        currentCastProgress = 0f;

        Debug.Log("🎣 Starting casting animation!");

        // FIRST THING: Tell boat to stop!
        if (boatController != null)
        {
            boatController.StartFishing();
            // Wait for boat to actually stop
            yield return new WaitForSeconds(0.1f);
        }

        CleanupOldFishing();

        // Show rod at correct position
        if (fishingRod != null)
        {
            // Reset to original local transform first
            fishingRod.transform.localPosition = savedLocalPos;
            fishingRod.transform.localRotation = savedLocalRot;
            fishingRod.transform.localScale = savedLocalScale;
            
            fishingRod.SetActive(true);
            ForceRodRenderSettings();
            
            // Wait a frame for rod to settle
            yield return null;
        }

        // Prepare and animate the line
        if (fishingLine != null)
        {
            // Recreate material every time (fixes first cast issue)
            Material freshMat = new Material(Shader.Find("Sprites/Default"));
            freshMat.color = lineColor;
            fishingLine.material = freshMat;
            
            // Reset completely
            fishingLine.enabled = false;
            yield return null;
            
            // Setup positions
            fishingLine.positionCount = 2;
            Vector3 startPos = CalculateRodTipPosition();
            fishingLine.SetPosition(0, startPos);
            fishingLine.SetPosition(1, startPos);
            
            // Enable and force update
            fishingLine.enabled = true;
            
            // Force Unity to recognize the line
            if (Camera.main != null)
                fishingLine.BakeMesh(new Mesh(), Camera.main, true);
            
            // Wait multiple frames to ensure visibility
            yield return null;
            yield return new WaitForEndOfFrame();
            
            Debug.Log($"Line Status: enabled={fishingLine.enabled}, mat={fishingLine.material != null}");

            // Now animate
            while (currentCastProgress < 1f)
            {
                currentCastProgress += Time.deltaTime * castingSpeed;
                if (currentCastProgress > 1f) currentCastProgress = 1f;

                UpdateFishingLine(currentCastProgress);
                
                // Force update every few frames
                if (Time.frameCount % 5 == 0 && Camera.main != null)
                {
                    fishingLine.BakeMesh(new Mesh(), Camera.main, true);
                }
                
                yield return null;
            }

            // Ensure final position is correct
            Vector3 finalEnd = startPos + Vector3.down * lineLength;
            fishingLine.SetPosition(0, startPos);
            fishingLine.SetPosition(1, finalEnd);
            hookPosition = finalEnd;
        }

        CreateHook();
        PlaySplashEffect();

        yield return new WaitForSeconds(0.5f);
        StartFishingPhase();
    }

    Vector3 CalculateRodTipPosition()
    {
        if (rodTip != null) 
            return rodTip.position;
        if (fishingRod != null) 
            return fishingRod.transform.position + new Vector3(1f, 0.2f, 0);
        return transform.position + new Vector3(1.5f, 0.5f, 0);
    }

    void UpdateFishingLine(float progress)
    {
        if (fishingLine == null || !fishingLine.enabled) return;

        Vector3 startPos = CalculateRodTipPosition();
        Vector3 endPos = startPos + Vector3.down * (lineLength * progress);

        // Add curve if needed
        if (curveAmount > 0)
        {
            float curve = curveAmount * Mathf.Sin(progress * Mathf.PI);
            endPos.x += curve;
        }

        fishingLine.SetPosition(0, startPos);
        fishingLine.SetPosition(1, endPos);
        hookPosition = endPos;
    }

    void CreateHook()
    {
        if (currentHook != null)
        {
            Destroy(currentHook);
            currentHook = null;
        }

        if (hookPrefab != null)
        {
            currentHook = Instantiate(hookPrefab, hookPosition, Quaternion.identity);
            currentHook.tag = "Hook";
        }
        else
        {
            currentHook = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            currentHook.transform.position = hookPosition;
            currentHook.transform.localScale = Vector3.one * 0.2f;
            currentHook.GetComponent<Renderer>().material.color = Color.yellow;
            currentHook.name = "Hook";
            currentHook.tag = "Hook";
        }
        
        Debug.Log($"🪝 Hook created at {hookPosition}");
    }

    void PlaySplashEffect() 
    { 
        Debug.Log("💦 SPLASH! Bait hit the water!");
    }

    void StartFishingPhase()
    {
        isCasting = false;
        isFishing = true;
        Debug.Log("🐟 Fishing phase started! Waiting for fish...");
        
        float fishBiteTime = Random.Range(2f, 5f);
        Invoke("SpawnFish", fishBiteTime);
    }

    void SpawnFish() 
    { 
        Debug.Log("🐟 A fish is biting!");
        Invoke("CatchFish", 3f); 
    }
    
    void CatchFish() 
    { 
        Debug.Log("✅ Fish caught!");
        StopFishing(); 
    }

    void OnTapHelp() 
    { 
        Debug.Log("💪 TAP HELP! Helping to pull!");
    }

    void Update()
    {
        // Manual casting with Space for testing
        if (Input.GetKeyDown(KeyCode.Space))
        {
            if (!isCasting && !isFishing && !isReeling && isInitialized) 
                OnCastButtonPressed();
        }

        // Tap anywhere when fishing
        if (isFishing && Input.GetMouseButtonDown(0)) 
            OnTapHelp();

        // Update line to follow rod if moving
        if ((isFishing || isReeling) && fishingLine != null && fishingLine.enabled)
        {
            Vector3 rodEndPosition = CalculateRodTipPosition();
            fishingLine.SetPosition(0, rodEndPosition);

            if (currentHook != null) 
                fishingLine.SetPosition(1, currentHook.transform.position);
        }
    }

    public void StopFishing()
    {
        CancelInvoke("SpawnFish");
        CancelInvoke("CatchFish");
        isFishing = false;
        isCasting = false;

        Debug.Log("Stopping fishing...");

        if (currentReelingCoroutine != null)
        {
            StopCoroutine(currentReelingCoroutine);
            currentReelingCoroutine = null;
        }

        if (fishingLine != null) 
            currentReelingCoroutine = StartCoroutine(ReelInAnimation());
        else 
            CompleteFishingStop();
    }

    IEnumerator ReelInAnimation()
    {
        isReeling = true;
        float reelProgress = 1f;
        
        Debug.Log("Reeling in line...");
        
        while (reelProgress > 0f)
        {
            reelProgress -= Time.deltaTime * castingSpeed * 2f;
            if (reelProgress < 0f) reelProgress = 0f;
            
            UpdateFishingLine(reelProgress);
            
            if (currentHook != null) 
                currentHook.transform.position = hookPosition;
                
            yield return null;
        }
        
        CompleteFishingStop();
    }

    void CompleteFishingStop()
    {
        if (fishingLine != null) 
            fishingLine.enabled = false;
            
        if (fishingRod != null)
            fishingRod.SetActive(false);

        if (currentHook != null) 
        { 
            Destroy(currentHook); 
            currentHook = null; 
        }

        // IMPORTANT: Tell boat it can move again
        if (boatController != null) 
            boatController.StopFishing();

        isReeling = false;
        isCasting = false;
        isFishing = false;
        currentCastingCoroutine = null;
        currentReelingCoroutine = null;

        Debug.Log("✅ Fishing complete! Boat can move again.");
    }

    void FullCleanup()
    {
        if (currentCastingCoroutine != null) 
        { 
            StopCoroutine(currentCastingCoroutine); 
            currentCastingCoroutine = null; 
        }
        
        if (currentReelingCoroutine != null) 
        { 
            StopCoroutine(currentReelingCoroutine); 
            currentReelingCoroutine = null; 
        }

        CancelInvoke();
        CleanupAllHooks();

        isCasting = false;
        isFishing = false;
        isReeling = false;
        currentCastProgress = 0f;

        if (fishingLine != null)
        {
            fishingLine.enabled = false;
            fishingLine.positionCount = 2;
        }
        
        if (fishingRod != null)
            fishingRod.SetActive(false);
    }

    void CleanupOldFishing()
    {
        if (currentHook != null) 
        { 
            Destroy(currentHook); 
            currentHook = null; 
        }
        
        if (fishingLine != null) 
        { 
            fishingLine.enabled = false; 
            fishingLine.positionCount = 2; 
        }
    }

    void CleanupAllHooks()
    {
        GameObject[] allHooks = GameObject.FindGameObjectsWithTag("Hook");
        foreach (var hook in allHooks) 
            if (hook != null) 
                Destroy(hook);
        currentHook = null;
    }

    void ForceRodRenderSettings()
    {
        if (fishingRod == null) return;

        var spriteRenderers = fishingRod.GetComponentsInChildren<SpriteRenderer>(true);
        foreach (var sr in spriteRenderers)
        {
            if (sr == null) continue;
            sr.enabled = true;
            sr.sortingLayerName = rodSortingLayer;
            sr.sortingOrder = rodSortingOrder;
        }
    }

    void OnGUI()
    {
        if (!showDebugHUD) return;
        
        GUILayout.BeginArea(new Rect(10, 160, 350, 200), GUI.skin.box);
        GUILayout.Label("[🎣 Fishing Debug]");
        GUILayout.Label($"Initialized: {isInitialized} | Nuclear: {useNuclearOption}");
        GUILayout.Label($"Casting: {isCasting} | Fishing: {isFishing} | Reeling: {isReeling}");
        
        if (hookPosition != Vector3.zero)
            GUILayout.Label($"Hook: {hookPosition.ToString("F2")}");
        
        if (currentCastProgress > 0)
            GUILayout.Label($"Cast Progress: {(currentCastProgress * 100).ToString("F0")}%");
            
        if (boatController != null)
        {
            GUILayout.Label($"Boat Moving: {boatController.isMoving}");
            GUILayout.Label($"Boat Fishing: {boatController.isFishing}");
        }
        
        GUILayout.EndArea();
    }
}