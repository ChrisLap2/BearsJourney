using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(FishDatabase))]
public class FishDatabaseEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        FishDatabase database = (FishDatabase)target;

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Quick Actions", EditorStyles.boldLabel);

        GUI.backgroundColor = Color.green;
        if (GUILayout.Button("Initialize Zone 1 (All Rarities)", GUILayout.Height(30)))
        {
            database.InitializeZone1WithAllRarities();
            EditorUtility.SetDirty(database);
            AssetDatabase.SaveAssets();
            Debug.Log("✅ Zone 1 Initialized with 14 fish!");
        }

        GUI.backgroundColor = Color.cyan;
        if (GUILayout.Button("Initialize All Zones", GUILayout.Height(30)))
        {
            database.InitializeAllZones();
            EditorUtility.SetDirty(database);
            AssetDatabase.SaveAssets();
            Debug.Log("✅ All Zones Initialized!");
        }

        GUI.backgroundColor = Color.red;
        if (GUILayout.Button("Clear All", GUILayout.Height(25)))
        {
            if (EditorUtility.DisplayDialog("Clear All Fish?",
                "This will remove all fish from all zones!",
                "Clear", "Cancel"))
            {
                database.zone1Fish.Clear();
                database.zone2Fish.Clear();
                database.zone3Fish.Clear();
                database.zone4Fish.Clear();
                database.zone5Fish.Clear();
                database.zone6Fish.Clear();
                EditorUtility.SetDirty(database);
                AssetDatabase.SaveAssets();
                Debug.Log("❌ All zones cleared!");
            }
        }

        GUI.backgroundColor = Color.white;

        EditorGUILayout.Space();
        EditorGUILayout.HelpBox($"Zone 1: {database.zone1Fish.Count} fish\n" +
                                $"Zone 2: {database.zone2Fish.Count} fish\n" +
                                $"Zone 3: {database.zone3Fish.Count} fish\n" +
                                $"Zone 4: {database.zone4Fish.Count} fish\n" +
                                $"Zone 5: {database.zone5Fish.Count} fish\n" +
                                $"Zone 6: {database.zone6Fish.Count} fish",
                                MessageType.Info);
    }
}