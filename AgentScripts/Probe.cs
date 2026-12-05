using UnityEngine;
using UnityEngine.UIElements;
var doc = Object.FindFirstObjectByType<UIDocument>();
if (doc == null) return "no doc";
var r = doc.rootVisualElement;
var s = new System.Text.StringBuilder();
s.AppendLine($"play={Application.isPlaying} screen={Screen.width}x{Screen.height} ps={doc.panelSettings?.name} vta={doc.visualTreeAsset?.name} children={r.childCount} rootRect={r.worldBound}");
void Walk(VisualElement e, int d){ if(d>4) return; s.AppendLine(new string(' ',d*2)+$"{e.GetType().Name}#{e.name} .{string.Join(".",e.GetClasses())} {e.worldBound} disp={e.resolvedStyle.display} bg={e.resolvedStyle.backgroundColor} txt={(e as TextElement)?.text}"); foreach(var c in e.Children()) Walk(c,d+1);}
Walk(r,0);
return s.ToString();
