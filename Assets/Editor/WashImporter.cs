using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

// Offline Blender export.py writes metre-scale, Y-up geometry grouped by moving part.
// Import as ordinary Unity meshes and materials. The player needs no file parser.
[ScriptedImporter(1, "wash")]
public class WashImporter : ScriptedImporter
{
    public override void OnImportAsset(AssetImportContext ctx)
    {
        using var input = new BinaryReader(new GZipStream(File.OpenRead(ctx.assetPath), CompressionMode.Decompress));
        var root = new GameObject(Path.GetFileNameWithoutExtension(ctx.assetPath));
        ctx.AddObjectToAsset("root", root);
        ctx.SetMainObject(root);
        var materials = new Dictionary<string, Material>();
        Vector3 ReadVector() => new(input.ReadSingle(), input.ReadSingle(), input.ReadSingle());
        int count = input.ReadInt32();
        for (int i = 0; i < count; i++)
        {
            var part = new GameObject(input.ReadString());
            part.transform.SetParent(root.transform, false);
            part.transform.localPosition = ReadVector();
            int subCount = input.ReadInt32();
            for (int j = 0; j < subCount; j++)
            {
                string key = input.ReadString();
                var rgb = ReadVector();
                float metal = input.ReadSingle(), shine = input.ReadSingle();
                if (!materials.TryGetValue(key, out var material))
                {
                    material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = key };
                    material.color = new Color(rgb.x, rgb.y, rgb.z).gamma;
                    material.SetFloat("_Metallic", metal);
                    material.SetFloat("_Smoothness", shine);
                    material.SetFloat("_Cull", 0);
                    if (key == "Smoked window")
                    {
                        material.color = new Color(.095f,.16f,.2f,.44f);
                        material.SetFloat("_Surface", 1);
                        material.SetFloat("_SrcBlend", (int)BlendMode.SrcAlpha);
                        material.SetFloat("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                        material.SetFloat("_ZWrite", 0);
                        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                        material.renderQueue = 3000;
                    }
                    materials.Add(key,material);
                    ctx.AddObjectToAsset("Material/" + key, material);
                }
                int n = input.ReadInt32(), indices = input.ReadInt32();
                var vertices = new Vector3[n];
                var normals = new Vector3[n];
                var tris = new int[indices];
                for (int v = 0; v < n; v++)
                {
                    vertices[v] = ReadVector();
                    normals[v] = ReadVector();
                }
                for (int t = 0; t < indices; t++) tris[t] = input.ReadInt32();
                var mesh = new Mesh { name = part.name + "_" + key,
                    indexFormat = n > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16,
                    vertices = vertices, normals = normals, triangles = tris };
                var obj = new GameObject(key);
                obj.transform.SetParent(part.transform, false);
                obj.AddComponent<MeshFilter>().sharedMesh = mesh;
                obj.AddComponent<MeshRenderer>().sharedMaterial = material;
                ctx.AddObjectToAsset("Mesh/" + mesh.name, mesh);
            }
        }
    }
}
