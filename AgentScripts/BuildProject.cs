using System.Collections.Generic;
using Lumi.Core;
using Lumi.Editor;
using Lumi.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

public static class BuildProject
{
    const string Root = "Assets/_Project";

    public static string All()
    {
        var log = new List<string>();
        log.Add(ProjectSetup.ApplyPlayerSettings());
        log.Add(ProjectSetup.AddGameViewSizes());

        var cfgPath = $"{Root}/Resources/GameConfig.asset";
        if (AssetDatabase.LoadAssetAtPath<GameConfig>(cfgPath) == null)
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<GameConfig>(), cfgPath);
        log.Add(WordPackImporter.ImportAll());

        var psPath = $"{Root}/UI/LumiPanelSettings.asset";
        var ps = AssetDatabase.LoadAssetAtPath<PanelSettings>(psPath);
        if (ps == null) { ps = ScriptableObject.CreateInstance<PanelSettings>(); AssetDatabase.CreateAsset(ps, psPath); }
        ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
        ps.referenceResolution = new Vector2Int(1080, 1920);
        ps.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
        ps.match = 0.5f;
        ps.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>($"{Root}/UI/LumiTheme.tss");
        ps.clearColor = true;
        ps.colorClearValue = new Color32(0x12, 0x18, 0x3A, 0xFF);
        EditorUtility.SetDirty(ps);
        AssetDatabase.SaveAssets();

        MakeScene("Boot", $"{Root}/UI/SplashScreen.uxml", go => go.AddComponent<GameBootstrap>(), ps);
        MakeScene("Main", $"{Root}/UI/HomeScreen.uxml", go => go.AddComponent<HomeScreen>(), ps);
        MakeScene("Game", $"{Root}/UI/GameScreen.uxml", go => go.AddComponent<GameScreen>(), ps);
        MakeScene("StarMap", $"{Root}/UI/StarMapScreen.uxml", go => go.AddComponent<StarMapScreen>(), ps);
        MakeScene("Shop", $"{Root}/UI/ShopScreen.uxml", go => go.AddComponent<ShopScreen>(), ps);
        MakeScene("Trophies", $"{Root}/UI/TrophiesScreen.uxml", go => go.AddComponent<TrophiesScreen>(), ps);
        MakeScene("Credits", $"{Root}/UI/CreditsScreen.uxml", go => go.AddComponent<CreditsScreen>(), ps);
        MakeScene("Settings", $"{Root}/UI/SettingsScreen.uxml", go => go.AddComponent<SettingsScreen>(), ps);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene($"{Root}/Scenes/Boot.unity", true),
            new EditorBuildSettingsScene($"{Root}/Scenes/Main.unity", true),
            new EditorBuildSettingsScene($"{Root}/Scenes/Game.unity", true),
            new EditorBuildSettingsScene($"{Root}/Scenes/Settings.unity", true),
            new EditorBuildSettingsScene($"{Root}/Scenes/StarMap.unity", true),
            new EditorBuildSettingsScene($"{Root}/Scenes/Shop.unity", true),
            new EditorBuildSettingsScene($"{Root}/Scenes/Trophies.unity", true),
            new EditorBuildSettingsScene($"{Root}/Scenes/Credits.unity", true),
        };
        EditorSceneManager.OpenScene($"{Root}/Scenes/Boot.unity");
        log.Add("Scenes Boot/Main/Game/Settings built and added to Build Settings");
        return string.Join("\n", log);
    }

    static void MakeScene(string name, string uxml, System.Action<GameObject> addLogic, PanelSettings ps = null)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cam = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
        cam.tag = "MainCamera";
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color32(0x12, 0x18, 0x3A, 0xFF);
        var go = new GameObject(name == "Boot" ? "Bootstrap" : name + "UI");
        if (uxml != null)
        {
            var doc = go.AddComponent<UIDocument>();
            var so = new SerializedObject(doc);
            so.FindProperty("m_PanelSettings").objectReferenceValue = AssetDatabase.LoadAssetAtPath<PanelSettings>($"{Root}/UI/LumiPanelSettings.asset");
            so.FindProperty("sourceAsset").objectReferenceValue = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(uxml);
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        addLogic(go);
        EditorSceneManager.SaveScene(scene, $"{Root}/Scenes/{name}.unity");
    }
}
