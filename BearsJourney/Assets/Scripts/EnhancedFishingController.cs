using UnityEngine;
using System.Collections;
using UnityEngine.UI;
using System.Collections.Generic;

public class EnhancedFishingController : MonoBehaviour
{
    [Header("Fishing Components")]
    private LineRenderer fishingLine;
    public GameObject fishingRod;
    public Transform rodTip;
    public Transform waterSurface;

    [Header("Line Settings")]
    public Material lineMaterial;
    public float lineWidth = 0.05f;
    public Color lineColor = Color.white;

    [Header("Visual Effects")]
    public GameObject fishGlowPrefab;
    private GameObject currentFishGlow;

    [Header("Depth Settings")]
    public Slider depthSlider;
    public Text depthText;
    public float currentDepth = 5f;
    public float maxDepth = 30f;

    [Header("Fishing Position")]
    public float castOffsetX = 3f;

    [Header("Sweet Spot System (Like Minecraft)")]
    [Range(5f, 30f)]
    public float sweetSpotDepth = 15f;
    [Range(1f, 10f)]
    public float sweetSpotRange = 5f;
    public bool showSweetSpotDebug = true;

    [Header("Databases")]
    public FishDatabase fishDatabase;
    public MaterialDatabase materialDatabase;

    [Header("Inventory")]
    public EnhancedInventoryManager inventoryManager;

    [Header("Stamina System")]
    public StaminaFishingSystem staminaSystem;

    [Header("UI References")]
    private InventoryCanvasSetup inventorySetup;
    private SimpleCastButton castButton;
    private EquipmentManager equipmentManager;

    [Header("Debug Settings")]
    public bool showDebugWindow = false;
    public bool forceRarity = false;
    public FishRarity debugRarity = FishRarity.Legendary;
    public bool showRarityChances = true;

    [Header("Last Catch Info")]
    private FishData lastCaughtFish = null;
    private float lastCatchTime = 0f;
    private float showCatchDuration = 5f;

    [Header("Current Fishing State")]
    private bool isCasting = false;
    private bool lineIsDown = false;
    private bool fishOnHook = false;
    private FishData currentFish = null;
    private List<MaterialReward> currentMaterials = null;
    private BoatController boatController;
    private GameObject dynamicLineObject;
    private Coroutine currentFishingCoroutine = null;

    // PUBLIC PROPERTIES FOR BUTTON SYSTEM
    public bool IsReadyToCast => !isCasting && !lineIsDown && !fishOnHook;
    public bool IsFishing => isCasting || lineIsDown || fishOnHook;

    void Start()
    {
        SetupSystems();
        CreateFishingLine();

        inventorySetup = FindObjectOfType<InventoryCanvasSetup>();
        castButton = FindObjectOfType<SimpleCastButton>();
        equipmentManager = FindObjectOfType<EquipmentManager>();

        if (fishingRod != null)
            fishingRod.SetActive(false);
    }

    void CreateFishingLine()
    {
        dynamicLineObject = new GameObject("DynamicFishingLine");
        dynamicLineObject.transform.SetParent(transform);
        dynamicLineObject.transform.localPosition = Vector3.zero;

        fishingLine = dynamicLineObject.AddComponent<LineRenderer>();

        if (lineMaterial != null)
            fishingLine.material = lineMaterial;
        else
        {
            fishingLine.material = new Material(Shader.Find("Sprites/Default"));
            fishingLine.material.color = lineColor;
        }

        fishingLine.startColor = lineColor;
        fishingLine.endColor = lineColor;
        fishingLine.startWidth = lineWidth;
        fishingLine.endWidth = lineWidth * 0.5f;
        fishingLine.positionCount = 2;
        fishingLine.useWorldSpace = true;
        fishingLine.sortingLayerName = "Default";
        fishingLine.sortingOrder = 10;
        fishingLine.enabled = false;

        Debug.Log("Dynamic fishing line created!");
    }

    void SetupSystems()
    {
        boatController = FindObjectOfType<BoatController>();

        if (fishDatabase == null)
            fishDatabase = Resources.Load<FishDatabase>("FishDatabase");

        if (materialDatabase == null)
            materialDatabase = Resources.Load<MaterialDatabase>("MaterialDatabase");

        if (depthSlider != null)
        {
            depthSlider.minValue = 5f;
            depthSlider.maxValue = maxDepth;
            depthSlider.value = currentDepth;
            depthSlider.onValueChanged.AddListener(OnDepthChanged);
        }
    }

