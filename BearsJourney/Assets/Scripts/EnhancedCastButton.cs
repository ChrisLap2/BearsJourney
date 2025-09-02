using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections;

public class EnhancedCastButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [Header("Button References")]
    public Button castButton;
    public Image buttonImage;
    public Sprite normalSprite;
    public Sprite autoCastSprite;

    [Header("Hold Settings")]
    public float holdDuration = 1f;
    public float stopHoldDuration = 2f;
    public Color holdingColor = new Color(0.8f, 0.8f, 1f);
    public Color autoCastColor = new Color(0.5f, 1f, 0.5f);
    public Color stoppingColor = new Color(1f, 0.5f, 0.5f);

    [Header("Auto-Cast Settings")]
    public float castInterval = 12f;

    [Header("Auto-Cast UI")]
    public GameObject autoCastIndicator;

    private EnhancedFishingController fishingController;
    private EnhancedInventoryManager inventoryManager;
    private BoatController boatController;

    private bool isHolding = false;
    private float holdTimer = 0f;
    private float nextCastTime = 0f;
    private int castCount = 0;
    private bool isStoppingAutocast = false;

    public bool IsAutoCasting => AutoCastManager.Instance != null && AutoCastManager.Instance.IsAutoCasting;

    void Start()
    {
        // ”«Ã¡Õ‘… œ: Prevent Unity pause
        if (Application.isPlaying)
        {
            Time.timeScale = 1f;
        }

        if (castButton == null)
            castButton = GetComponent<Button>();

        if (buttonImage == null)
            buttonImage = GetComponent<Image>();

        fishingController = FindObjectOfType<EnhancedFishingController>();
        inventoryManager = FindObjectOfType<EnhancedInventoryManager>();
        boatController = FindObjectOfType<BoatController>();

        castButton.onClick.RemoveAllListeners();

        if (autoCastIndicator != null)
            autoCastIndicator.SetActive(false);

        AutoCastManager.OnAutoCastStateChanged += OnAutoCastStateChanged;
    }

    void OnDestroy()
    {
        AutoCastManager.OnAutoCastStateChanged -= OnAutoCastStateChanged;
    }

    void OnAutoCastStateChanged(bool isAutoCasting)
    {
        if (isAutoCasting)
        {
            if (buttonImage != null)
            {
                buttonImage.color = autoCastColor;
                if (autoCastSprite != null)
                    buttonImage.sprite = autoCastSprite;
            }

            if (autoCastIndicator != null)
                autoCastIndicator.SetActive(true);
        }
        else
        {
            if (buttonImage != null)
            {
                buttonImage.color = Color.white;
                if (normalSprite != null)
                    buttonImage.sprite = normalSprite;
            }

            if (autoCastIndicator != null)
                autoCastIndicator.SetActive(false);
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        isHolding = true;
        holdTimer = 0f;

        if (IsAutoCasting)
        {
            isStoppingAutocast = true;
            if (buttonImage != null)
                buttonImage.color = stoppingColor;
        }
        else
        {
            if (buttonImage != null)
                buttonImage.color = holdingColor;
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (isHolding)
        {
            isHolding = false;
            isStoppingAutocast = false;

            if (buttonImage != null && !IsAutoCasting)
                buttonImage.color = Color.white;
            else if (buttonImage != null && IsAutoCasting)
                buttonImage.color = autoCastColor;

            if (!IsAutoCasting && holdTimer < holdDuration)
            {
                OnNormalClick();
            }

            holdTimer = 0f;
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        // ¡Ì ˆ˝„ÂÈ ÙÔ pointer, ÛÙ·Ï‹Ù· ÙÔ holding
        if (isHolding)
        {
            isHolding = false;
            isStoppingAutocast = false;
            holdTimer = 0f;

            if (buttonImage != null && !IsAutoCasting)
                buttonImage.color = Color.white;
            else if (buttonImage != null && IsAutoCasting)
                buttonImage.color = autoCastColor;
        }
    }

    void Update()
    {
        // ”«Ã¡Õ‘… œ: Ensure game never pauses
        if (Time.timeScale == 0f && Application.isPlaying)
        {
            Time.timeScale = 1f;
            Debug.LogWarning("Prevented unwanted pause!");
        }

        // Check hold „È· start ﬁ stop
        if (isHolding)
        {
            holdTimer += Time.deltaTime;

            if (IsAutoCasting && isStoppingAutocast)
            {
                if (holdTimer >= stopHoldDuration)
                {
                    StopAutoCast();
                    isHolding = false;
                    isStoppingAutocast = false;
                }
                else
                {
                    float stopProgress = holdTimer / stopHoldDuration;
                    if (buttonImage != null)
                    {
                        buttonImage.color = Color.Lerp(autoCastColor, stoppingColor, stopProgress);
                    }
                }
            }
            else if (!IsAutoCasting)
            {
                if (holdTimer >= holdDuration)
                {
                    StartAutoCast();
                    isHolding = false;
                }
                else
                {
                    float startProgress = holdTimer / holdDuration;
                    if (buttonImage != null)
                    {
                        buttonImage.color = Color.Lerp(Color.white, holdingColor, startProgress);
                    }
                }
            }
        }

        // AUTO-CAST LOOP
        if (IsAutoCasting)
        {
            if (Time.time >= nextCastTime)
            {
                TryAutoCast();
            }

            if (!gameObject.activeInHierarchy)
            {
                gameObject.SetActive(true);
            }
        }
    }

    void TryAutoCast()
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
                Debug.Log("Inventory full! Auto-cast continues but can't cast.");
                nextCastTime = Time.time + 2f;
            }
        }
        else
        {
            nextCastTime = Time.time + 1f;
        }
    }

    void OnNormalClick()
    {
        if (IsAutoCasting) return;

        if (fishingController != null)
        {
            fishingController.OnCastButtonPressed();
        }
    }

    void StartAutoCast()
    {
        castCount = 0;
        nextCastTime = Time.time + 2f;

        if (AutoCastManager.Instance != null)
        {
            AutoCastManager.Instance.StartAutoCast();
        }

        Debug.Log("AUTO-CAST: ON (Hold 2 seconds to stop)");
    }

    void StopAutoCast()
    {
        if (AutoCastManager.Instance != null)
        {
            AutoCastManager.Instance.StopAutoCast();
        }

        if (boatController != null)
        {
            boatController.StopFishing();
            boatController.timeSinceLastMove = 0f;
            boatController.isMoving = false;
            Debug.Log("[EnhancedCastButton] Reset boat state - fishing stopped");
        }

        if (fishingController != null)
        {
            fishingController.CleanupFishing();
        }

        StartCoroutine(ForceButtonUpdate());

        Debug.Log($"AUTO-CAST: OFF ({castCount} casts) - Boat can move now");
        castCount = 0;
    }

    IEnumerator ForceButtonUpdate()
    {
        yield return null;

        if (gameObject != null)
        {
            gameObject.SetActive(true);
        }

        if (buttonImage != null)
        {
            buttonImage.color = Color.white;
            if (normalSprite != null)
                buttonImage.sprite = normalSprite;
        }
    }

    void OnGUI()
    {
        if (IsAutoCasting)
        {
            GUI.skin.label.fontSize = 20;
            GUI.color = Color.green;
            GUI.Label(new Rect(Screen.width / 2 - 100, 50, 200, 40), "AUTO-FISHING ON");
            GUI.Label(new Rect(Screen.width / 2 - 150, 80, 300, 40), "Hold button 2 sec to stop");

            GUI.color = Color.white;
            GUI.Label(new Rect(Screen.width / 2 - 50, 110, 100, 40), $"Casts: {castCount}");

            if (isHolding && isStoppingAutocast)
            {
                GUI.color = Color.red;
                float stopProgress = (holdTimer / stopHoldDuration) * 100f;
                GUI.Label(new Rect(Screen.width / 2 - 75, 140, 150, 40), $"Stopping... {stopProgress:F0}%");
            }
        }
    }
}