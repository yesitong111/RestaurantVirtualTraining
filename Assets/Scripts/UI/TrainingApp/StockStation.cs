using UnityEngine;
using RestaurantVirtualTraining.Training.BrothPreparation;
using RestaurantVirtualTraining.Training.ChickenStock;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    // Local +Z goes toward the splashback. The two lids lift clear of their rims.
    internal sealed class StockStation
    {
        readonly ChickenStockPreparationControllerV2 stock;
        readonly Transform lid, tap, lidHit, ladleHit, root, stream, infusion, rear;
        readonly BrothLadleController spoon;
        readonly Transform chain;
        readonly GameObject sourceHen;
        public readonly Transform Cooked;
        readonly TextMesh display;
        int shownTemperature=-2;
        readonly Vector3 parked, closed, rearClosed;
        public readonly Transform Panel, Valve, Front, Spice, Hook;
        public bool Cleaning, Heating;
        public float RearTravel, MoveSpoon;
        readonly Renderer[] prepTin;
        public Transform Rear => rear;
        public Vector3 Scoop => root.TransformPoint(-.156f,.763f,-.192f);
        public Vector3 Tin => root.TransformPoint(.155f,.743f,-.191f);

        public StockStation(TicketDesk desk, Transform model)
        {
            stock=desk.stock;
            var fx=desk.Wash.Fixtures;
            root=model;
            root.SetPositionAndRotation(new(.50f,.065f,-6.413f),Quaternion.Euler(0,90,0));
            var old=GameObject.Find("ChickenBrothMachine_Root_EXPORT").transform;
            foreach (Transform section in old)
                if(section.name!="AromaticsBasket_Root" && section.name!="InteractionAnchors")
                    foreach(var r in section.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff=true;
            Object.FindAnyObjectByType<StockLidLinkage>().enabled=false;
            foreach(string indicator in new[]{"StockHeatIndicator","StockPowerIndicator"})
                GameObject.Find(indicator).GetComponent<Renderer>().forceRenderingOff=true;
            Panel=root.Find("Front panel");
            Valve=root.Find("Front valve");
            Front=root.Find("Kettle");
            lid=root.Find("Front cover");
            rear=root.Find("Rear cover");
            rearClosed=rear.localPosition;
            closed=lid.localPosition;
            tap=root.Find("Fill tap");
            stream=fx.Part(root,"Filling",new(.185f,.9f,-.146f),new(.009f,.08f,.009f),new(.55f,.85f,.97f),PrimitiveType.Cylinder);
            var info=stock.infuser;
            infusion=info.container;
            infusion.GetComponent<Renderer>().forceRenderingOff=true;
            foreach(var r in info.hinge.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff=true;
            Spice=root.Find("Spice mesh");
            Spice.SetPositionAndRotation(infusion.position,Quaternion.identity);
            Spice.SetParent(infusion,true);
            var cap=root.Find("Mesh cap");
            cap.SetPositionAndRotation(infusion.position+Vector3.up*.068f,Quaternion.identity);
            cap.SetParent(info.hinge,true);
            prepTin=infusion.GetComponentsInChildren<Renderer>(true);
            Hook=WashFixtures.Root(cap,"Chain eye",Vector3.up*.012f);
            chain=root.Find("Pigtail");
            sourceHen=stock.Hen.parent.gameObject;
            Cooked=root.Find("Poached hen");
            Cooked.SetPositionAndRotation(Scoop,root.rotation);
            stock.Hen.localScale*=.52f;
            stock.Hen.localPosition=Vector3.zero;
            stock.FitWell(new Bounds(root.TransformPoint(0,.763f,-.157f),new(.282f,.094f,.568f)),Scoop,Tin);
            lidHit=GameObject.Find("StockLid_InteractionTrigger").transform;
            var lidBox=lidHit.GetComponent<BoxCollider>();
            lidBox.size=new(.6f,.08f,.294f);
            void Hit(string key,Vector3 pos,Vector3 dimensions)
            {
                var c=GameObject.Find(key).GetComponent<BoxCollider>();
                c.transform.position=root.TransformPoint(pos);
                c.center=Vector3.zero;
                c.size=dimensions/c.transform.lossyScale.x;
            }
            Hit("Faucet_InteractionTrigger",new(.298f,.962f,-.05f),new(.16f,.23f,.136f));
            Hit("ControlPanel_InteractionTrigger",new(.161f,.697f,-.346f),new(.086f,.117f,.249f));
            Hit("StockScoop_InteractionTrigger",new(0,.86f,-.192f),new(.21f,.086f,.478f));
            GameObject.Find("LadleScoopPose").transform.position=root.TransformPoint(.014f,.794f,-.19f);
            spoon=Object.FindAnyObjectByType<BrothLadleController>();
            ladleHit=GameObject.Find("Ladle_InteractionTrigger").transform;
            var ladleBox=ladleHit.GetComponent<BoxCollider>();
            ladleBox.center=Vector3.zero;
            ladleBox.size=new(.36f,.117f,.141f);
            var visual=GameObject.Find("LadleVisualRoot").transform;
            foreach(var r in visual.GetComponentsInChildren<Renderer>(true))
                if(r.name!="LadleLiquid")r.forceRenderingOff=true;
            var dipper=root.Find("Dipper");
            var station=GameObject.Find("LadleRestAnchor").transform;
            fx.Part(station,"Stand",new(0,-.047f,0),new(.094f,.024f,.098f),WashFixtures.Steel);
            parked=dipper.position;
            dipper.SetParent(visual,false);
            dipper.localPosition=Vector3.zero;
            dipper.localRotation=root.rotation;
            // Numeric display is recessed into the face, with the rear circuit on standby.
            TextMesh Screen(Transform panel)
            {
                var t=WashFixtures.Root(panel,"Temperature",new(-.029f,0,-.012f));
                var label=t.gameObject.AddComponent<TextMesh>();
                label.anchor=TextAnchor.MiddleCenter;
                label.fontSize=60;
                label.characterSize=.0067f;
                label.color=new Color(1,.15f,.035f);
                label.text="--";
                return label;
            }
            display=Screen(Panel);
            Screen(root.Find("Rear panel"));
        }

        static float Ease(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));

        public void Update()
        {
            float t=Cleaning?0:stock.LidTravel;
            float move=Ease(.35f,.92f,t);
            float lift=Ease(.28f,.47f,t)-Ease(.82f,1,t);
            // Raise the stored front cover before drawing the rear cover out from beneath it.
            float clear=Ease(0,.21f,RearTravel)-Ease(.75f,1,RearTravel);
            float travel=Ease(.21f,.94f,RearTravel);
            lid.localPosition=Vector3.Lerp(new(0,1.009f,.286f),closed,move)+Vector3.up*(lift*.163f+clear*.214f);
            lid.localRotation=Quaternion.Euler(-76*(1-Ease(.48f,.9f,t)),0,0);
            rear.localPosition=rearClosed+new Vector3(0,.153f*travel+.093f*Mathf.Sin(Mathf.PI*travel),
                -.089f*travel-.08f*Mathf.Sin(Mathf.PI*travel));
            rear.localRotation=Quaternion.Euler(-84*travel,0,0);
            lidHit.SetPositionAndRotation(lid.position,lid.rotation);

            tap.localRotation=Quaternion.Euler(0,-48*(Cleaning?MoveSpoon:Ease(0,.32f,t)),0);
            stream.gameObject.SetActive(!Cleaning && stock.IsFaucetOpen);
            float u=Cleaning?MoveSpoon:Ease(0,.33f,t);
            var seat=Vector3.Lerp(parked,new(.39f,.975f,-5.21f),u)+Vector3.up*(.37f*Mathf.Sin(u*Mathf.PI));
            spoon.Park(seat);
            ladleHit.position=seat+new Vector3(-.119f,.026f,.047f);

            bool active=Cleaning?Heating:stock.State>=ChickenStockStateV2.PowerOn;
            int temperature=Mathf.RoundToInt(stock.TargetTemperatureCelsius);
            int reading=active ? (stock.IsCooking && !Cleaning ?
                Mathf.RoundToInt(Mathf.Lerp(22,temperature,stock.CookingProgress)) : temperature) : -1;
            if(shownTemperature!=reading)
            {
                shownTemperature=reading;
                display.text=reading<0?"--":reading.ToString();
            }
            foreach(var r in prepTin)if(r && r.name!="SpiceTin" && r.name!="TinLid")r.forceRenderingOff=Cleaning;
            Cooked.gameObject.SetActive(!Cleaning && stock.State>=ChickenStockStateV2.ChickenLoaded && !sourceHen.activeInHierarchy);
            if(!Cleaning && stock.State>=ChickenStockStateV2.AromaticsPlaced) Link(Hook.position);
            else chain.gameObject.SetActive(false);
        }

        public void Link(Vector3 start)
        {
            chain.gameObject.SetActive(true);
            var delta=root.TransformPoint(.286f,.827f,-.18f)-start;
            chain.SetPositionAndRotation(start,Quaternion.FromToRotation(Vector3.right,delta));
            chain.localScale=new(delta.magnitude/.15f,1,1);
        }
    }
}
