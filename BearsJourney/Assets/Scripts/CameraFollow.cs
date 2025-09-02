using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Follow Settings")]
    public Transform target; // Drag το Boat GameObject εδώ
    public float smoothTime = 0.3f;
    
    [Header("Boundaries")]
    public float leftBoundary = -5f; // Όριο αριστερά (για τη βάση)
    public float boatFixedX = 2f; // Θέση όπου "κολλάει" η βάρκα στην οθόνη
    public float extraRightSpace = 2f; // Επιπλέον χώρος δεξιότερα για ψάρεμα
    
    [Header("Debug Info")]
    public bool showDebug = true;
    
    private Vector3 velocity = Vector3.zero;
    private bool followingBoat = true;

    void LateUpdate()
    {
        if (target == null) return;
        
        Vector3 targetPosition = transform.position;
        
        // Αν η βάρκα είναι κοντά στη βάση, ακολούθα κανονικά με extra space
        if (target.position.x <= boatFixedX)
        {
            followingBoat = true;
            targetPosition.x = target.position.x + extraRightSpace; // Επιπλέον χώρος δεξιότερα
        }
        // Αν η βάρκα πάει δεξιότερα, κίνησε την κάμερα
        else
        {
            followingBoat = false;
            targetPosition.x = target.position.x - boatFixedX + extraRightSpace;
        }
        
        // Μην πας αριστερότερα από το όριο
        targetPosition.x = Mathf.Max(targetPosition.x, leftBoundary);
        targetPosition.y = transform.position.y; // Κράτα το Y ίδιο
        targetPosition.z = -10f; // Camera Z position
        
        transform.position = Vector3.SmoothDamp(transform.position, targetPosition, ref velocity, smoothTime);
    }
    
    void OnGUI()
    {
        if (!showDebug) return;
        
        GUILayout.BeginArea(new Rect(10, 10, 300, 120));
        GUILayout.Label($"Camera Mode: {(followingBoat ? "Following Boat" : "Fixed Camera")}");
        GUILayout.Label($"Camera X: {transform.position.x:F2}");
        GUILayout.Label($"Boat X: {(target ? target.position.x.ToString("F2") : "NULL")}");
        GUILayout.Label($"Extra Right Space: {extraRightSpace}");
        GUILayout.EndArea();
    }
}