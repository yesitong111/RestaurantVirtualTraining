using System.IO;
using System.IO.Compression;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

// Rigid assemblies baked from the teaching .blend. No scene scripts or physics are imported.
[ScriptedImporter(1,"pgdemo")]
public sealed class ProcedureImporter : ScriptedImporter
{
    static readonly string[] Curves={
        "localPosition.x","localPosition.y","localPosition.z",
        "localRotation.x","localRotation.y","localRotation.z","localRotation.w",
        "localScale.x","localScale.y","localScale.z"
    };

    public override void OnImportAsset(AssetImportContext ctx)
    {
        using var data=new BinaryReader(new GZipStream(File.OpenRead(ctx.assetPath),CompressionMode.Decompress));
        var root=new GameObject(Path.GetFileNameWithoutExtension(ctx.assetPath));
        ctx.AddObjectToAsset("root",root);
        ctx.SetMainObject(root);
        var clip=new AnimationClip {name=root.name,legacy=true,frameRate=30,wrapMode=WrapMode.ClampForever};
        ctx.AddObjectToAsset("instruction",clip);
        const string path="Assets/Resources/Procedure/Workshop.shader";
        ctx.DependsOnSourceAsset(path);
        var material=new Material(UnityEditor.AssetDatabase.LoadAssetAtPath<Shader>(path));
        ctx.AddObjectToAsset("studio",material);
        Vector3 Vector()=>new(data.ReadSingle(),data.ReadSingle(),data.ReadSingle());
        int count=data.ReadInt32();
        var view=new GameObject("Framing").transform;
        view.SetParent(root.transform,false);
        view.localPosition=Vector(); // target height and vertical span (mm), camera elevation (degrees)
        for(int i=0;i<count;i++){
            string key=data.ReadString();
            var part=new GameObject(key);
            part.transform.SetParent(root.transform,false);
            int n=data.ReadInt32();
            int[] tris=new int[data.ReadInt32()];
            var pos=new Vector3[n];
            var normals=new Vector3[n];
            var colors=new Color32[n];
            for(int k=0;k<n;k++){
                pos[k]=Vector();
                normals[k]=Vector();
                colors[k]=new Color32(data.ReadByte(),data.ReadByte(),data.ReadByte(),data.ReadByte());
            }
            for(int k=0;k<tris.Length;k++) tris[k]=data.ReadInt32();
            var mesh=new Mesh {name=key,indexFormat=n>65535?IndexFormat.UInt32:IndexFormat.UInt16,
                vertices=pos,normals=normals,colors32=colors,triangles=tris};
            ctx.AddObjectToAsset(key,mesh);
            part.AddComponent<MeshFilter>().sharedMesh=mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial=material;
            int samples=data.ReadInt32();
            for(int j=0;j<Curves.Length;j++){
                var keys=new Keyframe[samples];
                for(int f=0;f<samples;f++)
                    keys[f]=new Keyframe(f/30f,data.ReadSingle());
                if(samples>1)for(int f=0;f<samples;f++){
                    if(f>0)keys[f].inTangent=(keys[f].value-keys[f-1].value)*30;
                    if(f+1<samples)keys[f].outTangent=(keys[f+1].value-keys[f].value)*30;
                }
                if(samples>1 && System.Array.TrueForAll(keys,k=>k.value==keys[0].value))
                    keys=new[]{keys[0]};
                clip.SetCurve(key,typeof(Transform),Curves[j],new AnimationCurve(keys));
            }
        }
        clip.EnsureQuaternionContinuity();
        clip.SampleAnimation(root,0);
    }
}
