using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Editor menu: Reefkeeper > Add Game To Open Scene.
/// Creates the three SpeciesConfig assets (with the proposal's numbers) in Assets/ReefkeeperConfigs
/// and adds a ReefkeeperBootstrap to the open scene that uses them, so the game can be balanced
/// in the Inspector without touching code. Save the scene afterwards (Ctrl+S).
/// </summary>
public static class ReefkeeperMenu
{
    const string Folder = "Assets/ReefkeeperConfigs";

    [MenuItem("Reefkeeper/Add Game To Open Scene (with balancing assets)")]
    static void AddToScene()
    {
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets", "ReefkeeperConfigs");

        var algae = GetOrCreate(Species.Algae);
        var fish = GetOrCreate(Species.SmallFish);
        var predator = GetOrCreate(Species.Predator);

        var bootstrap = Object.FindFirstObjectByType<ReefkeeperBootstrap>();
        if (bootstrap == null)
        {
            var go = new GameObject("Reefkeeper");
            Undo.RegisterCreatedObjectUndo(go, "Add Reefkeeper");
            bootstrap = go.AddComponent<ReefkeeperBootstrap>();
        }
        bootstrap.algaeConfig = algae;
        bootstrap.smallFishConfig = fish;
        bootstrap.predatorConfig = predator;
        EditorUtility.SetDirty(bootstrap);
        EditorSceneManager.MarkSceneDirty(bootstrap.gameObject.scene);
        Selection.activeObject = bootstrap.gameObject;
        Debug.Log("[Reefkeeper] Added the game to the scene. Edit the assets in " + Folder + " to balance it. Remember to save the scene.");
    }

    [MenuItem("Reefkeeper/Open Balance Log Folder")]
    static void OpenLogFolder()
    {
        EditorUtility.RevealInFinder(Application.persistentDataPath);
    }

    static SpeciesConfig GetOrCreate(Species s)
    {
        string path = $"{Folder}/{s}Config.asset";
        var asset = AssetDatabase.LoadAssetAtPath<SpeciesConfig>(path);
        if (asset != null) return asset;
        asset = SpeciesConfig.CreateDefault(s);
        AssetDatabase.CreateAsset(asset, path);
        AssetDatabase.SaveAssets();
        return asset;
    }
}
