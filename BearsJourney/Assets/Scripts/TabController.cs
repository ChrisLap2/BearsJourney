using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using UnityEngine.EventSystems;

public class TabController : MonoBehaviour
{
    [System.Serializable]
    public class TabButton
    {
        public string tabName;
        public string tabNameGreek; // Ελληνικό όνομα
        public Button button;
        public Image backgroundImage;
        public TextMeshProUGUI tabText;
        public GameObject contentPanel;
        public Sprite tabIcon; // Optional icon
        public Color activeColor = new Color(0.2f, 0.5f, 0.8f, 1f); // Nice blue
        public Color inactiveColor = new Color(0.85f, 0.85f, 0.85f, 1f); // Light gray
        public Color hoverColor = new Color(0.7f, 0.7f, 0.8f, 1f);
        public Color textActiveColor = Color.white;
        public Color textInactiveColor = new Color(0.3f, 0.3f, 0.3f, 1f);
    }
    
    [Header("Tab Configuration")]
    public List<TabButton> tabs = new List<TabButton>();
    public int defaultTabIndex = 0;
    
    [Header("Tab Layout Settings")]
    [Range(100f, 300f)]
    public float tabMinWidth = 300f; // Minimum width για κάθε tab
    [Range(30f, 80f)]
    public float tabHeight = 45f; // Ύψος των tabs
    [Range(0f, 20f)]
    public float tabSpacing = 5f; // Κενό μεταξύ tabs
    public bool stretchToFillWidth = true; // Αν true, τα tabs θα καλύπτουν όλο το πλάτος
    public bool equalWidthTabs = true; // Αν true, όλα τα tabs θα έχουν ίδιο πλάτος
    
    [Header("Visual Settings")]
    public float selectedScale = 1.02f;
    public float normalScale = 1f;
    public float animationSpeed = 10f;
    public bool useIconsInTabs = false;
    public float iconSize = 24f;
    
    [Header("Border & Style")]
    public bool useBorderEffect = true;
    public Color borderColor = new Color(1f, 1f, 1f, 0.8f);
    public float borderWidth = 2f;
    public bool useRoundedCorners = true;
    public Sprite roundedTabSprite; // Sprite για rounded corners
    public Sprite normalTabSprite; // Normal sprite για tabs
    
    [Header("Font Settings")]
    public int activeFontSize = 16;
    public int inactiveFontSize = 14;
    public bool useBoldWhenActive = true;
    
    [Header("Container References")]
    public RectTransform tabContainer; // Το parent container των tabs
    public LayoutGroup layoutGroup; // HorizontalLayoutGroup component
    
    private int currentTabIndex = -1;
    private BaseShopManager shopManager;
    private Dictionary<TabButton, EventTrigger> eventTriggers = new Dictionary<TabButton, EventTrigger>();
    private List<RectTransform> tabRectTransforms = new List<RectTransform>();
    
    void Start()
    {
        shopManager = GetComponentInParent<BaseShopManager>();
        if (shopManager == null)
        {
            shopManager = FindObjectOfType<BaseShopManager>();
        }
        
        // Setup container if not assigned
        if (tabContainer == null)
        {
            tabContainer = GetComponent<RectTransform>();
        }
        
        // Get or add LayoutGroup
        if (layoutGroup == null)
        {
            layoutGroup = tabContainer.GetComponent<HorizontalLayoutGroup>();
            if (layoutGroup == null)
            {
                layoutGroup = tabContainer.gameObject.AddComponent<HorizontalLayoutGroup>();
            }
        }
        
        ConfigureLayoutGroup();
        SetupTabs();
        AdjustTabSizes();
        SelectTab(defaultTabIndex);
    }
    
    void ConfigureLayoutGroup()
    {
        if (layoutGroup is HorizontalLayoutGroup horizontalLayout)
        {
            horizontalLayout.spacing = tabSpacing;
            horizontalLayout.childAlignment = TextAnchor.MiddleCenter;
            horizontalLayout.childControlWidth = stretchToFillWidth;
            horizontalLayout.childControlHeight = true;
            horizontalLayout.childForceExpandWidth = stretchToFillWidth;
            horizontalLayout.childForceExpandHeight = false;
            horizontalLayout.padding = new RectOffset(10, 10, 5, 5);
        }
    }
    
