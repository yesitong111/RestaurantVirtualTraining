using UnityEngine;
using UnityEngine.UI;
using System.Linq;
using RestaurantVirtualTraining.UI.TrainingApp;
using Kind=RestaurantVirtualTraining.UI.TrainingApp.TicketPoint.Kind;
var desk=Object.FindAnyObjectByType<TicketDesk>();
foreach(var kind in new[]{Kind.BowlCopy,Kind.CounterCopy,Kind.Rack,Kind.Meal,Kind.Meal,Kind.Customer}){
    var point=Object.FindObjectsByType<TicketPoint>().FirstOrDefault(t=>t.kind==kind&&desk.CanUse(kind,t.table)&&(kind!=Kind.Customer||t.table==desk.Table));
    if(!point)return desk.flow.CurrentScreen+" "+desk.State+" "+desk.Next;
    desk.Use(kind,point.table);
    if(GameObject.Find("CheckNone")) GameObject.Find("CheckNone").GetComponent<Button>().onClick.Invoke();
}
return desk.flow.CurrentScreen+" "+desk.flow.LastPassed;