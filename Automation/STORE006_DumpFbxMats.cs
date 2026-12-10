using UnityEditor;
using UnityEngine;
using System.Text;

var paths = new[]
{
    "Assets/Art/Models/Food/Ingredients/MeatSlice_Beef.fbx",
    "Assets/Art/Models/Food/Ingredients/MeatSlice_Pork.fbx",
    "Assets/Art/Models/Food/Ingredients/MeatSlice_Chicken.fbx",
    "Assets/Art/Models/Food/Ingredients/WoodEar.fbx",
    "Assets/Art/Models/Food/Ingredients/TomatoDiced.fbx",
    "Assets/Art/Models/Food/Ingredients/TomatoWhole.fbx",
    "Assets/Art/Models/Food/Ingredients/Greens.fbx",
};
var sb = new StringBuilder();
foreach (var p in paths)
{
    foreach (var o in AssetDatabase.LoadAllAssetsAtPath(p))
    {
        if (o is Material m)
            sb.AppendLine($"{p}::{m.name} met={m.GetFloat("_Metallic"):F2} sm={m.GetFloat("_Smoothness"):F2} id={m.GetInstanceID()}");
    }
}
return sb.ToString();
