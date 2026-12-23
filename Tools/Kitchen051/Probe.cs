using UnityEngine;
using System.Linq;
using System.Reflection;
public class Probe {
public static string Run(){
 var hit=typeof(UnityEditor.HandleUtility).GetMethod("IntersectRayMesh",BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public);
 var m=GameObject.Find("Workstation_MainMesh_LOD10_EXPORT").GetComponent<MeshFilter>();string s="";
 foreach(var x in new[]{.518f,.54f,.56f,.58f,.60f,.62f,.64f,.66f,.68f,.70f}){var p=new Vector3(x,1.32f,-5.566f);
 object[] args={new Ray(p,Vector3.down),m.sharedMesh,m.transform.localToWorldMatrix,null};
 if((bool)hit.Invoke(null,args))s+=p+" -> "+((RaycastHit)args[3]).point.y+"\n";
 }return s;
}}
