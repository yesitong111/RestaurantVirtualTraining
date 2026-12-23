using UnityEngine;
using System.Linq;
using System.Reflection;
public class Hob {
public static string Run(){
 var hit=typeof(UnityEditor.HandleUtility).GetMethod("IntersectRayMesh",BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public);
 var m=GameObject.Find("Workstation_MainMesh_LOD10_EXPORT").GetComponent<MeshFilter>();string s="";
 foreach(float z in new[]{-4.78f,-4.74f,-4.685f,-4.64f,-4.59f}){var p=new Vector3(.316f,.95f,z);
 object[] args={new Ray(p,Vector3.down),m.sharedMesh,m.transform.localToWorldMatrix,null};
 if((bool)hit.Invoke(null,args))s+=p+" -> "+((RaycastHit)args[3]).point.y+"\n";
 }return s;
}}
