using System.Linq;
using UnityEditor;
using UnityEngine;

public static class ChickenBroth_CheckFbxAxis
{
    public static object All()
    {
        string[] paths =
        {
            "Assets/Art/Models/Kitchen/ChickenBrothMachine/ChickenBrothMachine.fbx",
            "Assets/Art/Models/Kitchen/ChickenBrothMachine/AromaticsBasket_Chain_Patched.fbx",
        };
        return paths.Select(p =>
        {
            var imp = AssetImporter.GetAtPath(p) as ModelImporter;
            var meshes = AssetDatabase.LoadAllAssetsAtPath(p).OfType<Mesh>().Select(m => new
            {
                m.name,
                verts = m.vertexCount,
                bounds = new[] { m.bounds.min.x, m.bounds.min.y, m.bounds.min.z, m.bounds.max.x, m.bounds.max.y, m.bounds.max.z },
                size = new[] { m.bounds.size.x, m.bounds.size.y, m.bounds.size.z }
            }).ToArray();
            return new
            {
                path = p,
                globalScale = imp != null ? imp.globalScale : -1f,
                useFileScale = imp != null && imp.useFileScale,
                bakeAxis = imp != null ? imp.bakeAxisConversion.ToString() : null,
                meshes
            };
        }).ToArray();
    }
}
