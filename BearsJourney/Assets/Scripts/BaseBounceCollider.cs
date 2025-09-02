using UnityEngine;

public class BaseBounceCollider : MonoBehaviour
{
    [Header("Bounce Settings")]
    public float bounceDistance = 0.2f; // ΠΟΛΥ μικρό
    public float bounceDuration = 0.15f; // Πολύ γρήγορο
    public float triggerX = -5f;
    
    [Header("Effects")]
    public AudioClip hitSound;
    
    private AudioSource audioSource;
    private GameObject boat;
    private bool isBouncing = false;
    private bool hasTriggered = false;
    
    void Start()
    {
        boat = GameObject.FindWithTag("Player");
        if (boat == null)
        {
            BoatController boatController = FindObjectOfType<BoatController>();
            if (boatController != null)
                boat = boatController.gameObject;
        }
        
        if (hitSound != null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
                audioSource = gameObject.AddComponent<AudioSource>();
        }
    }
    
    void Update()
    {
        if (boat == null || isBouncing) return;
        
        // Trigger στο -5
        if (boat.transform.position.x <= triggerX && !hasTriggered)
        {
            hasTriggered = true;
            StartCoroutine(TinyBounce());
        }
        
        // Reset
        if (boat.transform.position.x > triggerX + 0.5f)
        {
            hasTriggered = false;
        }
    }
    
    System.Collections.IEnumerator TinyBounce()
    {
        isBouncing = true;
        
        // Ήχος πολύ χαμηλά
        if (hitSound != null && audioSource != null)
        {
            audioSource.volume = 0.2f;
            audioSource.PlayOneShot(hitSound);
        }
        
        Vector3 startPos = boat.transform.position;
        Vector3 endPos = new Vector3(
            triggerX + bounceDistance, // Μόλις 0.2 units δεξιά
            startPos.y,
            startPos.z
        );
        
        float elapsed = 0;
        
        while (elapsed < bounceDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / bounceDuration;
            
            // Απλό lerp, όχι fancy curves
            boat.transform.position = Vector3.Lerp(startPos, endPos, t);
            
            yield return null;
        }
        
        yield return new WaitForSeconds(0.1f);
        isBouncing = false;
    }
    
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawLine(
            new Vector3(triggerX, -10, 0),
            new Vector3(triggerX, 10, 0)
        );
    }
}