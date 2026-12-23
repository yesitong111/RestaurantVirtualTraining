using UnityEngine;
using UnityEditor;
using System.Linq;
using System.IO;
using RestaurantVirtualTraining.Interaction;
public class Survey {
 public static string Run(){
 var sb=new System.Text.StringBuilder();
 foreach(var m in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include)){
 if(!m||!(m is IInteractable||System.Text.RegularExpressions.Regex.IsMatch(m.GetType().Name,"PreparationController|WaterFill|DicingController|BrothPotVisual|HingePresenter|TearPresenter|StockVisual|ChickenBrothVisual|InteractionController")))continue;
 var col=m.GetComponent<Collider>();
 sb.AppendLine(m.GetType().Name+" "+m.name+" "+m.transform.position+" L"+m.gameObject.layer+" "+m.isActiveAndEnabled+" "+(col?col.bounds.ToString():""));
 var s=new SerializedObject(m).GetIterator();
 while(s.NextVisible(true)){
 if(s.propertyType==SerializedPropertyType.ObjectReference && s.name!="m_Script"){
 var r=s.objectReferenceValue;var t=r is Component c?c.transform:r is GameObject g?g.transform:null;
 sb.AppendLine(" "+s.name+"="+(r?r.name:"-")+(t?" "+t.position+" "+t.gameObject.activeInHierarchy:""));}
 else if(s.propertyType==SerializedPropertyType.Boolean||s.propertyType==SerializedPropertyType.Float||s.propertyType==SerializedPropertyType.Enum)sb.AppendLine(" "+s.name+" "+s.boxedValue);
 }
 }
 File.WriteAllText("Temp/flow051.txt",sb.ToString());return "ok";
 }
}
