using UnityEngine;
using System;

public class AutoCastManager : MonoBehaviour
{
    // Singleton pattern
    private static AutoCastManager _instance;
    public static AutoCastManager Instance
    {
        get
        {
            if (_instance == null)
            {
                GameObject go = new GameObject("AutoCastManager");
                _instance = go.AddComponent<AutoCastManager>();
                DontDestroyOnLoad(go);
            }
            return _instance;
        }
    }

    // Auto-cast state
    private bool isAutoCasting = false;
    public bool IsAutoCasting => isAutoCasting;

    // Events
    public static event Action<bool> OnAutoCastStateChanged;

    void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void StartAutoCast()
    {
        if (!isAutoCasting)
        {
            isAutoCasting = true;
            Debug.Log("[AutoCastManager] Auto-cast started");
            OnAutoCastStateChanged?.Invoke(true);
        }
    }

    public void StopAutoCast()
    {
        if (isAutoCasting)
        {
            isAutoCasting = false;
            Debug.Log("[AutoCastManager] Auto-cast stopped");
            OnAutoCastStateChanged?.Invoke(false);
        }
    }

    public void ToggleAutoCast()
    {
        if (isAutoCasting)
            StopAutoCast();
        else
            StartAutoCast();
    }

    void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }
    }
}