    void OnDepthChanged(float value)
    {
        currentDepth = value;
        if (depthText != null)
        {
            depthText.text = $"Βάθος: {currentDepth:F1}m";

            float distanceFromSweet = Mathf.Abs(currentDepth - sweetSpotDepth);
            bool inSweetSpot = distanceFromSweet <= sweetSpotRange;

            if (inSweetSpot)
            {
                depthText.color = Color.green;
                depthText.text += " 🎯";
            }
            else if (currentDepth < 10)
                depthText.color = Color.cyan;
            else if (currentDepth < 20)
                depthText.color = Color.blue;
            else
                depthText.color = new Color(0.5f, 0f, 1f);
        }

        if (showRarityChances)
        {
            CalculateAndShowRarityChances();
        }
    }

    void CalculateAndShowRarityChances()
    {
        float sweetSpotBonus = CalculateSweetSpotBonus();
        float depthBonus = currentDepth / maxDepth;
        float totalBonus = depthBonus + sweetSpotBonus;

        Debug.Log($"Rarity Chances at {currentDepth}m (Sweet Spot Bonus: {sweetSpotBonus:P0}):");
        Debug.Log($"   Common: {GetRarityChance(FishRarity.Common, totalBonus):P0}");
        Debug.Log($"   Uncommon: {GetRarityChance(FishRarity.Uncommon, totalBonus):P0}");
        Debug.Log($"   Rare: {GetRarityChance(FishRarity.Rare, totalBonus):P0}");
        Debug.Log($"   Epic: {GetRarityChance(FishRarity.Epic, totalBonus):P0}");
        Debug.Log($"   Legendary: {GetRarityChance(FishRarity.Legendary, totalBonus):P0}");
    }

    float GetRarityChance(FishRarity rarity, float bonus)
    {
        float baseChance = 0f;
        switch (rarity)
        {
            case FishRarity.Common: baseChance = 0.45f; break;
            case FishRarity.Uncommon: baseChance = 0.25f; break;
            case FishRarity.Rare: baseChance = 0.15f; break;
            case FishRarity.Epic: baseChance = 0.10f; break;
            case FishRarity.Legendary: baseChance = 0.05f; break;
        }

        if (rarity == FishRarity.Common)
            return Mathf.Max(0.1f, baseChance - bonus * 0.3f);
        else
            return Mathf.Min(0.3f, baseChance + bonus * 0.1f);
    }

    float CalculateSweetSpotBonus()
    {
        float distanceFromSweet = Mathf.Abs(currentDepth - sweetSpotDepth);

        if (distanceFromSweet <= sweetSpotRange)
        {
            float sweetPercent = 1f - (distanceFromSweet / sweetSpotRange);
            return sweetPercent * 0.5f;
        }

        return 0f;
    }

    public void OnCastButtonPressed()
    {
        // Block if inventory is open
        if (inventorySetup != null && inventorySetup.isInventoryOpen)
        {
            Debug.LogWarning("Cannot cast while inventory is open!");
            return;
        }

        if (boatController != null && boatController.isMoving)
        {
            Debug.LogWarning("Cannot cast while boat is moving!");
            return;
        }

        // Check equipment before casting
        if (equipmentManager != null && !equipmentManager.CanFish())
        {
            Debug.LogWarning("Cannot fish - check equipment!");
            return;
        }

        if (!isCasting && !lineIsDown && !fishOnHook)
        {
            // Notify equipment manager about cast
            if (equipmentManager != null)
            {
                equipmentManager.OnCastLine();
                
                // Update max depth based on equipment
                maxDepth = equipmentManager.totalMaxDepth;
                if (depthSlider != null)
                {
                    depthSlider.maxValue = maxDepth;
                    // Ensure current depth doesn't exceed new max
                    if (currentDepth > maxDepth)
                    {
                        currentDepth = maxDepth;
                        depthSlider.value = currentDepth;
                    }
                }
            }
            
            if (currentFishingCoroutine != null)
            {
                StopCoroutine(currentFishingCoroutine);
            }
            currentFishingCoroutine = StartCoroutine(DeepSeaCasting());
        }
    }

