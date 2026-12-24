using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using System.Linq;
using RestaurantVirtualTraining.UI.TrainingApp;
var desk = Object.FindAnyObjectByType<TicketDesk>();
var flow = desk.flow;
flow.OnClickBackToMainMenu();
flow.OnClickStartTraining();
flow.OnSelectModule(TrainingModuleId.FullWorkflow);
desk.stock.DebugForceStockReady();
var keyboard = InputSystem.AddDevice<Keyboard>();
try
{
    InputState.Change(keyboard,new KeyboardState(Key.LeftShift));
    GameObject.Find("TouchDisplay").GetComponent<TicketPoint>().Interact();
}
finally { InputSystem.RemoveDevice(keyboard); }
void Tap(string k)=>Object.FindObjectsByType<UnityEngine.UI.Button>().Single(b=>b.name==k).onClick.Invoke();
Tap("Dish 2");
Tap("Pay 2");
Tap("Confirm POS");
var bill=desk.Receipt;
return new {bill.Id,bill.Table,bill.Item.DisplayName,bill.Amount,
    pass=bill.Table==0 && desk.State==TicketDesk.Phase.Printing &&
        bill.Front.Contains("现金") && bill.Kitchen.Contains("打包") && !desk.TakingOrder};
