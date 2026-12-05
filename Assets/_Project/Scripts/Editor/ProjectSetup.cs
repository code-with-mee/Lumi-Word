using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Lumi.Editor
{
    /// <summary>Applies Docs/TECH_SPEC.md player settings for Editor-first development (D12).</summary>
    public static class ProjectSetup
    {
        [MenuItem("Lumi/Setup/Apply Player Settings")]
        public static string ApplyPlayerSettings()
        {
            PlayerSettings.companyName = "ftsdm14";
            PlayerSettings.productName = "Lumi Words";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.ftsdm14.lumi");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.ftsdm14.lumi");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.runInBackground = false;
            Physics2D.simulationMode = SimulationMode2D.Script;
            AssetDatabase.SaveAssets();
            return "[Lumi] Player settings applied: ftsdm14 / Lumi Words 0.1.0, com.ftsdm14.lumi, Portrait only.";
        }

        [MenuItem("Lumi/Setup/Add Portrait Game View Sizes")]
        public static string AddGameViewSizes()
        {
            int added = 0;
            foreach (var (w, h, name) in new[] { (1080, 1920, "Lumi 1080x1920 (9:16)"), (1080, 2400, "Lumi 1080x2400 (9:20)"), (720, 1280, "Lumi 720x1280"), (1536, 2048, "Lumi Tablet 1536x2048") })
                if (TryAddGameViewSize(w, h, name)) added++;
            return $"[Lumi] Game view sizes added: {added}";
        }

        static bool TryAddGameViewSize(int w, int h, string text)
        {
            try
            {
                var asm = typeof(UnityEditor.Editor).Assembly;
                var sizesType = asm.GetType("UnityEditor.GameViewSizes");
                var single = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
                var instance = single.GetProperty("instance").GetValue(null);
                var group = sizesType.GetMethod("GetGroup").Invoke(instance, new object[] { (int)GameViewSizeGroupType.Standalone });
                var groupType = group.GetType();
                int total = (int)groupType.GetMethod("GetTotalCount").Invoke(group, null);
                var getSize = groupType.GetMethod("GetGameViewSize");
                for (int i = 0; i < total; i++)
                {
                    var s = getSize.Invoke(group, new object[] { i });
                    if ((string)s.GetType().GetProperty("baseText").GetValue(s) == text) return false;
                }
                var sizeType = asm.GetType("UnityEditor.GameViewSize");
                var sizeKind = asm.GetType("UnityEditor.GameViewSizeType");
                var ctor = sizeType.GetConstructor(new[] { sizeKind, typeof(int), typeof(int), typeof(string) });
                var size = ctor.Invoke(new object[] { Enum.Parse(sizeKind, "FixedResolution"), w, h, text });
                groupType.GetMethod("AddCustomSize").Invoke(group, new[] { size });
                sizesType.GetMethod("SaveToHDD").Invoke(instance, null);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Lumi] Could not add Game view size {text}: {e.Message}");
                return false;
            }
        }
    }
}