    IEnumerator DeepSeaCasting()
    {
        isCasting = true;
        Debug.Log($"Casting to {currentDepth}m depth!");

        if (boatController != null)
        {
            if (boatController.isMoving)
            {
                Debug.LogWarning("Cannot cast while moving!");
                isCasting = false;
                yield break;
            }

            boatController.StartFishing();
            Debug.Log("Boat movement LOCKED!");
        }

        if (fishingRod != null)
        {
            fishingRod.SetActive(true);
            Debug.Log("Rod activated!");
        }

        if (fishingLine != null)
        {
            fishingLine.enabled = true;

            Vector3 startPos = GetRodTipPosition();
            Vector3 deepPos = GetDeepPosition();

            fishingLine.positionCount = 2;
            fishingLine.SetPosition(0, startPos);
            fishingLine.SetPosition(1, startPos);

            Debug.Log($"Line animation starting. Target depth: {currentDepth}m");

            float sweetBonus = CalculateSweetSpotBonus();
            if (sweetBonus > 0)
            {
                Debug.Log($"SWEET SPOT! Bonus: {sweetBonus:P0}");
            }

            float animTime = currentDepth / 10f;
            float elapsed = 0f;

            while (elapsed < animTime)
            {
                // Check if inventory opened during casting
                if (inventorySetup != null && inventorySetup.isInventoryOpen)
                {
                    Debug.Log("Inventory opened - cancelling cast!");
                    yield return StartCoroutine(ReelInLine());
                    yield break;
                }

                elapsed += Time.deltaTime;
                float t = elapsed / animTime;
                float smoothT = Mathf.SmoothStep(0f, 1f, t);

                Vector3 currentEnd = Vector3.Lerp(startPos, deepPos, smoothT);
                float sway = Mathf.Sin(t * Mathf.PI * 2f) * 0.2f;
                currentEnd.x += sway;

                fishingLine.SetPosition(0, GetRodTipPosition());
                fishingLine.SetPosition(1, currentEnd);

                yield return null;
            }

            fishingLine.SetPosition(0, GetRodTipPosition());
            fishingLine.SetPosition(1, deepPos);

            Debug.Log("Line reached target depth!");
            PlaySplashEffect(deepPos);
        }
        else
        {
            Debug.LogError("FishingLine is null!");
            isCasting = false;
            yield break;
        }

        lineIsDown = true;
        isCasting = false;

        float waitTime = CalculateSweetSpotBonus() > 0 ?
            Random.Range(0.5f, 1.5f) : Random.Range(1f, 3f);

        Debug.Log($"Waiting {waitTime:F1} seconds for fish...");
        
        // Check for inventory opening while waiting
        float waitElapsed = 0f;
        while (waitElapsed < waitTime)
        {
            if (inventorySetup != null && inventorySetup.isInventoryOpen)
            {
                Debug.Log("Inventory opened - cancelling fishing!");
                yield return StartCoroutine(ReelInLine());
                yield break;
            }
            waitElapsed += Time.deltaTime;
            yield return null;
        }

        FishBites();
    }

    void FishBites()
    {
        Debug.Log("FISH BITES!");

        currentFish = GetFishBasedOnDepth();

        if (currentFish != null)
        {
            Debug.Log($"Caught: {currentFish.fishNameGreek} ({currentFish.rarity})");

            CreateFishGlow(currentFish.rarity);

            currentMaterials = RollForMaterials(currentFish);

            if (currentMaterials != null && currentMaterials.Count > 0)
            {
                Debug.Log("BONUS MATERIALS!");
                foreach (var mat in currentMaterials)
                {
                    Debug.Log($"  - {mat.material.materialNameGreek} x{mat.amount}");
                    if (mat.wasUltraRare)
                    {
                        ShowUltraRareEffect(mat);
                    }
                }
            }

            fishOnHook = true;

            if (staminaSystem != null)
            {
                staminaSystem.StartFishing(currentDepth, currentFish);
                StartCoroutine(PullFishUp());
            }
            else
            {
                Debug.Log("No stamina system - auto catching...");
                StartCoroutine(AutoCatch());
            }
        }
        else
        {
            Debug.LogWarning("No fish found in database!");
            StartCoroutine(ReelInLine());
        }
    }

