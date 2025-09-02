using UnityEngine;

public class NoPauseManager : MonoBehaviour
{
    private bool allowPause = false;
    
    void Awake()
    {
        // Make this persist across scenes if needed
        DontDestroyOnLoad(gameObject);
    }
    
    void Update()
    {
        // Always keep the game running
        if (Time.timeScale == 0f && !allowPause)
        {
            Time.timeScale = 1f;
            Debug.Log("[NoPauseManager] Prevented pause!");
        }
        
        // Optional: Allow pause with Escape key only
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            TogglePause();
        }
    }
    
    public void TogglePause()
    {
        if (allowPause)
        {
            // Unpause
            allowPause = false;
            Time.timeScale = 1f;
            Debug.Log("Game Unpaused");
        }
        else
        {
            // Pause
            allowPause = true;
            Time.timeScale = 0f;
            Debug.Log("Game Paused");
        }
    }
    
    public void ForceUnpause()
    {
        allowPause = false;
        Time.timeScale = 1f;
    }
    
    void OnApplicationPause(bool pauseStatus)
    {
        // For mobile - keep running when app loses focus
        if (!pauseStatus && !allowPause)
        {
            Time.timeScale = 1f;
        }
    }
    
    void OnApplicationFocus(bool hasFocus)
    {
        // Keep running when window loses focus
        if (hasFocus && !allowPause)
        {
            Time.timeScale = 1f;
        }
    }
}