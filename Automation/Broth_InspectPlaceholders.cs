using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

var scenePath = "Assets/Scenes/Prototype/BrothPreparation_TrainingPrototype.unity";
EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

string Dump(Transform t, int depth, int maxDepth)
{
    if (depth > maxDepth) return "";
    var indent = new string(' ', depth * 2);
    var comps = string.Join(",", t.GetComponents<Component>().Where(c => c != null).Select(c => c.GetType().Name));
    var mesh = t.GetComponent<MeshFilter>();
    var meshInfo = mesh != null && mesh.sharedMesh != null ? $" mesh={mesh.sharedMesh.name}" : "";
    var sb = new StringBuilder();
    sb.AppendLine($"{indent}{t.name} [{comps}]{meshInfo} lp={t.localPosition} ls={t.localScale}");
    foreach (Transform c in t) sb.Append(Dump(c, depth + 1, maxDepth));
    return sb.ToString();
}

Transform FindNamed(string name)
{
    return Resources.FindObjectsOfTypeAll<Transform>()
        .FirstOrDefault(t => t != null && t.gameObject.scene.IsValid() && t.name == name);
}

var names = new[] { "BrothLadle_Station", "MeatChoices", "SeasoningPacks", "SharedToppingsStation", "BrothPot_Station" };
var sbOut = new StringBuilder();
foreach (var n in names)
{
    var t = FindNamed(n);
    sbOut.AppendLine($"==== {n} ====");
    sbOut.AppendLine(t == null ? "MISSING" : Dump(t, 0, 5));
}

// BrothPotVisualController refs
var potVisual = Object.FindAnyObjectByType<RestaurantVirtualTraining.Training.BrothPreparation.BrothPotVisualController>();
var ladle = Object.FindAnyObjectByType<RestaurantVirtualTraining.Training.BrothPreparation.BrothLadleController>();
sbOut.AppendLine($"potVisual={(potVisual != null)} ladle={(ladle != null)}");

var so = new SerializedObject(ladle);
sbOut.AppendLine("Ladle fields:");
var prop = so.GetIterator();
var enter = true;
while (prop.NextVisible(enter))
{
    enter = false;
    if (prop.propertyType == SerializedPropertyType.ObjectReference)
        sbOut.AppendLine($"  {prop.name} => {(prop.objectReferenceValue != null ? prop.objectReferenceValue.name : "null")}");
}

if (potVisual != null)
{
    var so2 = new SerializedObject(potVisual);
    sbOut.AppendLine("PotVisual ingredient fields:");
    foreach (var f in new[] { "greensVisual", "tomatoVisual", "quailEggVisual", "woodEarVisual", "beefVisual", "porkVisual", "chickenVisual" })
    {
        var p = so2.FindProperty(f);
        sbOut.AppendLine($"  {f} => {(p?.objectReferenceValue != null ? p.objectReferenceValue.name : "null")}");
    }
}

System.IO.File.WriteAllText(@"G:\RestaurantVirtualTraining_Art\Analysis\BrothIngredients_v01\placeholder_inspect_brothprep.txt", sbOut.ToString());
return sbOut.ToString();
