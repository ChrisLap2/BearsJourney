using UnityEngine;

public class OceanSpriteBackground : MonoBehaviour
{
   [Header("Ocean Animation")]
   public Camera mainCamera;
   public float scrollSpeed = 0.1f;
   public bool animateWaves = true;
   public float waveSpeed = 0.2f;
   
   [Header("Zone Colors")]
   public Color zone1Color = new Color(0.4f, 0.8f, 1f, 1f);
   public Color zone2Color = new Color(0f, 0.8f, 0.8f, 1f);
   public Color zone3Color = new Color(0f, 0.4f, 1f, 1f);
   public Color zone4Color = new Color(0.5f, 0f, 1f, 1f);
   
   [Header("Infinite Scrolling")]
   public float tileWidth = 105f;
   public int tilesCount = 4; // Αύξησε σε 4 για καλύτερη κάλυψη
   
   private SpriteRenderer spriteRenderer;
   private int currentZone = 1;
   private Color targetColor;
   private GameObject[] oceanTiles;

   void Start()
   {
       spriteRenderer = GetComponent<SpriteRenderer>();
       
       if (mainCamera == null)
           mainCamera = Camera.main;
       
       // Υπολόγισε το πραγματικό width από το sprite
       tileWidth = spriteRenderer.bounds.size.x;
       Debug.Log($"Actual tile width: {tileWidth}");
       
       targetColor = zone1Color;
       CreateInfiniteOceanTiles();
   }
   
   void CreateInfiniteOceanTiles()
   {
       oceanTiles = new GameObject[tilesCount];
       
       for (int i = 0; i < tilesCount; i++)
       {
           if (i == 0)
           {
               oceanTiles[i] = gameObject;
           }
           else
           {
               oceanTiles[i] = Instantiate(gameObject, transform.parent);
               oceanTiles[i].name = gameObject.name + "_Tile_" + i;
               
               // Ακριβής τοποθέτηση με μικρό overlap
               Vector3 pos = transform.position;
               pos.x = transform.position.x + (i * tileWidth) - 0.01f;
               oceanTiles[i].transform.position = pos;
               
               // Ίδιο sorting order
               SpriteRenderer cloneRenderer = oceanTiles[i].GetComponent<SpriteRenderer>();
               cloneRenderer.sortingOrder = spriteRenderer.sortingOrder;
               
               // Αφαίρεση του script από clones
               OceanSpriteBackground copyScript = oceanTiles[i].GetComponent<OceanSpriteBackground>();
               if (copyScript != null && copyScript != this)
               {
                   Destroy(copyScript);
               }
           }
       }
   }

   void Update()
   {
       AnimateOcean();
       CheckZoneTransition();
       UpdateOceanColor();
       RepositionTiles();
   }
   
   void AnimateOcean()
   {
       if (mainCamera == null) return;
       
       // Απλό parallax scrolling
       float cameraOffset = mainCamera.transform.position.x * scrollSpeed * 0.01f;
       
       // Wave movement στον Y άξονα
       if (animateWaves)
       {
           float waveY = Mathf.Sin(Time.time * waveSpeed) * 0.05f;
           Vector3 pos = transform.position;
           pos.y = transform.parent ? transform.parent.position.y + waveY : waveY;
           transform.position = pos;
       }
   }
   
   void RepositionTiles()
   {
       if (mainCamera == null) return;
       
       float cameraX = mainCamera.transform.position.x;
       float halfTileWidth = tileWidth * 0.5f;
       
       for (int i = 0; i < oceanTiles.Length; i++)
       {
           if (oceanTiles[i] == null) continue;
           
           Vector3 tilePos = oceanTiles[i].transform.position;
           
           // Αν το tile είναι πολύ ΑΡΙΣΤΕΡΑ από την κάμερα
           if (tilePos.x + halfTileWidth < cameraX - tileWidth)
           {
               // Βρες το πιο δεξιό tile
               float rightmostX = tilePos.x;
               foreach (var tile in oceanTiles)
               {
                   if (tile != null && tile.transform.position.x > rightmostX)
                       rightmostX = tile.transform.position.x;
               }
               
               // Μετακίνησε το δεξιά
               tilePos.x = rightmostX + tileWidth - 0.01f;
               oceanTiles[i].transform.position = tilePos;
           }
           // Αν το tile είναι πολύ ΔΕΞΙΑ από την κάμερα
           else if (tilePos.x - halfTileWidth > cameraX + tileWidth)
           {
               // Βρες το πιο αριστερό tile
               float leftmostX = tilePos.x;
               foreach (var tile in oceanTiles)
               {
                   if (tile != null && tile.transform.position.x < leftmostX)
                       leftmostX = tile.transform.position.x;
               }
               
               // Μετακίνησε το αριστερά
               tilePos.x = leftmostX - tileWidth + 0.01f;
               oceanTiles[i].transform.position = tilePos;
           }
       }
   }
   
   void CheckZoneTransition()
   {
       if (mainCamera == null) return;
       
       int newZone = Mathf.FloorToInt(mainCamera.transform.position.x / 50f) + 1;
       newZone = Mathf.Clamp(newZone, 1, 4);
       
       if (newZone != currentZone)
       {
           currentZone = newZone;
           SetTargetZoneColor(currentZone);
           Debug.Log($"Entered Ocean Zone {currentZone}");
       }
   }
   
   void SetTargetZoneColor(int zone)
   {
       switch (zone)
       {
           case 1: targetColor = zone1Color; break;
           case 2: targetColor = zone2Color; break;
           case 3: targetColor = zone3Color; break;
           case 4: targetColor = zone4Color; break;
           default: targetColor = zone1Color; break;
       }
   }
   
   void UpdateOceanColor()
   {
       if (spriteRenderer == null) return;
       
       Color currentColor = spriteRenderer.color;
       Color newColor = Color.Lerp(currentColor, targetColor, Time.deltaTime * 2f);
       spriteRenderer.color = newColor;
       
       // Ενημέρωση όλων των tiles
       foreach (var tile in oceanTiles)
       {
           if (tile != null && tile != gameObject)
           {
               SpriteRenderer tileRenderer = tile.GetComponent<SpriteRenderer>();
               if (tileRenderer != null)
               {
                   tileRenderer.color = newColor;
               }
           }
       }
   }
   
   public int GetCurrentZone()
   {
       return currentZone;
   }
   
   void OnDestroy()
    {
    // Empty - let Unity handle cleanup automatically
    // Αφήνουμε το Unity να διαχειριστεί τα GameObjects
    }
}