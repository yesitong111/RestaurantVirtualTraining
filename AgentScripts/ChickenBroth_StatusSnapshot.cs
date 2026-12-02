using System.Linq;
using UnityEngine;
using UnityEditor;

public static class ChickenBroth_StatusSnapshot
{
    public static object All()
    {
        var machine = GameObject.Find("ChickenBrothMachine");
        var vol = GameObject.Find("ChickenBrothVolume_Blockout");
        var basket = machine.GetComponentsInChildren<Transform>(true).First(t => t.name == "AromaticsBasket_Mesh");
        var chain = machine.GetComponentsInChildren<Transform>(true).First(t => t.name == "ChainAssembly");
        var mat = basket.GetComponent<Renderer>().sharedMaterials[1];
        var vb = vol.GetComponent<Renderer>().bounds;
        var part10 = machine.GetComponentsInChildren<Transform>(true).First(t => t.name == "part_10");
        var verts = part10.GetComponent<MeshFilter>().sharedMesh.vertices.Select(v => part10.TransformPoint(v)).ToList();
        float yMin = verts.Min(v => v.y), yMax = verts.Max(v => v.y), ySpan = yMax - yMin;
        var rim = verts.Where(v => v.y >= yMin + ySpan * 0.88f).ToList();

        return new
        {
            broth = new
            {
                center = new[] { vb.center.x, vb.center.y, vb.center.z },
                size = new[] { vb.size.x, vb.size.y, vb.size.z },
                min = new[] { vb.min.x, vb.min.y, vb.min.z },
                max = new[] { vb.max.x, vb.max.y, vb.max.z },
                mouthMin = new[] { rim.Min(v => v.x), rim.Min(v => v.y), rim.Min(v => v.z) },
                mouthMax = new[] { rim.Max(v => v.x), rim.Max(v => v.y), rim.Max(v => v.z) },
                insetL = vb.min.x - rim.Min(v => v.x),
                insetR = rim.Max(v => v.x) - vb.max.x,
                insetFront = vb.min.z - rim.Min(v => v.z),
                insetBack = rim.Max(v => v.z) - vb.max.z,
            },
            basketMat = mat != null ? mat.shader.name : null,
            holeScale = mat != null && mat.HasProperty("_HoleScale") ? mat.GetFloat("_HoleScale") : -1f,
            chainVerts = chain.GetComponent<MeshFilter>().sharedMesh.vertexCount,
        };
    }
}
