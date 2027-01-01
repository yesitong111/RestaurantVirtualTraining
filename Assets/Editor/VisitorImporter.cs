using System.IO;
using System.IO.Compression;
using UnityEditor.AssetImporters;
using UnityEngine;

// Rest positions and two-bone skin weights exported by the Blender guest.py script.
[ScriptedImporter(2,"pgactor")]
public sealed class VisitorImporter : ScriptedImporter
{
    public override void OnImportAsset(AssetImportContext ctx)
    {
        using var reader=new BinaryReader(new GZipStream(File.OpenRead(ctx.assetPath),CompressionMode.Decompress));
        Vector3 ReadVector()=>new(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
        var root=new GameObject("Visitor");
        ctx.AddObjectToAsset("root",root);
        ctx.SetMainObject(root);
        var bones=new Transform[reader.ReadInt32()];
        int count=reader.ReadInt32();
        var triangles=new int[reader.ReadInt32()*3];
        var bind=new Matrix4x4[bones.Length];
        for(int i=0;i<bones.Length;i++)
        {
            bones[i]=new GameObject(reader.ReadString()).transform;
            int parent=reader.ReadInt32();
            bones[i].SetParent(parent<0?root.transform:bones[parent],false);
            bones[i].position=ReadVector();
            bind[i]=bones[i].worldToLocalMatrix;
        }
        var pos=new Vector3[count];
        var norm=new Vector3[count];
        var colors=new Color32[count];
        var weights=new BoneWeight[count];
        for(int i=0;i<count;i++)
        {
            pos[i]=ReadVector();
            norm[i]=ReadVector();
            Color32 c=new Color32(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),255);
            var linear=((Color)c).linear;
            // Alpha also identifies the teal overshirt from guest.py for per-diner tinting.
            linear.a=c.r==0x38 && c.g==0x62 && c.b==0x67 ? .14f : .12f;
            colors[i]=linear;
            int a=reader.ReadByte(),b=reader.ReadByte();
            float t=reader.ReadSingle();
            weights[i]=new BoneWeight{boneIndex0=t>.5f?b:a,boneIndex1=t>.5f?a:b,
                weight0=Mathf.Max(t,1-t),weight1=Mathf.Min(t,1-t)};
        }
        for(int i=0;i<triangles.Length;i++) triangles[i]=reader.ReadInt32();
        var mesh=new Mesh{name="Visitor",vertices=pos,normals=norm,colors32=colors,triangles=triangles,
            bindposes=bind,boneWeights=weights};
        ctx.AddObjectToAsset("body",mesh);
        const string path="Assets/Resources/Procedure/Workshop.shader";
        ctx.DependsOnSourceAsset(path);
        var fabric=new Material(UnityEditor.AssetDatabase.LoadAssetAtPath<Shader>(path));
        ctx.AddObjectToAsset("fabric",fabric);
        var sk=root.AddComponent<SkinnedMeshRenderer>();
        sk.sharedMesh=mesh;
        sk.sharedMaterial=fabric;
        sk.bones=bones;
        sk.rootBone=bones[0];
        sk.localBounds=new Bounds(Vector3.zero,new Vector3(1.6f,2,2));
    }
}