    FishData GetFishBasedOnDepth()
    {
        if (fishDatabase == null)
        {
            Debug.LogError("Fish database is null!");
            return null;
        }

        int currentZone = 1;

        if (forceRarity)
        {
            Debug.Log($"DEBUG: Forcing {debugRarity} fish!");

            List<FishData> zoneFish = fishDatabase.GetFishForZone(currentZone);
            foreach (var fish in zoneFish)
            {
                if (fish.rarity == debugRarity)
                {
                    return fish;
                }
            }

            if (zoneFish.Count > 0)
                return zoneFish[0];
        }

        float depthBonus = currentDepth / maxDepth;
        float sweetSpotBonus = CalculateSweetSpotBonus();
        
        // Get equipment rarity bonus
        float equipmentBonus = 0f;
        if (equipmentManager != null)
        {
            equipmentBonus = equipmentManager.GetRarityModifier();
        }
        
        float totalBonus = Mathf.Clamp01(depthBonus * 0.5f + sweetSpotBonus + equipmentBonus);

        Debug.Log($"Fishing with bonuses - Depth: {depthBonus:F2}, Sweet: {sweetSpotBonus:F2}, Equipment: {equipmentBonus:F2}, Total: {totalBonus:F2}");

        FishData selectedFish = fishDatabase.GetRandomFish(currentZone, totalBonus);

        if (selectedFish != null)
        {
            Debug.Log($"Selected: {selectedFish.fishNameGreek} ({selectedFish.rarity})");

            if (sweetSpotBonus > 0 && selectedFish.rarity >= FishRarity.Rare)
            {
                Debug.Log($"SWEET SPOT CATCH! Got a {selectedFish.rarity} fish!");
            }
        }
        else
        {
            Debug.LogWarning("No fish returned from database!");
        }

        return selectedFish;
    }

    void CreateFishGlow(FishRarity rarity)
    {
        if (currentFishGlow != null)
        {
            Destroy(currentFishGlow);
        }

        currentFishGlow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        currentFishGlow.name = "FishGlow";
        currentFishGlow.transform.localScale = Vector3.one * 1f;

        if (fishingLine != null && fishingLine.enabled)
        {
            currentFishGlow.transform.position = fishingLine.GetPosition(1);
        }

        Collider col = currentFishGlow.GetComponent<Collider>();
        if (col != null) Destroy(col);

        Color glowColor = GetRarityColor(rarity);
        Renderer renderer = currentFishGlow.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.material = new Material(Shader.Find("Unlit/Color"));
            renderer.material.color = glowColor;
        }