    void SetupTabs()
    {
        tabRectTransforms.Clear();
        
        for (int i = 0; i < tabs.Count; i++)
        {
            int index = i; // Capture for closure
            TabButton tab = tabs[i];
            
            if (tab.button != null)
            {
                // Get RectTransform
                RectTransform tabRect = tab.button.GetComponent<RectTransform>();
                tabRectTransforms.Add(tabRect);
                
                // Clear existing listeners
                tab.button.onClick.RemoveAllListeners();
                
                // Add click listener
                tab.button.onClick.AddListener(() => SelectTab(index));
                
                // Setup hover effects
                AddHoverEffects(tab);
                
                // Get components
                if (tab.backgroundImage == null)
                {
                    tab.backgroundImage = tab.button.GetComponent<Image>();
                }
                
                if (tab.tabText == null)
                {
                    tab.tabText = tab.button.GetComponentInChildren<TextMeshProUGUI>();
                }
                
                // Setup tab appearance
                SetupTabAppearance(tab, i);
                
                // Set initial inactive state
                SetTabInactive(tab);
            }
        }
    }
    
    void SetupTabAppearance(TabButton tab, int index)
    {
        // Apply sprite
        if (tab.backgroundImage != null)
        {
            if (useRoundedCorners && roundedTabSprite != null)
            {
                tab.backgroundImage.sprite = roundedTabSprite;
                tab.backgroundImage.type = Image.Type.Sliced;
            }
            else if (normalTabSprite != null)
            {
                tab.backgroundImage.sprite = normalTabSprite;
                tab.backgroundImage.type = Image.Type.Sliced;
            }
        }
        
        // Setup text
        if (tab.tabText != null)
        {
            // Use Greek name if available, otherwise English
            tab.tabText.text = !string.IsNullOrEmpty(tab.tabNameGreek) ? tab.tabNameGreek : tab.tabName;
            tab.tabText.fontSize = inactiveFontSize;
            tab.tabText.alignment = TextAlignmentOptions.Center;
            tab.tabText.margin = new Vector4(10, 5, 10, 5); // Add padding
        }
        
        // Add icon if enabled
        if (useIconsInTabs && tab.tabIcon != null)
        {
            AddTabIcon(tab);
        }
    }
    
    void AddTabIcon(TabButton tab)
    {
        // Check if icon already exists
        Transform existingIcon = tab.button.transform.Find("TabIcon");
        if (existingIcon != null) return;
        
        // Create icon GameObject
        GameObject iconObj = new GameObject("TabIcon");
        iconObj.transform.SetParent(tab.button.transform, false);
        
        // Add Image component
        Image iconImage = iconObj.AddComponent<Image>();
        iconImage.sprite = tab.tabIcon;
        iconImage.preserveAspect = true;
        
        // Setup RectTransform
        RectTransform iconRect = iconObj.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0f, 0.5f);
        iconRect.anchorMax = new Vector2(0f, 0.5f);
        iconRect.pivot = new Vector2(0f, 0.5f);
        iconRect.sizeDelta = new Vector2(iconSize, iconSize);
        iconRect.anchoredPosition = new Vector2(10f, 0f);
        
