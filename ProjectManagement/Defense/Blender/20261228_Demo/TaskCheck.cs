using UnityEngine;using UnityEngine.UI;using TMPro;using System.Linq;using RestaurantVirtualTraining.UI.TrainingApp;
var login=Object.FindAnyObjectByType<EmployeeLogin>();
var type=login.GetType();
var f=System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var rowType=type.GetNestedType("LearningRow",System.Reflection.BindingFlags.NonPublic);
var row=System.Activator.CreateInstance(rowType);
rowType.GetField("module").SetValue(row,"ChickenStock");
rowType.GetField("state").SetValue(row,"pending");
rowType.GetField("title").SetValue(row,"开店备汤 · 演示入口测试");
rowType.GetField("instructions").SetValue(row,string.Concat(Enumerable.Repeat("检查前槽、盖板和水龙头。",70)));
var field=type.GetField("courses",f);
var previous=field.GetValue(login);
if (previous==null) field.SetValue(login,System.Array.CreateInstance(field.FieldType.GetElementType(),0));
var panel=login.transform.Find("LearningPanel").gameObject;
panel.SetActive(true);
type.GetMethod("ShowRow",f).Invoke(login,new object[]{row});
if(!GameObject.Find("NextDetail"))return "missing pagination";
GameObject.Find("NextDetail").GetComponent<Button>().onClick.Invoke();
GameObject.Find("WatchDemo").GetComponent<Button>().onClick.Invoke();
var demo=GameObject.Find("ProcedurePlayer");
var track=demo.GetComponent<AudioSource>().clip.name;
GameObject.Find("TryDemo").GetComponent<Button>().onClick.Invoke();
var flow=Object.FindAnyObjectByType<TrainingAppFlowController>();
field.SetValue(login,previous);
if(!track.StartsWith("Stock") || demo.activeSelf || !panel.activeSelf || !GameObject.Find("LaunchTask") ||
    type.GetField("activeAttempt",f).GetValue(login)!=null || flow.CurrentScreen.ToString()!="MainMenu")
    return "task handoff failed";
return "PASS simulated task with pagination -> "+track+" -> same task, launch available, no active attempt";
