using UnityEngine;
using System.Collections.Generic;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    internal static class StudioIngredients
    {
        // Fit each recipe's existing local bounds. Keep the transform, pick target and serving references intact.
        internal static void Install()
        {
            var library = Resources.Load<GameObject>("Studio/Ingredients");
            if (!library) return;
            var meshes = new Dictionary<(string,Mesh),Mesh>();
            foreach (var part in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include))
            {
                if (part.name != "BeefRolls" && part.name != "RoundSlice") continue;
                var source = library.transform.Find(part.name);
                var old = part.sharedMesh;
                if (!source || !old || old.name.StartsWith("Studio_")) continue;
                if (!meshes.TryGetValue((part.name,old),out var mesh))
                {
                    mesh = Object.Instantiate(source.GetComponent<MeshFilter>().sharedMesh);
                    mesh.name = "Studio_"+part.name;
                    var points = mesh.vertices;
                    var normals = mesh.normals;
                    var from = mesh.bounds;
                    var to = old.bounds;
                    var scale = new Vector3(to.size.x/from.size.x,to.size.y/from.size.y,to.size.z/from.size.z);
                    var normalMatrix = Matrix4x4.Scale(scale).inverse.transpose;
                    for (int i=0;i<points.Length;i++)
                    {
                        points[i] = to.center + Vector3.Scale(points[i]-from.center,scale);
                        normals[i] = normalMatrix.MultiplyVector(normals[i]).normalized;
                    }
                    mesh.vertices = points;
                    mesh.normals = normals;
                    mesh.RecalculateBounds();
                    meshes.Add((part.name,old),mesh);
                }
                part.sharedMesh = mesh;
                part.GetComponent<MeshRenderer>().sharedMaterial = source.GetComponent<MeshRenderer>().sharedMaterial;
            }
        }
    }
}