        // Adjust text position if icon exists
        if (tab.tabText != null)
        {
            RectTransform textRect = tab.tabText.GetComponent<RectTransform>();
            textRect.offsetMin = new Vector2(iconSize + 15f, textRect.offsetMin.y);
        }
    }
    
    void AdjustTabSizes()
    {
        if (tabRectTransforms.Count == 0) return;
        
        // Set height for all tabs
        foreach (var rectTransform in tabRectTransforms)
        {
            if (rectTransform != null)
            {
                // Set preferred height
                LayoutElement layoutElement = rectTransform.GetComponent<LayoutElement>();
                if (layoutElement == null)
                {
                    layoutElement = rectTransform.gameObject.AddComponent<LayoutElement>();
                }
                
                layoutElement.preferredHeight = tabHeight;
                layoutElement.minHeight = tabHeight;
                
                if (equalWidthTabs)
                {
                    // Calculate equal width
                    float totalWidth = tabContainer.rect.width - 20f; // Padding
                    float availableWidth = totalWidth - (tabSpacing * (tabs.Count - 1));
                    float tabWidth = availableWidth / tabs.Count;
                    
                    layoutElement.preferredWidth = Mathf.Max(tabWidth, tabMinWidth);
                    layoutElement.minWidth = tabMinWidth;
                }
                else
                {
                    // Use minimum width
                    layoutElement.minWidth = tabMinWidth;
                    layoutElement.preferredWidth = tabMinWidth;
                }
                
                layoutElement.flexibleWidth = stretchToFillWidth ? 1f : 0f;
            }
        }
    }
    
    void AddHoverEffects(TabButton tab)
    {
        // Get or add Event Trigger component
        EventTrigger eventTrigger = tab.button.gameObject.GetComponent<EventTrigger>();
        if (eventTrigger == null)
        {
            eventTrigger = tab.button.gameObject.AddComponent<EventTrigger>();
        }
        
        // Clear existing triggers
        eventTrigger.triggers.Clear();
        
        // Pointer Enter
        EventTrigger.Entry pointerEnter = new EventTrigger.Entry();
        pointerEnter.eventID = EventTriggerType.PointerEnter;
        pointerEnter.callback.AddListener((data) => { OnTabHover(tab, true); });
        eventTrigger.triggers.Add(pointerEnter);
        
        // Pointer Exit
        EventTrigger.Entry pointerExit = new EventTrigger.Entry();
        pointerExit.eventID = EventTriggerType.PointerExit;
        pointerExit.callback.AddListener((data) => { OnTabHover(tab, false); });
        eventTrigger.triggers.Add(pointerExit);
        
        // Store reference
        eventTriggers[tab] = eventTrigger;
    }
    
    void OnTabHover(TabButton tab, bool isHovering)
    {
        if (tabs.IndexOf(tab) == currentTabIndex) return; // Don't affect active tab
        
        if (isHovering)
        {
            // Hover effect
            if (tab.backgroundImage != null)
            {
                tab.backgroundImage.color = tab.hoverColor;
            }
            
            tab.button.transform.localScale = Vector3.one * 1.01f;
            
            // Text effect
            if (tab.tabText != null)
            {
                tab.tabText.color = Color.Lerp(tab.textInactiveColor, tab.textActiveColor, 0.5f);
            }
        }
        else
        {
            // Reset to inactive
            SetTabInactive(tab);
        }
    }
    
    public void SelectTab(int index)
    {
        if (index < 0 || index >= tabs.Count) return;
        if (index == currentTabIndex) return; // Already selected
        
        Debug.Log($"[TabController] Selecting tab {index}: {tabs[index].tabName}");
        
        // Deactivate previous tab
        if (currentTabIndex >= 0 && currentTabIndex < tabs.Count)
        {
            DeactivateTab(tabs[currentTabIndex]);
        }
        
        // Activate new tab
        currentTabIndex = index;
        ActivateTab(tabs[index]);
        
        // Notify shop manager
        NotifyShopManager(index);
    }
    
    void ActivateTab(TabButton tab)
    {
        // Visual changes
        if (tab.backgroundImage != null)
        {
            tab.backgroundImage.color = tab.activeColor;
        }
        
        if (tab.tabText != null)
        {
            if (useBoldWhenActive)
            {
                tab.tabText.fontStyle = FontStyles.Bold;
            }
            tab.tabText.color = tab.textActiveColor;
            tab.tabText.fontSize = activeFontSize;
        }
        
        // Scale effect
        tab.button.transform.localScale = Vector3.one * selectedScale;
        
        // Show content panel
        if (tab.contentPanel != null)
        {
            tab.contentPanel.SetActive(true);
        }
        
        // Add selected border
        if (useBorderEffect)
        {
            AddBorder(tab);
        }
        
        // Add shadow/glow effect
        AddGlowEffect(tab);
    }
    
    void DeactivateTab(TabButton tab)
    {
        SetTabInactive(tab);
        
        // Hide content panel
        if (tab.contentPanel != null)
        {
            tab.contentPanel.SetActive(false);
        }
        
        // Remove border
        if (useBorderEffect)
        {
            RemoveBorder(tab);
        }
        
        // Remove glow
        RemoveGlowEffect(tab);
    }
    
    void SetTabInactive(TabButton tab)
    {
        // Visual reset
        if (tab.backgroundImage != null)
        {
            tab.backgroundImage.color = tab.inactiveColor;
        }
        
        if (tab.tabText != null)
        {
            tab.tabText.fontStyle = FontStyles.Normal;
            tab.tabText.color = tab.textInactiveColor;
            tab.tabText.fontSize = inactiveFontSize;
        }
        
        // Reset scale
        tab.button.transform.localScale = Vector3.one * normalScale;
    }
    
    void AddBorder(TabButton tab)
    {
        // Check if border already exists
        Transform existingBorder = tab.button.transform.Find("TabBorder");
        if (existingBorder != null) return;
        
        // Create border GameObject
        GameObject border = new GameObject("TabBorder");
        border.transform.SetParent(tab.button.transform, false);
        
        // Add Image component
        Image borderImage = border.AddComponent<Image>();
        borderImage.color = borderColor;
        
        // Setup RectTransform to be slightly larger
        RectTransform borderRect = border.GetComponent<RectTransform>();
        borderRect.anchorMin = Vector2.zero;
        borderRect.anchorMax = Vector2.one;
        borderRect.sizeDelta = new Vector2(borderWidth * 2, borderWidth * 2);
        borderRect.anchoredPosition = Vector2.zero;
        
        // Use same sprite if rounded
        if (useRoundedCorners && roundedTabSprite != null)
        {
            borderImage.sprite = roundedTabSprite;
            borderImage.type = Image.Type.Sliced;
        }
        
        // Move border behind button content
        border.transform.SetSiblingIndex(0);
    }
    
    void RemoveBorder(TabButton tab)
    {
        Transform border = tab.button.transform.Find("TabBorder");
        if (border != null)
        {
            Destroy(border.gameObject);
        }
    }
    
    void AddGlowEffect(TabButton tab)
    {
        // Check if glow already exists
        Transform existingGlow = tab.button.transform.Find("TabGlow");
        if (existingGlow != null) return;
        
        // Create glow GameObject
        GameObject glow = new GameObject("TabGlow");
        glow.transform.SetParent(tab.button.transform, false);
        
        // Add Image component
        Image glowImage = glow.AddComponent<Image>();
        glowImage.color = new Color(1f, 1f, 1f, 0.2f);
        
        // Setup RectTransform
        RectTransform glowRect = glow.GetComponent<RectTransform>();
        glowRect.anchorMin = Vector2.zero;
        glowRect.anchorMax = Vector2.one;
        glowRect.sizeDelta = new Vector2(10, 10);
        glowRect.anchoredPosition = Vector2.zero;
        
        // Use same sprite if rounded
        if (useRoundedCorners && roundedTabSprite != null)
        {
            glowImage.sprite = roundedTabSprite;
            glowImage.type = Image.Type.Sliced;
        }
        
        // Move glow behind content but above border
        glow.transform.SetSiblingIndex(1);
        
        // Add animation component
        TabGlowAnimation glowAnim = glow.AddComponent<TabGlowAnimation>();
        glowAnim.glowImage = glowImage;
    }
    
    void RemoveGlowEffect(TabButton tab)
    {
        Transform glow = tab.button.transform.Find("TabGlow");
        if (glow != null)
        {
            Destroy(glow.gameObject);
        }
    }
    
    void NotifyShopManager(int tabIndex)
    {
        if (shopManager == null) return;
        
        string tabName = tabs[tabIndex].tabName.ToLower();
        
        Debug.Log($"[TabController] Notifying shop manager: {tabName}");
        
        // Check for both English and Greek names
        if (tabName.Contains("fish") || tabName.Contains("ψάρ") || tabName.Contains("ψαρ"))
        {
            shopManager.ShowCategory(ShopItemType.FishingLine);
        }
        else if (tabName.Contains("boat") || tabName.Contains("βάρκ") || tabName.Contains("βαρκ"))
        {
            shopManager.ShowCategory(ShopItemType.Boat);
        }
        else if (tabName.Contains("upgrade") || tabName.Contains("αναβ"))
        {
            shopManager.ShowUpgradePanel();
        }
        else if (tabName.Contains("sell") || tabName.Contains("πώλ") || tabName.Contains("πωλ"))
        {
            shopManager.ShowSellPanel();
        }
    }
    
    // Public methods for external control
    public void SelectFishingTab() => SelectTab(0);
    public void SelectBoatTab() => SelectTab(1);
    public void SelectUpgradeTab() => SelectTab(2);
    public void SelectSellTab() => SelectTab(3);
    
    public void SelectTabByName(string name)
    {
        for (int i = 0; i < tabs.Count; i++)
        {
            if (tabs[i].tabName.ToLower().Contains(name.ToLower()) ||
                tabs[i].tabNameGreek.ToLower().Contains(name.ToLower()))
            {
                SelectTab(i);
                return;
            }
        }
    }
    
    void Update()
    {
        // Smooth scale animations
        for (int i = 0; i < tabs.Count; i++)
        {
            if (tabs[i].button == null) continue;
            
            float targetScale = (i == currentTabIndex) ? selectedScale : normalScale;
            Vector3 currentScale = tabs[i].button.transform.localScale;
            Vector3 newScale = Vector3.Lerp(currentScale, Vector3.one * targetScale, Time.deltaTime * animationSpeed);
            tabs[i].button.transform.localScale = newScale;
        }
        
        // Keyboard shortcuts
        if (Input.GetKeyDown(KeyCode.Alpha1)) SelectTab(0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) SelectTab(1);
        if (Input.GetKeyDown(KeyCode.Alpha3)) SelectTab(2);
        if (Input.GetKeyDown(KeyCode.Alpha4)) SelectTab(3);
    }
    
    // Call this when window is resized
    public void RefreshTabLayout()
    {
        AdjustTabSizes();
    }
    
    void OnRectTransformDimensionsChange()
    {
        // Refresh layout when container size changes
        if (tabContainer != null && Application.isPlaying)
        {
            AdjustTabSizes();
        }
    }
}

// Helper component for glow animation
public class TabGlowAnimation : MonoBehaviour
{
    public Image glowImage;
    private float glowIntensity = 0.2f;
    private float glowSpeed = 2f;
    
    void Update()
    {
        if (glowImage != null)
        {
            float alpha = Mathf.Sin(Time.time * glowSpeed) * 0.1f + glowIntensity;
            Color c = glowImage.color;
            c.a = alpha;
            glowImage.color = c;
        }
    }
}