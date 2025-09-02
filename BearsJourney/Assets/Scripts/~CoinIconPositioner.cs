using UnityEngine;
using UnityEngine.UI;

public class CoinIconPositioner : MonoBehaviour
{
    [Header("References")]
    public Text coinsText; // Legacy UI Text component
    public RectTransform coinIcon;
    
    [Header("Settings")]
    public float spacing = 30f; // Spacing between text and coin icon
    
    [Header("Debug")]
    public bool enableDebugLogs = true;
    
    private string lastTextValue = "";
    
    void Start()
    {
        if (coinIcon != null)
        {
            coinIcon.gameObject.SetActive(true);
            if (enableDebugLogs)
                Debug.Log("[CoinPositioner] Start - Coin icon activated");
        }
    }
    
    void Update()
    {
        // Only update position when text changes
        if (coinsText != null && coinsText.text != lastTextValue)
        {
            lastTextValue = coinsText.text;
            PositionCoinIcon();
        }
    }
    
    void PositionCoinIcon()
    {
        if (coinsText == null || coinIcon == null) 
        {
            if (enableDebugLogs)
                Debug.LogWarning("[CoinPositioner] Missing references!");
            return;
        }
        
        // Simple approach - just use text's preferred width
        float textWidth = coinsText.preferredWidth;
        Vector3 textPos = coinsText.transform.localPosition;
        
        // Position icon to the right
        Vector3 iconPos = new Vector3(
            textPos.x + textWidth + spacing,
            textPos.y,
            textPos.z
        );
        
        if (enableDebugLogs)
        {
            Debug.Log($"[CoinPositioner] Text: '{coinsText.text}' | TextWidth: {textWidth} | Icon pos: {iconPos}");
        }
        
        coinIcon.localPosition = iconPos;
        
        // Ensure coin icon stays active
        if (!coinIcon.gameObject.activeSelf)
        {
            coinIcon.gameObject.SetActive(true);
            if (enableDebugLogs)
                Debug.Log("[CoinPositioner] Reactivated coin icon");
        }
    }
}