        Debug.Log($"Fish glow created with color: {glowColor} for {rarity}");
    }

    Color GetRarityColor(FishRarity rarity)
    {
        switch (rarity)
        {
            case FishRarity.Common:
                return Color.white;
            case FishRarity.Uncommon:
                return Color.green;
            case FishRarity.Rare:
                return Color.blue;
            case FishRarity.Epic:
                return new Color(0.5f, 0f, 1f);
            case FishRarity.Legendary:
                return new Color(1f, 0.8f, 0f);
            case FishRarity.Mythic:
                return new Color(1f, 0f, 0f);
            default:
                return Color.gray;
        }
    }

    List<MaterialReward> RollForMaterials(FishData fish)
    {
        List<MaterialReward> rewards = new List<MaterialReward>();

        if (materialDatabase == null)
        {
            Debug.LogWarning("Material database is null");
            return rewards;
        }

        float materialChance = 0.3f;
        float rarityMultiplier = 1f;

        switch (fish.rarity)
        {
            case FishRarity.Common:
                materialChance = 0.2f;
                rarityMultiplier = 0.001f;
                break;
            case FishRarity.Uncommon:
                materialChance = 0.4f;
                rarityMultiplier = 0.01f;
                break;
            case FishRarity.Rare:
                materialChance = 0.5f;
                rarityMultiplier = 0.1f;
                break;
            case FishRarity.Epic:
                materialChance = 0.7f;
                rarityMultiplier = 0.5f;
                break;
            case FishRarity.Legendary:
                materialChance = 0.9f;
                rarityMultiplier = 1f;
                break;
            case FishRarity.Mythic:
                materialChance = 1.0f;
                rarityMultiplier = 2f;
                break;
        }

        if (Random.value > materialChance)
        {
            Debug.Log($"No materials from {fish.fishNameGreek} (chance was {materialChance:P0})");
            return rewards;
        }

        Debug.Log($"Material dropped from {fish.fishNameGreek}!");

        FishMaterialTable zoneTable = materialDatabase.GetZoneTable(fish.zoneLevel);
        if (zoneTable == null || zoneTable.possibleDrops.Count == 0)
        {
            Debug.LogWarning($"No material table for zone {fish.zoneLevel}");
            return rewards;
        }

        int materialCount = 1;
        if (fish.rarity >= FishRarity.Rare && Random.value < 0.3f)
            materialCount = 2;
        if (fish.rarity >= FishRarity.Legendary && Random.value < 0.2f)
            materialCount = 3;

        for (int i = 0; i < materialCount; i++)
        {
            MaterialDrop selectedMaterial = null;
            bool wasUltraRare = false;

            float totalWeight = 0f;
            foreach (var mat in zoneTable.possibleDrops)
            {
                float adjustedChance = mat.dropChance * rarityMultiplier;
                totalWeight += adjustedChance;
            }

            float roll = Random.Range(0f, totalWeight);
            float currentWeight = 0f;

            foreach (var mat in zoneTable.possibleDrops)
            {
                float adjustedChance = mat.dropChance * rarityMultiplier;
                currentWeight += adjustedChance;

                if (roll <= currentWeight)
                {
                    selectedMaterial = mat;

                    if (fish.rarity == FishRarity.Common && mat.rarity >= MaterialRarity.Epic)
                    {
                        wasUltraRare = true;
                        Debug.Log($"🌟 ULTRA RARE DROP! {mat.materialNameGreek} από COMMON ψάρι!");
                    }
                    break;
                }
            }

            if (selectedMaterial == null && zoneTable.possibleDrops.Count > 0)
            {
                selectedMaterial = zoneTable.possibleDrops[0];
            }

            if (selectedMaterial != null)
            {
                int amount = Random.Range(selectedMaterial.minAmount, selectedMaterial.maxAmount + 1);

                if (fish.rarity >= FishRarity.Epic)
                    amount += Random.Range(0, 2);

                MaterialReward reward = new MaterialReward
                {
                    material = selectedMaterial,
                    amount = amount,
                    wasUltraRare = wasUltraRare
                };

                rewards.Add(reward);
                Debug.Log($"   + {selectedMaterial.materialNameGreek} x{amount} ({selectedMaterial.rarity})");
            }
        }

        return rewards;
    }

    void ShowUltraRareEffect(MaterialReward reward)
    {
        Debug.Log("ULTRA RARE JACKPOT!");
        Debug.Log($"Got {reward.material.materialNameGreek} from a COMMON FISH!");
        Debug.Log($"Worth {reward.material.sellPrice * reward.amount} coins!");

#if UNITY_ANDROID || UNITY_IOS
       Handheld.Vibrate();
#endif
    }

    IEnumerator AutoCatch()
    {
        yield return new WaitForSeconds(2f);

        if (inventoryManager != null && currentFish != null)
        {
            inventoryManager.AddFish(currentFish, currentMaterials);
            Debug.Log("Fish added to inventory!");
            
            // Notify equipment about caught fish
            if (equipmentManager != null)
            {
                equipmentManager.OnFishCaught(currentFish);
            }
        }

        yield return StartCoroutine(ReelInLine());
    }

    IEnumerator PullFishUp()
    {
        while (staminaSystem != null && staminaSystem.isFishingActive)
        {
            // Check for inventory opening
            if (inventorySetup != null && inventorySetup.isInventoryOpen)
            {
                // Force stop stamina system
                staminaSystem.ForceStop();
                yield return StartCoroutine(ReelInLine());
                yield break;
            }

            float progress = staminaSystem.pullProgress / 100f;
            UpdateLinePullAnimation(progress);
            yield return null;
        }

        if (staminaSystem != null && staminaSystem.fishCaught)
        {
            if (inventoryManager != null && currentFish != null)
            {
                inventoryManager.AddFish(currentFish, currentMaterials);
                Debug.Log("Fish caught successfully and added to inventory!");
                
                // Notify equipment about caught fish
                if (equipmentManager != null)
                {
                    equipmentManager.OnFishCaught(currentFish);
                }
            }
        }
        else
        {
            Debug.Log("Fish escaped!");
        }

        yield return StartCoroutine(ReelInLine());
    }

    IEnumerator ReelInLine()
    {
        Debug.Log("Reeling in line...");

        if (fishingLine == null || !fishingLine.enabled)
        {
            Debug.LogWarning("Line not active, skipping reel animation");
            CleanupFishing();
            yield break;
        }

        float reelTime = 1f;
        float elapsed = 0f;

        Vector3 startPos = GetRodTipPosition();
        Vector3 currentEndPos = fishingLine.GetPosition(1);

        while (elapsed < reelTime)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / reelTime;
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            Vector3 newEnd = Vector3.Lerp(currentEndPos, startPos, smoothT);
            fishingLine.SetPosition(0, GetRodTipPosition());
            fishingLine.SetPosition(1, newEnd);

            if (currentFishGlow != null)
            {
                currentFishGlow.transform.position = newEnd;
            }

            yield return null;
        }

        fishingLine.SetPosition(0, GetRodTipPosition());
        fishingLine.SetPosition(1, GetRodTipPosition());

        CleanupFishing();
    }

    public void CleanupFishing()
    {
        // Stop any running coroutines
        if (currentFishingCoroutine != null)
        {
            StopCoroutine(currentFishingCoroutine);
            currentFishingCoroutine = null;
        }
        
        // Force stop stamina if it's active
        if (staminaSystem != null && staminaSystem.isFishingActive)
        {
            staminaSystem.ForceStop();
        }

        if (fishingRod != null)
        {
            fishingRod.SetActive(false);
            Debug.Log("Rod hidden!");
        }

        if (fishingLine != null)
        {
            fishingLine.enabled = false;
            Debug.Log("Line disabled!");
        }

        if (currentFishGlow != null)
        {
            Destroy(currentFishGlow);
            currentFishGlow = null;
            Debug.Log("Fish glow removed!");
        }

        if (boatController != null)
        {
            boatController.StopFishing();
            Debug.Log("Boat movement UNLOCKED!");
        }

        if (currentFish != null)
        {
            lastCaughtFish = currentFish;
            lastCatchTime = Time.time;
        }

        lineIsDown = false;
        isCasting = false;
        fishOnHook = false;
        currentFish = null;
        currentMaterials = null;
        currentFishingCoroutine = null;

        Debug.Log("Ready for next cast!");
    }
    
    // Public method to force stop everything
    public void ForceStopFishing()
    {
        Debug.Log("[FishingController] Force stopping all fishing activities!");
        
        // Stop ALL coroutines
        StopAllCoroutines();
        
        // Force cleanup everything
        CleanupFishing();
    }

    void PlaySplashEffect(Vector3 position)
    {
        Debug.Log($"SPLASH! Line hit the water at position: {position}");
    }

    Vector3 GetRodTipPosition()
    {
        if (rodTip != null) return rodTip.position;
        if (fishingRod != null) return fishingRod.transform.position + Vector3.right * 0.5f;
        return transform.position + Vector3.up * 0.5f;
    }

    Vector3 GetDeepPosition()
    {
        Vector3 boatPosition = transform.position;
        Vector3 castPosition = boatPosition + Vector3.right * castOffsetX;

        if (waterSurface != null)
        {
            castPosition.y = waterSurface.position.y;
        }

        return castPosition + Vector3.down * currentDepth;
    }

    void UpdateLinePullAnimation(float progress)
    {
        if (fishingLine == null || !fishingLine.enabled) return;

        Vector3 start = GetRodTipPosition();
        Vector3 deep = GetDeepPosition();
        Vector3 current = Vector3.Lerp(deep, start, progress);

        float struggle = Mathf.Sin(Time.time * 5f) * (1f - progress) * 0.3f;
        current.x += struggle;
        current.y += Mathf.Sin(Time.time * 8f) * (1f - progress) * 0.1f;

        fishingLine.SetPosition(0, start);
        fishingLine.SetPosition(1, current);

        if (currentFishGlow != null)
        {
            currentFishGlow.transform.position = current;

            float pulse = 1f + Mathf.Sin(Time.time * 3f) * 0.3f;
            currentFishGlow.transform.localScale = Vector3.one * pulse;
        }
    }

    void Update()
    {
        // Check for auto-cast button
        SimpleCastButton simpleCastButton = FindObjectOfType<SimpleCastButton>();

        if (Input.GetKeyDown(KeyCode.Space))
        {
            // Don't cast if auto-casting
            if (simpleCastButton != null && simpleCastButton.IsAutoCasting)
            {
                return;
            }

            if (inventorySetup != null && inventorySetup.isInventoryOpen)
            {
                return;
            }

            if (Time.timeScale == 0f)
            {
                return;
            }

            if (UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject != null)
            {
                return;
            }

            if (!isCasting && !lineIsDown && boatController != null && !boatController.isMoving)
            {
                OnCastButtonPressed();
            }
        }

        if (staminaSystem != null && staminaSystem.isFishingActive)
        {
            if (Input.GetMouseButtonDown(0))
            {
                // Don't tap if clicking on UI
                if (!UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
                {
                    staminaSystem.OnTapHelp();
                }
            }
        }
    }

    void OnGUI()
    {
        if (!showDebugWindow) return;

        GUI.skin.label.fontSize = 14;
        GUI.color = new Color(0, 0, 0, 0.7f);
        GUI.DrawTexture(new Rect(10, 200, 360, 200), Texture2D.whiteTexture);
        GUI.color = Color.white;

        GUILayout.BeginArea(new Rect(15, 205, 350, 190));

        GUILayout.Label("<b>Fishing Debug</b>");
        GUILayout.Space(5);

        GUILayout.Label($"Boat Moving: {(boatController != null ? boatController.isMoving.ToString() : "N/A")}");
        GUILayout.Label($"Line Down: {lineIsDown}");
        GUILayout.Label($"Current Depth: {currentDepth:F1}m");
        GUILayout.Label($"Max Depth: {maxDepth:F1}m (Equipment)");
        GUILayout.Label($"Ready to Cast: {IsReadyToCast}");
        GUILayout.Label($"Is Fishing: {IsFishing}");

        if (showSweetSpotDebug)
        {
            float sweetBonus = CalculateSweetSpotBonus();
            if (sweetBonus > 0)
            {
                GUI.color = Color.green;
                GUILayout.Label($"SWEET SPOT ACTIVE! Bonus: {sweetBonus:P0}");
            }
            else
            {
                GUI.color = Color.yellow;
                GUILayout.Label($"Sweet Spot: {sweetSpotDepth}m ±{sweetSpotRange}m");
            }
            GUI.color = Color.white;
        }

        if (currentFish != null)
        {
            GUI.color = GetRarityColor(currentFish.rarity);
            GUILayout.Label($"FISHING NOW: {currentFish.fishNameGreek}");
            GUILayout.Label($"Rarity: {currentFish.rarity}");
            GUI.color = Color.white;
        }
        else if (lastCaughtFish != null && (Time.time - lastCatchTime) < showCatchDuration)
        {
            GUI.color = GetRarityColor(lastCaughtFish.rarity);
            GUILayout.Label($"LAST CATCH: {lastCaughtFish.fishNameGreek}");
            GUILayout.Label($"Rarity: {lastCaughtFish.rarity}");
            GUILayout.Label($"Weight: {lastCaughtFish.weight:F1}kg - Value: {lastCaughtFish.sellPrice} coins");
            GUI.color = Color.white;
        }

        if (inventoryManager != null)
        {
            GUILayout.Space(5);
            GUILayout.Label($"Inventory: {inventoryManager.caughtFishList.Count}/{inventoryManager.maxCapacity} fish");
            GUILayout.Label($"Total Weight: {inventoryManager.currentWeight:F1}/{inventoryManager.maxWeight}kg");
        }

        GUILayout.EndArea();
        GUI.color = Color.white;
    }

    void OnDestroy()
    {
        if (dynamicLineObject != null)
        {
            Destroy(dynamicLineObject);
        }

        if (currentFishGlow != null)
        {
            Destroy(currentFishGlow);
        }
    }
}