using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using RestaurantVirtualTraining.Interaction;
using RestaurantVirtualTraining.Environment.Water;
using static RestaurantVirtualTraining.UI.TrainingApp.WashFixtures;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    public sealed partial class ClosingShift : MonoBehaviour
    {
        TicketDesk desk;
        TrainingAppFlowController App=>desk.flow;
        WashFixtures fx;
        StockStation machine;
        WaterFillController boiler;
        InteractionController focus;
        Transform eye, hallRag, sinkRag, broom, pan, blue, red, bucket, roller, nozzle, coil, spider,
            hen, tin, scraps, tap, soup, riceValve, liquid, cart, waste, dump, backHook, supply;
        LineRenderer hose, jet, runoff;
        readonly List<(CleanTarget target,string hint,Func<IEnumerator> action)> steps=new();
        readonly Dictionary<Transform,CleanTarget> targets=new();
        readonly Dictionary<Transform,(Vector3 p,Quaternion r)> home=new();
        readonly List<Transform> stains=new();
        readonly List<Transform> debris=new();
        Transform sweepings;
        readonly List<Transform> hall=new(), kitchen=new(), tables=new(), surfaces=new();

        readonly Dictionary<Transform,Transform> returns=new();
        readonly List<Transform> checkpoints=new();
        int index, kitchenStart, disposalStart;
        bool tethered;
        bool busy, spraying;
        string correction;
        Transform carried;
        public Transform Model { get; private set; }
        public bool Running { get; private set; }
        public bool MovingBin=>Running && disposalStart>kitchenStart && App.CurrentModule==TrainingModuleId.CloseStore && index>=disposalStart;
        public float Progress=>steps.Count==0?0:(float)index/steps.Count;
        public string Count=>$"已完成 {index} / {steps.Count}    操作失误 {App.SessionErrorCount}";
        public string Title=>index==steps.Count ? App.GetModuleDisplayName(App.CurrentModule) :
            MovingBin ? "打烊 · 厨余清运" : index<kitchenStart ? "前厅 · 餐区与吧台" : "后厨 · 设备与地面";
        public string Detail=>MovingBin?"经门帘和正门到店外清运点":index<kitchenStart?"蓝色工具 · 先清扫，再挤水湿拖":"红色工具 · 清渣、排水、冲洗、拖干";
        public CleanTarget Next=>Running && index<steps.Count?steps[index].target:null;
        public string Hint=>machine.RearTravel==1?"放回后槽盖板":Next ? steps[index].hint:"工具已归位";
        public (string key,string label,bool wait) Guide=>machine.RearTravel==1?(targets[machine.Rear].name,Hint,busy):Next ? (Next.name,Hint,busy):default;
        float Delta=>App.IsPaused?0:Time.deltaTime;
        const float Tile=.066f, Lobby=.052f;
        static readonly Quaternion Face=Quaternion.Euler(0,90,0);
        static readonly Color Damp=new(.205f,.356f,.4f);

        public bool Route(Vector3 from,Vector3 to,out Vector3 via,out string label)
        {
            if(MovingBin || (to.x<1.5f && from.x<1.04f) || (to.x>=1.5f && from.x>1.64f)){
                via=default;label=null;return false;
            }
            return StaffCurtain.Waypoint(from,to.x>=1.5f,to.z< -2,out via,out label);
        }

        void Mark(Transform visual,string label,Vector3 pos,Vector3 size)
        {
            var t=Root(null,"Close "+targets.Count+" "+label,pos);
            t.gameObject.layer=6;
            var box=t.gameObject.AddComponent<BoxCollider>();
            box.size=size;
            box.isTrigger=true;
            var hit=t.gameObject.AddComponent<CleanTarget>();
            hit.Label=label;
            hit.Shift=this;
            hit.Visual=visual;
            targets.Add(visual,hit);
            home.Add(visual,(visual.position,visual.rotation));
        }

        Transform Put(string key,Vector3 pos,Quaternion? rot=null)
        {
            var t=Model.Find(key);
            t.SetPositionAndRotation(pos,rot??Quaternion.identity);
            return t;
        }

        Transform Pole(string key,string label,float z)
        {
            var pos=new Vector3(-2.236f,Tile,z);
            var tool=Put(key,pos,Quaternion.Euler(0,-90,0));
            returns[tool]=fx.Part(Model,"Clip",Model.InverseTransformPoint(pos+new Vector3(-.086f,1,0)),new(.077f,.044f,.17f),Steel);
            Mark(tool,label,pos+Vector3.up*.61f,new(.162f,1.24f,.226f));
            return tool;
        }

        LineRenderer Line(string key,Color tint,float width,int count)
        {
            var line=Root(Model,key,Vector3.zero).gameObject.AddComponent<LineRenderer>();
            line.sharedMaterial=fx.Finish(tint);
            line.startWidth=line.endWidth=width;
            line.positionCount=count;
            line.numCornerVertices=4;
            line.enabled=false;
            return line;
        }

        internal void Install(TicketDesk owner)
        {
            desk=owner;
            fx=desk.Wash.Fixtures;
            eye=GameObject.FindWithTag("MainCamera").transform;
            focus=FindAnyObjectByType<InteractionController>();
            boiler=FindAnyObjectByType<WaterFillController>();
            Model=Instantiate(Resources.Load<GameObject>("Closing")).transform;
            machine=new StockStation(desk,Model);
            blue=Pole("Hall mop","前厅蓝拖把",.91f);
            red=Pole("Galley mop","后厨红拖把",1.214f);
            broom=Pole("Broom","扫帚",1.52f);
            pan=Pole("Pan","簸箕",1.83f);
            sweepings=Root(pan,"Collected litter",new(0,.015f,-.033f));
            for(int i=0;i<15;i++)
                fx.Part(sweepings,"Crumb",new(.09f*Mathf.Sin(4*i),0,.043f*Mathf.Cos(i)),new(.032f,.017f,.019f),
                    i%2==0?new(.44f,.54f,.12f):new(.92f,.66f,.34f),PrimitiveType.Sphere);
            bucket=Put("Wringer",new(-1.42f,Tile,1.82f));
            var bucketBody=bucket.gameObject.AddComponent<BoxCollider>();
            bucketBody.center=Vector3.up*.158f;
            bucketBody.size=new(.331f,.31f,.38f);
            roller=Put("Press",bucket.position);
            roller.SetParent(bucket,true);
            Mark(bucket,"挤水桶",bucket.position+new Vector3(0,.287f,.054f),new(.35f,.4f,.403f));
            hallRag=Put("Dining rag",new(1.69f,.967f,-2.999f),Face);
            Mark(hallRag,"前厅抹布",hallRag.position+Vector3.up*.035f,new(.153f,.094f,.189f));
            backHook=Root(null,"Rag hook",new(1.361f,1.263f,.931f));
            fx.Part(backHook,"Hook",new(.025f,0,0),new(.071f,.018f,.02f),Steel);
            sinkRag=Put("Sink rag",backHook.position+Vector3.down*.043f,Quaternion.Euler(0,0,90));
            returns[sinkRag]=backHook;
            returns[hallRag]=fx.Part(Model,"Cloth rest",Model.InverseTransformPoint(hallRag.position),new(.17f,.003f,.113f),Steel);
            Mark(sinkRag,"水槽墙挂抹布",sinkRag.position,new(.088f,.19f,.14f));
            supply=Put("Reel",new(-1.48f,1.185f,3.143f));
            coil=Put("Coil",supply.position);
            nozzle=Put("Jet",supply.position+new Vector3(.214f,-.113f,-.192f));
            coil.SetParent(supply,true);
            nozzle.SetParent(supply,true);
            supply.localScale=Vector3.one*.806f;
            nozzle.SetParent(Model,true);
            tap=Root(supply,"Hose tap",new(-.25f,-.08f,-.08f));
            returns[nozzle]=supply;
            Mark(nozzle,"冲洗水管",supply.position+Vector3.back*.108f,new(.424f,.4f,.212f));
            hose=Line("Feed",new(.025f,.24f,.51f),.022f,20);
            jet=Line("Spray",new(.55f,.85f,.96f),.013f,19);
            runoff=Line("Runoff",Damp,.04f,11);
            var grate=Put("Grate",new(-.692f,Tile,-6.53f));
            for(int i=1;i<18;i++)Instantiate(grate,grate.position+Vector3.forward*(.5f*i),Quaternion.identity,Model);
            InstallKitchen();
            InstallSoil();
            InstallCart();
            var curtain=FindAnyObjectByType<StaffCurtain>();
            if(curtain)curtain.Cart=cart;
        }

        void InstallKitchen()
        {
            spider=Put("Spider",new(-.011f,1.363f,-6.939f),Quaternion.Euler(90,0,0));
            Mark(spider,"大漏勺",spider.position+Vector3.up*.035f,new(.194f,.38f,.17f));
            returns[spider]=fx.Part(spider.parent,"Hook",Model.InverseTransformPoint(spider.position+new Vector3(0,.094f,-.044f)),new(.09f,.012f,.012f),Steel);
            Mark(machine.Rear,"后槽盖板",machine.Rear.position,new(.185f,.045f,.47f));
            Mark(machine.Panel,"前槽温控",machine.Panel.position,new(.081f,.135f,.231f));
            Mark(machine.Valve,"前槽底阀",machine.Valve.position,new(.139f,.169f,.124f));
            riceValve=Root(null,"Rice drain",new(.112f,.355f,-2.52f));
            fx.Part(riceValve,"Flange",new(.025f,0,0),new(.086f,.042f,.086f),Steel,PrimitiveType.Cylinder).localRotation=Quaternion.Euler(0,0,90);
            fx.Part(riceValve,"Lever",new(-.026f,.054f,0),new(.032f,.142f,.033f),new(.69f,.1f,.036f));
            Mark(riceValve,"煮米线机底阀",riceValve.position,new(.17f,.217f,.18f));
            hen=Instantiate(machine.Cooked,Model,true);
            hen.position=machine.Scoop+Vector3.up*.008f;
            Mark(hen,"汤槽整鸡",hen.position+Vector3.up*.041f,new(.224f,.132f,.248f));
            tin=Instantiate(machine.Spice,Model,true);
            tin.position=machine.Tin;
            var lid=Instantiate(desk.stock.infuser.hinge.Find("Mesh cap"),tin,true);
            lidOfTin=lid;
            lid.position=tin.position+Vector3.up*.068f;
            scraps=Root(tin,"Aromatics",Vector3.up*.04f);
            for(int i=0;i<9;i++)
                fx.Part(scraps,"Aromatic",new(.028f*Mathf.Cos(i*4),0,.028f*Mathf.Sin(i*4)),new(.021f,.036f,.024f),
                    i%3==0?new(.46f,.59f,.12f):new(.86f,.71f,.39f),PrimitiveType.Sphere);
            returns[tin]=machine.Front;
            Mark(tin,"带链香料盒",tin.position+Vector3.up*.056f,new(.17f,.125f,.165f));
            soup=fx.Part(Model,"Remaining stock",new(0,.79f,-.157f),new(.57f,.004f,.281f),new(.82f,.64f,.31f));
            Mark(fx.Basket,"翻斗滤篮",new(1.064f,.925f,-.461f),new(.39f,.141f,.395f));
        }

        Transform Soil(Vector3 pos,string label,bool ground,bool bits=false)
        {
            var t=Root(null,label,pos);
            stains.Add(t);
            for(int i=0;i<9;i++)
            {
                float r=ground?.17f:.072f;
                var p=new Vector3(Mathf.Cos(i*7)*r*i/9,.002f+i*.00025f,Mathf.Sin(i*4)*r*i/9);
                float d=bits?.037f:(ground?.237f:.104f)*(1-i*.074f);
                var blob=fx.Part(t,bits?"Crumb":"Splash",p,new(d,bits?.014f:.003f,d*.62f),
                    bits?(i%2==0?new(.44f,.54f,.12f):new(.92f,.66f,.34f)):new(.41f,.255f,.107f),PrimitiveType.Sphere);
                blob.localRotation=Quaternion.Euler(0,57*i,0);
                if(label=="汤机前沿" || label=="双水槽边缘"){
                    blob.localPosition=new(0,.002f+i*.00016f,(i-4)*.019f);
                    blob.localScale=new(.024f,.002f,.047f);
                    blob.localRotation=Quaternion.identity;
                }
            }
            Mark(t,label,pos+Vector3.up*.039f,ground?new(.514f,.098f,.51f):new(.242f,.089f,.24f));
            return t;
        }
        void InstallSoil()
        {
            tables.Add(Soil(new(1.699f,.967f,-3.362f),"吧台",false));
            tables.Add(Soil(new(1.678f,.967f,-3.82f),"出餐口外侧",false));
            foreach(var n in new[]{"Table_4","Table_2","Table_Window_A","Table_Rear_A"}){
                var p=GameObject.Find(n).GetComponent<BoxCollider>().bounds.center;
                tables.Add(Soil(new(p.x-.13f,.801f,p.z+.09f),"餐桌 "+(tables.Count-1),false));
            }
            surfaces.Add(Soil(new(1.133f,.967f,-3.731f),"出餐口内侧",false));
            var rim=Soil(new(.181f,.916f,-6.566f),"汤机前沿",false);
            surfaces.Add(rim);
            surfaces.Add(Soil(new(.851f,.887f,.446f),"双水槽边缘",false));
            foreach(float z in new[]{.68f,-2.9f,-5.28f,-7.56f}){
                debris.Add(Soil(new(2.378f,Lobby,z+.13f),"餐区碎屑",true,true));
                hall.Add(Soil(new(2.274f,Lobby,z),"前厅地面",true));
            }
            foreach(var pos in new Vector3[]{new(-.31f,Tile,-6.13f),new(-1.103f,Tile,-4.3f),
                new(-.272f,Tile,-2.54f),new(-1.1f,Tile,-.84f),new(.289f,Tile,.36f)})
                kitchen.Add(Soil(pos,"后厨地面",true));
        }

        void InstallCart()
        {
            cart=fx.Sink.Find("Cart Solids bin");
            liquid=fx.Sink.Find("Cart Liquid bin");
            fx.Part(cart,"Pull handle",new(0,.466f,-.116f),new(.29f,.026f,.032f),Steel);
            foreach(float x in new[]{-.16f,.16f})
                fx.Part(cart,"Wheel",new(x,.026f,0),new(.052f,.017f,.052f),Color.black,PrimitiveType.Cylinder).localRotation=Quaternion.Euler(0,0,90);
            waste=Root(cart,"Scraps",Vector3.up*.407f);
            for(int i=0;i<24;i++)
                fx.Part(waste,"Discard",new(.14f*Mathf.Sin(i*2),i*.002f,.064f*Mathf.Cos(i)),new(.088f,.052f,.062f),
                    i%4==0?new(.45f,.47f,.16f):new(.76f,.5f,.24f),PrimitiveType.Sphere);
            Mark(cart,"翻斗下厨余桶",new(.846f,.365f,-.46f),new(.23f,.481f,.415f));
            Mark(liquid,"前桶",liquid.position,new(.1f,.1f,.1f));
            dump=Root(null,"Collection",new(2.887f,.042f,-9.65f));
            fx.Part(dump,"Base",new(0,.036f,0),new(.68f,.072f,.632f),Damp);
            for(int j=0;j<4;j++){
                var wall=Root(dump,"Side",Vector3.zero);
                wall.localRotation=Quaternion.Euler(0,90*j,0);
                fx.Part(wall,"Wall",new(0,.366f,.307f),new(.632f,.697f,.03f),new(.045f,.31f,.214f));
                fx.Part(wall,"Lip",new(0,.727f,.307f),new(.682f,.038f,.068f),Steel);
            }
            var sign=Root(dump,"Sign",new(-.329f,.476f,0));
            sign.localRotation=Face;
            var txt=sign.gameObject.AddComponent<TextMesh>();
            txt.text="FOOD WASTE";txt.anchor=TextAnchor.MiddleCenter;txt.characterSize=.014f;txt.fontSize=45;
            var binBody=dump.gameObject.AddComponent<BoxCollider>();
            binBody.center=Vector3.up*.361f;
            binBody.size=new(.64f,.722f,.64f);
            Mark(dump,"店外清运点",dump.position+Vector3.up*.46f,new(.75f,.66f,.69f));
            foreach(Vector3 p in new Vector3[]{new(.48f,Tile,-1.42f),new(2.253f,Lobby,-1.42f),
                new(2.251f,Lobby,-3.52f),new(2.251f,Lobby,-5.62f),new(2.14f,Lobby,-7.72f),new(2.12f,.042f,-9.55f)})
            {
                var t=Root(null,"Route disc",p);
                checkpoints.Add(t);
                fx.Part(t,"Stop",new(0,.008f,0),new(.28f,.006f,.28f),new(.09f,.59f,.422f),PrimitiveType.Cylinder);
                Mark(t,"清运路径",p+Vector3.up*.13f,new(.56f,.28f,.56f));
            }
        }

        public void ResetShift()
        {
            StopAllCoroutines();
            if(Running){
                focus.TargetFilter=null;
                boiler.SetWaterProgressImmediate(0);
            }
            busy=Running=machine.Cleaning=machine.Heating=spraying=false;
            carried=null;
            tethered=true;
            machine.MoveSpoon=machine.RearTravel=0;
            targets[machine.Rear].Label="取下后槽盖板";
            jet.enabled=hose.enabled=runoff.enabled=false;
            coil.gameObject.SetActive(true);
            roller.localPosition=Vector3.zero;
            foreach(var pair in home){
                var t=pair.Key;
                t.SetPositionAndRotation(pair.Value.p,pair.Value.r);
                targets[t].gameObject.SetActive(false);
            }
            foreach(var t in stains){
                t.localScale=Vector3.one;
                t.gameObject.SetActive(false);
                foreach(var r in t.GetComponentsInChildren<Renderer>(true))
                    if(r.name=="Splash")r.sharedMaterial=fx.Finish(new(.41f,.255f,.107f));
            }
            foreach(var t in checkpoints)t.gameObject.SetActive(false);
            foreach(var item in targets) item.Value.Visual=item.Key;
            foreach(var t in new[]{waste,hen,tin,soup,sweepings})t.gameObject.SetActive(false);
            scraps.SetParent(tin,false);
            scraps.localPosition=Vector3.up*.04f;
            scraps.localRotation=Quaternion.identity;
            scraps.gameObject.SetActive(true);
            lidOfTin.localPosition=Vector3.up*.068f;
            lidOfTin.localRotation=Quaternion.identity;
            steps.Clear();
            index=0;
            correction=null;
        }

        Transform lidOfTin;
        void Add(Transform item,string hint,Func<IEnumerator> animation)
        {
            steps.Add((targets[item],hint,animation));
            targets[item].gameObject.SetActive(true);
            item.gameObject.SetActive(true);
        }
        void Take(Transform item,string label)=>Add(item,"取"+label,()=>Pick(item));
        void Return(Transform item,string label)=>Add(item,"归还"+label,()=>PutBack(item));

        public void Begin(TrainingModuleId module)
        {
            Running=true;
            foreach(var tool in new[]{blue,red,broom,bucket,nozzle})targets[tool].gameObject.SetActive(true);
            focus.TargetFilter=action=>action is CleanTarget hit &&
                (MovingBin || (eye.position.x>1.48f)==(hit.transform.position.x>=1.5f));
            if(module!=TrainingModuleId.CleanKitchen)
            {
                Take(hallRag,"餐具架旁的蓝抹布");
                foreach(var table in tables) Add(table,"擦净"+table.name,()=>Scrub(table));
                Return(hallRag,"前厅抹布");
                Take(broom,"扫帚和簸箕");
                foreach(var pile in debris)Add(pile,"扫起地面碎屑",()=>Scrub(pile));
                Add(fx.Basket,"将碎屑倒进翻斗滤篮",EmptyPan);
                Return(broom,"扫帚和簸箕");
                Take(blue,"前厅蓝拖把");
                Add(bucket,"浸湿拖把，压下挤水杆",Wring);
                foreach(var patch in hall)Add(patch,"湿拖前厅地面",()=>Scrub(patch));
                Return(blue,"蓝拖把");
            }
            kitchenStart=steps.Count;
            if(module!=TrainingModuleId.CleanHall)
            {
                machine.Cleaning=machine.Heating=true;
                targets[machine.Rear].gameObject.SetActive(true);
                boiler.SetWaterProgressImmediate(1);
                soup.gameObject.SetActive(true);
                Add(machine.Panel,"关闭前槽加热",PowerOff);
                Take(spider,"大漏勺");
                Add(hen,"用大漏勺捞出整鸡，沥汤",LiftChicken);
                Add(fx.Basket,"整鸡倒进翻斗",()=>Tip(false));
                Return(spider,"大漏勺");
                Add(tin,"解下链钩，提起香料盒",()=>Pick(tin));
                Add(fx.Basket,"打开滤盒倒出姜、蒜、大葱",()=>Tip(true));
                Return(tin,"空香料盒");
                Add(machine.Valve,"打开底阀排尽余汤并关阀",()=>Drain(false));
                Add(riceValve,"打开煮米线机底阀排水并关阀",()=>Drain(true));
                Take(sinkRag,"双水槽墙挂红抹布");
                foreach(var t in surfaces)Add(t,"擦净"+t.name,()=>Scrub(t));
                Return(sinkRag,"后厨抹布");
                Take(nozzle,"墙上水管，开龙头");
                foreach(var t in kitchen)Add(t,"朝排水沟冲洗地面",()=>Rinse(t));
                Add(nozzle,"关水并盘挂水管",()=>PutBack(nozzle));
                Take(red,"后厨红拖把");
                foreach(var t in kitchen)Add(t,"拖干后厨余水",()=>Scrub(t));
                Return(red,"红拖把");
            }
            disposalStart=steps.Count;
            if(module==TrainingModuleId.CloseStore)
            {
                Add(cart,"拉出翻斗下方的厨余桶",RollOut);
                for(int i=0;i<checkpoints.Count;i++){
                    int j=i;
                    Add(checkpoints[j],i==1?"拉桶穿过绿色门帘":i==5?"经正门到清运点":"沿通道拉桶前进",()=>Roll(j));
                }
                Add(dump,"将厨余倒入店外收集箱",Unload);
                for(int i=checkpoints.Count-2;i>=0;i--){
                    int j=i;
                    Add(checkpoints[j],i==0?"穿过门帘返回后厨":"拉回空桶",()=>Roll(j));
                }
                Add(cart,"把空桶推回翻斗下方",RollHome);
            }
            SetMarker();
        }

        void SetMarker()
        {
            foreach(var pair in returns)
                targets[pair.Key].Visual=pair.Key==carried?pair.Value:pair.Key;
            foreach(var t in checkpoints)t.gameObject.SetActive(Next && Next.Visual==t);
            targets[cart].Visual=index==disposalStart?liquid:cart;
        }

        public bool Accepts(CleanTarget hit)
        {
            if(!Running || busy || App.IsPaused || !App.IsSessionActive || !Next)return false;
            if(hit==targets[machine.Rear])return machine.Cleaning && !machine.Heating && !carried && index<disposalStart;
            if(Next==hit)return true;
            var t=hit.Visual;
            if(t==liquid || MovingBin || stains.Contains(t))return false;
            return t==red || t==blue || t==broom || t==bucket || t==machine.Valve || t==riceValve || t==nozzle;
        }
        public void Use(CleanTarget hit)
        {
            if(!Accepts(hit))return;
            if(hit==targets[machine.Rear]){
                StartCoroutine(InspectRear());
                return;
            }
            if(machine.RearTravel>0){
                App.ShowTicket("请先放回后槽盖板");
                return;
            }
            if(hit!=Next){
                correction="请先"+Hint;
                App.LogStep("clean."+index,"误选"+hit.Label,"",0,steps[index].hint);
                App.ShowTicket(correction);
                return;
            }
            StartCoroutine(Perform());
        }
        IEnumerator InspectRear()
        {
            busy=true;
            float start=machine.RearTravel;
            yield return Tween(1.15f,u=>machine.RearTravel=Mathf.Lerp(start,1-start,u));
            targets[machine.Rear].Label=start==0?"放回后槽盖板":"取下后槽盖板";
            busy=false;
        }

        IEnumerator Perform()
        {
            busy=true;
            yield return steps[index].action();
            App.LogStep("clean."+index,steps[index].hint,index<kitchenStart && steps[index].hint.Contains("擦")?"Wipe":"",1);
            index++;
            busy=false;
            SetMarker();
            if(index<steps.Count)yield break;
            int errors=App.SessionErrorCount;
            int score=Math.Max(0,100-errors*5);
            bool pass=score>=80;
            var report=$"{Title}\n总分：{score}\n进度：100%\n错误：{errors}\n用时：{TrainingAppFlowController.FormatTime(App.SessionElapsedSeconds)}\n"+
                $"任务：清洁任务 {steps.Count} 项\n结果：{(pass?"通过":"请复训")}\n建议：{correction??"保持分区用具归位"}";
            focus.TargetFilter=null;
            App.Trace.Grade("clean-v1","完成全部项目，每次错误扣 5 分，满 80 分通过。",score,
                new[]{"清洁规范"},new float[]{score},new float[]{100});
            App.CompleteSession(pass,report);
        }

#if UNITY_EDITOR
        // Script reload restores Unity object references but drops the station, delegates and
        // dictionaries. Rebuild the whole scene once instead of duplicating the installed props.
        void OnEnable()
        {
            if (!Application.isPlaying || machine != null || !Model) return;
            var scene = gameObject.scene;
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (!this || !Application.isPlaying || machine != null || !scene.isLoaded) return;
                if (scene.buildIndex < 0)
                {
                    Debug.LogWarning("打烊工位在脚本重载后需要重新进入播放模式。");
                    return;
                }
                Debug.Log("脚本重载后重新初始化门店工位，返回主菜单。");
                UnityEngine.SceneManagement.SceneManager.LoadScene(scene.buildIndex);
            };
        }
#endif

        void LateUpdate()
        {
            if (machine == null) return;
            machine.Update();
            if(!Running || App.IsPaused)return;
            targets[machine.Rear].transform.position=machine.Rear.position;
            if(machine.Cleaning && tethered && tin.gameObject.activeSelf)machine.Link(tin.position+Vector3.up*.08f);
            if(!busy && carried)Hold();
            if(spraying)Feed();
        }
    }
}
