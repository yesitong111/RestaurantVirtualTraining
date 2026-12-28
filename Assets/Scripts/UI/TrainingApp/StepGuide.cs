using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using RestaurantVirtualTraining.Interaction;
using RestaurantVirtualTraining.Training.BrothPreparation;
using RestaurantVirtualTraining.Training.ChickenStock;
using RestaurantVirtualTraining.Training.Noodles;
using RestaurantVirtualTraining.Training.Noodles.Serving;
using RestaurantVirtualTraining.Environment.Water;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    public sealed class StepGuide : MonoBehaviour
    {
        readonly Dictionary<string,Collider> targets = new Dictionary<string,Collider>();
        readonly Dictionary<IInteractable,Collider> byAction=new();
        TrainingAppFlowController flow;
        ChickenStockPreparationControllerV2 stock;
        BrothPreparationController broth;
        NoodleBasketCookingController noodles;
        NoodleServingController serving;
        WaterFillController water;
        InteractionController aim;
        TicketDesk desk;
        Camera view;
        GuideMarker marker;
        bool hidden;
        public string TargetName { get; private set; }

        public void Bind(TrainingAppFlowController app, ChickenStockPreparationControllerV2 stockController,
            BrothPreparationController prep, NoodleBasketCookingController cooking, NoodleServingController bowl,
            TMPro.TMP_FontAsset font)
        {
            flow=app;
            stock=stockController;
            broth=prep;
            noodles=cooking;
            serving=bowl;
            desk=app.GetComponent<TicketDesk>();
            aim=FindAnyObjectByType<InteractionController>();
            water=FindAnyObjectByType<WaterFillController>();
            view=Camera.main;
            foreach (var col in FindObjectsByType<Collider>(FindObjectsInactive.Include))
            {
                if (col.gameObject.layer!=6 || !col.isTrigger) continue;
                if (col.GetComponentInParent<IInteractable>(true) is not { } action) continue;
                byAction[action]=col;
                if (noodles && noodles.Basket && col.GetComponentInParent<NoodleBasketInteractable>()==noodles.Basket)
                    targets["Basket01"]=col;
                else if (action is not NoodleBasketInteractable)
                    targets[col.name]=col;
            }
            marker=GuideMarker.Create(transform,font);
            models=FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include);
            outline=new GuideOutline();
            hover=new GuideOutline();
        }

        GuideOutline outline,hover;
        Collider hovered;
        Bounds hoverClip;
        MeshRenderer[] models;
        readonly List<MeshRenderer> parts=new();
        string selected;
        TicketDesk.Phase diningPhase;
        Bounds clip;

        void OnDisable()
        {
            outline?.Clear();
            hover?.Clear();
        }

        void OnDestroy()
        {
            outline?.Dispose();
            hover?.Dispose();
        }

        void Highlight(string key, Collider col, bool focused)
        {
            if (key=="ChickenLoad_InteractionTrigger" && stock.TrayClosed) key="Prep hinge";
            if (key=="Tomato_WorkbenchBoard" && broth.TomatoDicing.State==TomatoDicingState.OnWorkbench)
                key="VineTomato";
            if (selected!=key || (desk && desk.InDining && diningPhase!=desk.State))
            {
                selected=key;
                if (desk) diningPhase=desk.State;
                BindModel(outline,key,col,out clip);
            }
            outline.Show(view,focused,clip);
        }

        // Optional interactions (e.g. the other five baskets) never move the step arrow.
        void ShowHover(IInteractable action)
        {
            if (!byAction.TryGetValue(action,out var col) || !col || !action.CanInteract()) return;
            if (hovered!=col)
            {
                hovered=col;
                BindModel(hover,col.name,col,out hoverClip);
            }
            hover.Show(view,false,hoverClip,true);
        }

        void BindModel(GuideOutline effect,string key,Collider col,out Bounds clip)
        {
            parts.Clear();
            clip=new Bounds(Vector3.zero,Vector3.one*10000);
            switch(key)
            {
                case "TouchDisplay": AddGroup(GameObject.Find("Checkout")?.transform); break;
                case "Bin Original": case "Bin Tomato": case "Bin Spicy":
                    AddGroup(col.GetComponent<SachetMotion>()?.packet); break;
                case "InteractionTrigger": case "Basket01":
                    AddGroup(col.GetComponentInParent<NoodleBasketInteractable>()?.transform); break;
                case "Ladle_InteractionTrigger": AddGroup(GameObject.Find("LadleVisualRoot")?.transform); break;
                case "BrothPot_PourTrigger": AddGroup(GameObject.Find("Saucepan")?.transform); break;
                case "ServingInteractZone": AddGroup(GameObject.Find("ServingBowl_Root")?.transform); break;
                case "Tomato_WorkbenchBoard": AddNamed("Cutting board"); break;
                case "Tomato_GarnishContainer": AddNamed("Tray",true); break;
                case "SharedToppings_Trigger":
                    AddNamed("Tray",true);
                    AddNamed("Garnishes",true);
                    AddGroup(GameObject.Find("Two slices")?.transform);
                    break;
                case "Prep hinge": AddGroup(GameObject.Find(key)?.transform); break;
                case "ChickenLoad_InteractionTrigger": AddNamed("Hen"); break;
                case "StockLid_InteractionTrigger": AddGroup(desk.Closing.Model.Find("Front cover")); break;
                case "StockScoop_InteractionTrigger": AddGroup(desk.Closing.Model.Find("Kettle")); break;
                case "Faucet_InteractionTrigger": AddGroup(desk.Closing.Model.Find("Fill tap")); break;
                case "ControlPanel_InteractionTrigger": AddGroup(desk.Closing.Model.Find("Front panel")); break;
                // The tap and left burner are baked into their respective appliance meshes.
                case "FaucetInteractZone":
                    AddNamed("NoodleBoiler_Body_EXPORT");
                    clip=new Bounds(new Vector3(.73f,1.115f,-2.53f),new Vector3(.46f,.33f,.19f));
                    break;
                case "Induction_InteractTrigger":
                    AddNamed("Workstation_MainMesh_LOD10_EXPORT");
                    clip=new Bounds(new Vector3(.316f,.89f,-4.685f),new Vector3(.27f,.042f,.27f));
                    break;
                case "Front ticket": AddGroup(desk.front); break;
                case "Kitchen ticket": AddGroup(desk.kitchen); break;
                case "Ticket rail": AddNamed("Order rail"); AddNamed("Ticket clamp"); break;
                case "VineTomato": AddNamed(key); break;
                default:
                    AddGroup(col.TryGetComponent<CleanTarget>(out var clean) ? clean.Visual :
                        col.TryGetComponent<WashTarget>(out var target) ? target.Visual : col.transform);
                    break;
            }
            effect.Select(parts);
        }

        void AddNamed(string name,bool prepTable=false)
        {
            foreach (var r in models)
                if (r && r.name==name && (!prepTable || r.bounds.center.x<0)) parts.Add(r);
        }

        void AddGroup(Transform root)
        {
            if (!root) return;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                if (!r.forceRenderingOff && r.name!="HighlightOverlay" && r.name!="IconDiamond") parts.Add(r);
        }

        void LateUpdate()
        {
            outline?.Clear();
            hover?.Clear();
            UpdateTarget();
            if (marker && TargetName==null) marker.Hide();
        }

        void UpdateTarget()
        {
            if (!marker) return;
            TargetName=null;

            if (!flow || !flow.IsSessionActive || flow.IsPaused ||
                flow.CurrentMode!=TrainingSessionMode.GuidedTraining ||
                flow.CurrentScreen!=TrainingUiScreen.TrainingHud) return;
            if (Keyboard.current!=null && Keyboard.current.hKey.wasPressedThisFrame) hidden=!hidden;
            if (hidden) return;
            if (!view) view=Camera.main;
            if (!view) return;
            var step=Next();
            if (step.key==null || !targets.TryGetValue(step.key,out Collider col) || !col ||
                !col.enabled || !col.gameObject.activeInHierarchy) return;
            TargetName=step.key;
            var action=col.GetComponentInParent<IInteractable>();
            bool focused=aim && action!=null && aim.CurrentTarget==action && action.CanInteract();
            if (desk && desk.State==TicketDesk.Phase.Match && action is TicketPoint ticket &&
                ticket != desk.Shift.Current.Front) focused=false;
            var eye=view.transform.position;
            // 前厅与厨房由长柜台隔开，引导先从柜台北端绕行。
            if (flow.IsCleaning)
            {
                if (desk.Closing.Route(eye,col.bounds.center,out var point,out var instruction))
                {
                    marker.Show(view,new Bounds(point,Vector3.one*.24f),instruction,false);
                    return;
                }
            }
            else if (desk && (desk.State==TicketDesk.Phase.Washing || desk.State==TicketDesk.Phase.Return))
            {
                if (desk.Wash.Route(eye,col.bounds.center,out var via,out var direction))
                {
                    marker.Show(view,new Bounds(via,Vector3.one*.24f),direction,false);
                    return;
                }
            }
            else if (desk && (desk.State==TicketDesk.Phase.Wipe || (!desk.InDining && col.bounds.center.x<1)) &&
                StaffCurtain.Waypoint(eye,desk.State==TicketDesk.Phase.Wipe,col.bounds.center.z < -2f,
                    out var waypoint,out var label))
            {
                marker.Show(view,new Bounds(waypoint,Vector3.one*.24f),label,false);
                return;
            }
            if (aim && aim.CurrentTarget is { } other && other!=action) ShowHover(other);
            Highlight(step.key,col,focused && !step.wait);
            marker.Show(view,col.bounds,step.label,focused && !step.wait);
        }

        (string key,string label,bool wait) Next()
        {
            var module=flow.CurrentModule;
            if(flow.IsCleaning)return desk.Closing.Guide;
            bool full=module is TrainingModuleId.FullWorkflow or TrainingModuleId.StationAssessment;
            if (desk && desk.State==TicketDesk.Phase.Washing) return desk.Wash.Guide;
            if (serving && serving.IsServing) return default;
            if (serving && serving.CanPourSoup) return ("ServingInteractZone","浇汤和配菜",false);
            if (module==TrainingModuleId.ChickenStock || (full && stock && !stock.IsStockReady))
                return StockStep();
            if ((full || flow.FrontOnly) && desk)
            {
                if (desk.InDining) return desk.Dining.Guide;
                switch (desk.State)
                {
                    case TicketDesk.Phase.Counter: return ("TouchDisplay","为顾客代点",false);
                    case TicketDesk.Phase.Arriving when desk.Table == 0 || desk.Dining.Guest.HeadingToCounter: return ("TouchDisplay",desk.Next,true);
                    case TicketDesk.Phase.Arriving: return ($"Table code {desk.Table}",desk.Next,true);
                    case TicketDesk.Phase.Preparing: return (desk.Shift.Current.Front.name,desk.Next,true);
                    case TicketDesk.Phase.Waiting:
                        if (aim && aim.CurrentTarget is TicketPoint point && point.kind==TicketPoint.Kind.Customer)
                            return (point.name,point.table==0?"收银屏点单":"扫码点单",false);
                        return ("TouchDisplay","收银屏或桌码点单",false);
                    case TicketDesk.Phase.Printing: return ("Kitchen ticket","正在出票",true);

                    case TicketDesk.Phase.Printed: return ("Kitchen ticket","取后厨小票",false);
                    case TicketDesk.Phase.InHand: return ("Ticket rail","挂上小票",false);
                    case TicketDesk.Phase.Ready:
                        return desk.Table==0 ? ("Front ticket","前台核单",false) :
                            (desk.Shift.Current.Kitchen.name,"查看碗下后厨联",false);
                    case TicketDesk.Phase.Match:
                        if (aim && aim.CurrentTarget is TicketPoint copy && copy.kind==TicketPoint.Kind.CounterCopy)
                            return (copy.name,"核对 "+desk.Shift.Read(copy.table),false);
                        return (desk.Shift.Current.Front.name,"查看吧台上的前台联",true);
                }
            }
            if ((full || module==TrainingModuleId.BrothPrep) && broth && broth.State!=BrothPreparationState.BrothReady)
                return BrothStep();
            if ((full || module==TrainingModuleId.NoodleServing) && noodles && noodles.Basket)
            {
                if (serving && serving.HasServedInBowl) return default;
                if (noodles.IsNoodleReady) return ("ServingInteractZone","熟米线装碗",false);
                if (!noodles.IsWaterReady())
                {
                    bool filling=water && water.CurrentState==WaterFillController.WaterState.Filling;
                    return ("FaucetInteractZone",filling?"煮面机注水中":"煮面机加水",filling);
                }
                if (!noodles.Basket.IsStationary()) return default;
                if (noodles.CookState==NoodleBasketCookingController.NoodleCookState.Cooking)
                    return ("Basket01","正在煮米线",true);
                if (noodles.Basket.CurrentState==NoodleBasketInteractable.BasketState.Lowered)
                    return ("Basket01","提起一号网篮",false);
                return ("Basket01",noodles.CookState==NoodleBasketCookingController.NoodleCookState.Empty?
                    "装入米线":"降篮煮制",false);
            }
            return default;
        }

        (string key,string label,bool wait) StockStep()
        {
            if (!stock) return default;
            if (stock.IsFaucetOpen) return ("Faucet_InteractionTrigger","鸡汤机注水中",true);
            if (stock.IsCooking) return ("ControlPanel_InteractionTrigger","鸡汤熬制中",true);
            if (stock.IsBusy) return default;
            switch(stock.State)
            {
                case ChickenStockStateV2.Empty: return ("Faucet_InteractionTrigger","鸡汤机加水",false);
                case ChickenStockStateV2.WaterFilled:
                    return ("ChickenLoad_InteractionTrigger",stock.TrayClosed?"打开整鸡备料盒":"放入整鸡",false);
                case ChickenStockStateV2.ChickenLoaded:
                    var box=stock.infuser;
                    if (!box) return default;
                    if (box.NextPart==Infuser.Part.Ginger) return ("Ginger","放入生姜",false);
                    if (box.NextPart==Infuser.Part.Garlic) return ("Garlic","放入大蒜",false);
                    if (box.NextPart==Infuser.Part.Scallion) return ("Scallions","放入大葱",false);
                    return box.CanInteract()?("SpiceTin",box.Hint,false):default;
                case ChickenStockStateV2.AromaticsPrepared: return ("SpiceTin","浸入香料盒",false);
                case ChickenStockStateV2.AromaticsPlaced: return ("ControlPanel_InteractionTrigger","开机",false);
                case ChickenStockStateV2.PowerOn: return ("ControlPanel_InteractionTrigger","选择小火",false);
                case ChickenStockStateV2.SimmerModeSelected: return ("ControlPanel_InteractionTrigger","开始熬汤",false);
                default: return default;
            }
        }

        (string key,string label,bool wait) BrothStep()
        {
            var order=broth.ActiveOrder;
            if (!order) return default;
            if (!broth.IsStockReady) return StockStep();
            if (broth.State==BrothPreparationState.Heating) return ("BrothPot_PourTrigger","汤底加热中",true);
            if (broth.IsBusy) return default;
            switch (broth.State)
            {
                case BrothPreparationState.OrderShown:
                case BrothPreparationState.AwaitLadlePickup: return ("Ladle_InteractionTrigger","拿起汤勺",false);
                case BrothPreparationState.AwaitStockScoop:
                    if (stock && stock.IsLidClosed && !broth.DebugStartWithStockReady)
                        return ("StockLid_InteractionTrigger","打开锅盖",false);
                    return ("StockScoop_InteractionTrigger","舀一勺鸡汤",false);
                case BrothPreparationState.AwaitStockPour: return ("BrothPot_PourTrigger","倒入左炉汤锅",false);
                case BrothPreparationState.AwaitSeasoning:
                    return order.RequiredFlavor switch
                    {
                        BrothFlavorType.Tomato=>("Bin Tomato","番茄料包",false),
                        BrothFlavorType.Spicy=>("Bin Spicy","麻辣火锅料包",false),
                        _=>("Bin Original","土鸡汤料包",false)
                    };
                case BrothPreparationState.AwaitSharedToppings:
                    if (broth.TomatoDicing && broth.RequireTomatoDicedForToppings)
                    {
                        var tomato=broth.TomatoDicing;
                        if (tomato.IsBusy) return default;
                        switch(tomato.State)
                        {
                            case TomatoDicingState.WholeAvailable: return ("VineTomato","拿起番茄",false);
                            case TomatoDicingState.Held: return ("Tomato_WorkbenchBoard","放到砧板",false);
                            case TomatoDicingState.OnWorkbench: return ("Tomato_WorkbenchBoard","切番茄",false);
                            case TomatoDicingState.DicedReady: return ("Tomato_GarnishContainer","放入配菜盘",false);
                        }
                    }
                    return ("SharedToppings_Trigger","加入公共配菜",false);
                case BrothPreparationState.AwaitMeat:
                    return order.RequiredMeat switch
                    {
                        BrothMeatType.Beef=>("BeefRolls","加入肥牛卷",false),
                        BrothMeatType.Pork=>("Luncheon","加入午餐肉",false),
                        _=>("ChickenPieces","加入土鸡块",false)
                    };
                case BrothPreparationState.AwaitHeatStart: return ("Induction_InteractTrigger","启动左炉",false);
                default: return default;
            }
        }
    }
}
