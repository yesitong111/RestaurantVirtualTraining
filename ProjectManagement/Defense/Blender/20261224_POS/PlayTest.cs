using UnityEngine;
using System.Collections;
using System.Linq;
using RestaurantVirtualTraining.UI.TrainingApp;
using RestaurantVirtualTraining.Interaction;
using Phase = RestaurantVirtualTraining.UI.TrainingApp.TicketDesk.Phase;
var desk=Object.FindAnyObjectByType<TicketDesk>();
var app=desk.flow;
var guide=desk.GetComponent<StepGuide>();
bool full=app.CurrentModule==TrainingModuleId.FullWorkflow;
bool qr=desk.counterRate==0;
bool mixed=app.CurrentModule==TrainingModuleId.FrontService;
var path="Temp/POS-"+app.CurrentModule+(qr?"-QR":"")+".txt";
System.IO.File.WriteAllText(path,"");
void Log(string s) => System.IO.File.AppendAllText(path,s+"\n");
void Tap(string k)=>Object.FindObjectsByType<UnityEngine.UI.Button>().Single(b=>b.name==k).onClick.Invoke();
IEnumerator Test()
{
    float start=Time.time;
    Time.timeScale=5;
    int submitted=0, checkedPairs=0, expectedErrors=0;
    bool ok=true;
    void Check(string name,bool valid)
    {
        Log((valid?"OK ":"FAIL ")+name);
        ok &= valid;
    }
    if(full) desk.stock.DebugForceStockReady();
    while(app.IsSessionActive && Time.time-start<380)
    {
        yield return new WaitForSeconds(.23f);
        if (!app.IsSessionActive) break;
        var key=guide.TargetName;
        if (full && qr && desk.State==Phase.Waiting) key="Table code 3";
        if (key==null || (desk.State==Phase.Washing && desk.Wash.Guide.key!=key)) continue;
        var target=key=="Basket01" ? Object.FindAnyObjectByType<RestaurantVirtualTraining.Training.Noodles.NoodleBasketCookingController>().Basket.gameObject : GameObject.Find(key);
        if (!target) continue;
        var action=target.GetComponent<IInteractable>() ?? target.GetComponentInParent<IInteractable>();
        if(action==null || !action.CanInteract()) continue;
        if(key=="FaucetInteractZone" && action.GetInteractionPrompt().Contains("关闭")) continue;
        Log(desk.State+" "+key+" "+desk.Next);
        if (desk.State==Phase.Counter)
        {
            var pos=target.GetComponent<Collider>().bounds.center;
            var eye=new Vector3(2.38f,1.61f,pos.z);
            Check("POS ray",Physics.RaycastAll(eye,pos-eye,2.5f,1<<6,QueryTriggerInteraction.Collide)
                .OrderBy(h=>h.distance).Select(h=>h.collider.GetComponentInParent<IInteractable>()).FirstOrDefault(t=>t!=null&&t.CanInteract())==action);
            int table=desk.Table; var waiting=desk.Shift.Current;
            string order=desk.Summary;
            int item=System.Array.FindIndex(app.AvailableOrders,m=>order.Contains(m.DisplayName));
            action.Interact();
            yield return null;
            Tap("Confirm POS");
            Tap("Cancel POS");
            Check("cancel",desk.AtCounter && desk.Summary==order && !desk.TakingOrder);
            action.Interact();
            Tap("Dish "+item);
            Tap("Pay 0");
            if(!full)
            {
                Tap("Seat "+(table%9+1));
                Tap("Confirm POS");
                expectedErrors++;
                Check("wrong table blocked",desk.AtCounter && desk.Shift.Current.Receipt==null);
                Tap("Seat "+table);
                Tap("Dish "+((item+1)%3));
                Tap("Confirm POS");
                expectedErrors++;
                Check("wrong dish blocked",desk.AtCounter && desk.Shift.Current.Receipt==null);
                Tap("Dish "+item);
            }
            Tap("Seat "+table);
            Tap("Confirm POS");
            submitted++;
            Check("paid "+order,!desk.TakingOrder && !desk.AtCounter && (full ? desk.Receipt : waiting.Receipt)?.Table==table && app.CurrentScreen==TrainingUiScreen.TrainingHud);
            continue;
        }
        if (desk.State==Phase.Ready && key.StartsWith("BowlCopy"))
        {
            var order=desk.Shift.Current;
            var r=order.Receipt;
            Check("pair "+r.Id+" "+r.Item.DisplayName+" "+r.Table,
              r.Table==order.Table && r.Item==order.Item && r.Front.Contains(r.Id) && r.Kitchen.Contains(r.Id) &&
              r.Front.Contains(r.Amount) && r.Kitchen.Contains(r.Item.DisplayName) &&
              order.Front.GetComponentInChildren<TMPro.TMP_Text>().text==r.Front &&
              order.Kitchen.GetComponentInChildren<TMPro.TMP_Text>().text==r.Kitchen &&
              !order.Front.GetComponentInChildren<TMPro.TMP_Text>().isTextTruncated &&
              !order.Kitchen.GetComponentInChildren<TMPro.TMP_Text>().isTextTruncated);
            checkedPairs++;
        }
        action.Interact();
        if(full && qr && desk.State==Phase.Selecting) app.OnSelectOrderIndex(0);
    }
    Time.timeScale=1;
    Log("Result "+app.CurrentScreen+" "+desk.State+" "+app.LastPassed+" "+app.SessionErrorCount+" "+desk.Wash.Report+" "+app.GetProgress01());
    Check("counts",checkedPairs==(mixed?3:1) && desk.Shift.Completed==checkedPairs && submitted==(qr?0:1) &&
        desk.Shift.Orders.Select(o=>o.Id).Distinct().Count()==checkedPairs &&
        desk.Shift.Orders.Count(o=>o.Receipt.Assisted)==submitted);
    Log(ok && app.CurrentScreen==TrainingUiScreen.Result && app.LastPassed && desk.Wash.Progress==1 && desk.State==Phase.Collected &&
        app.SessionErrorCount==expectedErrors?"PASS":"FAIL");
}
desk.StartCoroutine(Test());
