using UnityEngine;
using System.Linq;
Bounds Measure(string name) => GameObject.Find(name).GetComponentsInChildren<Renderer>().Select(r=>r.bounds)
    .Aggregate((a,b)=>{a.Encapsulate(b);return a;});
var top=Measure("Stone worktop");
var glass=Measure("Glazing");
var pos=Measure("Till");
var rack=Measure("Utensil rack");
var printer=Measure("ReceiptPrinter");
var bowls=Measure("Bowl shelf");
var boiler=Measure("NoodleBoiler_Body_EXPORT");
var equipment=new[]{pos,rack,printer,bowls};
var door=Measure("Staff fabric");
var result=new{
    cookerClearance=top.min.x-boiler.max.x,
    hallSideFraction=(top.max.x-glass.center.x)/top.size.x,
    tillClearance=pos.min.x-glass.max.x,
    tillToPrinter=pos.min.x-printer.max.x,
    tillToRack=pos.min.z-rack.max.z,
    innerBowlMargin=bowls.min.x-top.min.x,
    counterOverhang=top.max.x-door.center.x,
    doorWidth=Measure("DoorFrame_R").min.z-Measure("DoorFrame_L").max.z,
    supported=equipment.All(b=>Mathf.Abs(b.min.y-top.max.y)<.001f && b.min.x>top.min.x && b.max.x<top.max.x),
    clear=equipment.All(b=>equipment.Count(o=>o.Intersects(b))==1)
};
System.IO.File.WriteAllText("Temp/BarCheck.txt",result.ToString());
return result;
