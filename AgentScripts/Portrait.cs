using System;
using UnityEditor;
using UnityEngine;
public static class Portrait
{
    public static string Set(string label)
    {
        var asm = typeof(Editor).Assembly;
        var sizesType = asm.GetType("UnityEditor.GameViewSizes");
        var instance = typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null);
        var group = sizesType.GetMethod("GetGroup").Invoke(instance, new object[] { (int)GameViewSizeGroupType.Standalone });
        var gt = group.GetType();
        int total = (int)gt.GetMethod("GetTotalCount").Invoke(group, null);
        int idx = -1;
        for (int i = 0; i < total; i++)
        {
            var s = gt.GetMethod("GetGameViewSize").Invoke(group, new object[] { i });
            if ((string)s.GetType().GetProperty("baseText").GetValue(s) == label) idx = i;
        }
        if (idx < 0) return "size not found";
        var gvType = asm.GetType("UnityEditor.GameView");
        var gv = EditorWindow.GetWindow(gvType, false, null, false);
        gvType.GetMethod("SizeSelectionCallback", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
              .Invoke(gv, new object[] { idx, null });
        return "selected " + label + " idx " + idx;
    }
}
