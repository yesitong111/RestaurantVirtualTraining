using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using RestaurantVirtualTraining.Training.BrothPreparation;
using Phase = RestaurantVirtualTraining.UI.TrainingApp.TicketDesk.Phase;
using static RestaurantVirtualTraining.UI.TrainingApp.WashFixtures;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    public sealed class Dishwashing : MonoBehaviour
    {
        internal enum Place { Pick, Basket, Right, Left, RightTap, LeftTap, Soap, Box, Stack, Cabinet, Cold, Sticks, Spoons }
        enum Step { Idle, Pick, Empty, Tip, Soap, WashOn, Wash, WashOff, RinseOn, Rinse, RinseOff,
            Box, Drain, Stack, TakeBox, Load, Unload, Sticks, Spoons, Done }
        enum Carry { None, Dirty, Bowls, Both, Spoons }

        sealed class Set
        {
            public Transform bowl, sticks, spoon, soup, scraps;
            public Color broth;
            public TicketPoint point;
        }

        readonly List<Set> batch = new();
        readonly Set[] dishes = new Set[3];
        TicketDesk desk;
        WashFixtures fx;
        internal WashFixtures Fixtures => fx;
        WashWater water;
        Step step;
        Carry carrying;
        Action afterReturn;
        Set current;
        Transform hand, cameraView;
        bool busy, practice;
        float seconds, warningUntil, clock;
        string warning;
        int stacked;
        Transform sink => fx.Sink;
        float Delta => desk.flow.IsPaused ? 0 : Time.deltaTime;
        public Transform Rack => fx.Rack;
        public string Report => $"已回收 {batch.Count} 套 · 碗归位 {stacked} · 筷勺{(step==Step.Done?"已归位":step>=Step.Unload?"已消毒":"待消毒")}";
        public float Progress => step<Step.Tip ? (practice ? batch.Count*.05f : 0) :
            Mathf.Lerp(practice?.15f:0,1,Mathf.InverseLerp((int)Step.Tip,(int)Step.Done,(int)step));
        internal bool Accepting => !busy && !desk.flow.IsPaused && desk.flow.IsSessionActive &&
            desk.flow.CurrentScreen==TrainingUiScreen.TrainingHud && desk.State is Phase.Return or Phase.Washing;
        (Place place,string hint) Task => step switch
        {
            Step.Pick => (Place.Pick,$"从回收台拿起第 {batch.Count+1} 套餐具"),
            Step.Empty => (Place.Basket,"取出筷勺，将剩汤和米线倒入滤篮"),
            Step.Tip => (Place.Basket,"提起前沿，向墙翻转滤篮倒渣"),
            Step.Soap => (Place.Soap,"给右槽添加洗洁精"),
            Step.WashOn => (Place.RightTap,"打开右槽水龙头"),
            Step.Wash => (Place.Right,"刷洗右槽内的碗、筷和汤勺"),
            Step.WashOff => (Place.RightTap,"关闭右槽水龙头"),
            Step.RinseOn => (Place.LeftTap,"打开左槽水龙头"),
            Step.Rinse => (Place.Left,"移到左槽，用清水漂洗"),
            Step.RinseOff => (Place.LeftTap,"关闭左槽水龙头"),
            Step.Box => (Place.Box,"将洗净的筷勺放入架上白盒"),
            Step.Drain => (Place.Left,"倾斜碗口沥水，端起碗摞"),
            Step.Stack => (Place.Stack,"送到出餐口内沿叠放"),
            Step.TakeBox => (Place.Box,"从白盒取出整批筷勺"),
            Step.Load => (Place.Cabinet,"放入吧台下左侧单门消毒柜，启动消毒"),
            Step.Unload => (Place.Cabinet,"消毒完成，取出筷勺"),
            Step.Sticks => (Place.Sticks,"将筷子放入吧台下层左格"),
            Step.Spoons => (Place.Spoons,"将汤勺放入下层右格"),
            _ => (Place.Pick,"餐具已归位")
        };
        public string Hint => Time.time<warningUntil ? warning :
            seconds>0 ? $"模拟消毒中 · 剩余 {Mathf.CeilToInt(seconds)} 秒" :
            busy ? "正在操作 · "+Task.hint : Task.hint;
        internal Place Expected => Task.place;
        public (string key,string label,bool wait) Guide => (fx.Points[Expected].name,Task.hint,busy);
        public string DirtyName(int i) => dishes[i].bowl.name;

        internal void Setup(TicketDesk owner)
        {
            desk=owner;
            cameraView=GameObject.FindWithTag("MainCamera").transform;
            fx=new WashFixtures(this,owner);
            hand=Root(null,"Dish carry",Vector3.zero);
            water=new WashWater(fx);
            for (int i=0;i<dishes.Length;i++)
            {
                var d=dishes[i]=new Set();
                d.bowl=fx.Bowl(null,Vector3.zero);
                d.bowl.name="Used bowl "+i;
                d.bowl.gameObject.layer=6;
                var hit=d.bowl.gameObject.AddComponent<BoxCollider>();
                hit.size=new Vector3(.23f,.13f,.23f);
                hit.center=Vector3.up*.065f;
                hit.isTrigger=true;
                d.point=d.bowl.gameObject.AddComponent<TicketPoint>();
                d.point.kind=TicketPoint.Kind.Meal;
                d.point.desk=desk;
                d.sticks=Root(null,"Batch sticks",Vector3.zero);
                d.spoon=Root(null,"Batch spoon",Vector3.zero);
                fx.Tools(d.sticks,false);
                fx.Tools(d.spoon,true);
                d.soup=fx.Part(d.bowl,"Leftover",Vector3.up*.046f,new(.171f,.005f,.171f),Color.white,PrimitiveType.Sphere);
                d.scraps=Root(d.bowl,"Food scraps",Vector3.up*.05f);
                for(int j=0;j<12;j++)
                {
                    float a=j*2.4f;
                    var part=fx.Part(d.scraps,"Remnant",new Vector3(Mathf.Sin(a)*.043f,j*.0007f,Mathf.Cos(a)*.034f),
                        j%3==0?new(.019f,.009f,.024f):new(.004f,.004f,.047f),
                        j%3==0?new Color(.27f,.46f,.13f):new Color(.97f,.87f,.69f),PrimitiveType.Sphere);
                    part.localRotation=Quaternion.Euler(0,17*j,0);
                }
            }
            ResetBatch();
        }

        static void Put(Transform t, Transform parent,Vector3 pos,Quaternion rot=default)
        {
            t.SetParent(parent,false);
            t.SetLocalPositionAndRotation(pos,rot==default?Quaternion.identity:rot);
        }

        public void ResetBatch()
        {
            StopAllCoroutines();
            step=Step.Idle;
            carrying=Carry.None;
            warningUntil=seconds=clock=stacked=0;
            afterReturn=null;
            busy=practice=false;
            batch.Clear();
            water.Reset();
            fx.Basket.localRotation=fx.Door.localRotation=Quaternion.identity;
            foreach (var lever in fx.Levers) lever.localRotation=Quaternion.identity;
            Put(fx.Sponge,sink,new(.297f,.838f,-.09f));
            fx.Soap.Find("Pump").localPosition=new(-.013f,.2f,0);
            foreach (var d in dishes)
            {
                Put(d.bowl,null,Vector3.zero);
                Put(d.scraps,d.bowl,Vector3.up*.05f);
                Put(d.sticks,d.bowl,new(-.028f,.098f,0));
                Put(d.spoon,d.bowl,new(.021f,.082f,.036f),Quaternion.Euler(-33,0,0));
                d.soup.SetLocalPositionAndRotation(Vector3.up*.046f,Quaternion.identity);
                d.soup.localScale=new(.171f,.005f,.171f);
                d.scraps.gameObject.SetActive(true);
                d.soup.gameObject.SetActive(true);
                d.bowl.gameObject.SetActive(false);
                d.point.GetComponent<Collider>().enabled=false;
            }
        }

        public void SetDirty(int slot,Vector3 position,BrothFlavorType flavor)
        {
            var d=dishes[slot];
            d.bowl.position=position;
            d.bowl.gameObject.SetActive(true);
            d.broth=flavor switch
            {
                BrothFlavorType.Spicy => new(.59f,.096f,.021f),
                BrothFlavorType.Tomato => new(.93f,.25f,.053f),
                _ => new(.95f,.69f,.31f)
            };
            d.soup.GetComponent<Renderer>().sharedMaterial=fx.Finish(d.broth);
            if (!practice)
            {
                d.point.owner=desk.Shift.Orders[slot].Service;
                d.point.GetComponent<Collider>().enabled=true;
            }
        }

        public void Begin(bool standalone)
        {
            practice=standalone;
            if (practice)
            {
                for (int i=0;i<dishes.Length;i++)
                    SetDirty(i,sink.TransformPoint(-1.56f+.258f*i,.82f,0),(BrothFlavorType)i);
            }
            step=practice?Step.Pick:Step.Tip;
        }

        public void TakeReturn(int slot, Action callback)
        {
            desk.flow.LogStep("wash.Pick",$"回收第 {batch.Count+1} 套餐具");
            current=dishes[slot];
            current.point.GetComponent<Collider>().enabled=false;
            afterReturn=callback;
            step=Step.Empty;
            carrying=Carry.Dirty;
            warningUntil=0;
            Put(current.bowl,hand,Vector3.zero);
            Follow();
        }

        void RecordAction(string mistake=null)
        {
            var (lesson,chapter)=step switch
            {
                Step.Wash or Step.WashOn or Step.WashOff or Step.Soap => ("Wash",0),
                Step.RinseOn => ("Wash",1),
                Step.Rinse or Step.RinseOff => ("Wash",2),
                Step.Load or Step.Unload => ("Sort",0),
                Step.Sticks => ("Sort",1),
                Step.Spoons => ("Sort",2),
                _ => ("",0)
            };
            desk.flow.LogStep("wash."+step,mistake??Task.hint,lesson,chapter,mistake==null?"":Task.hint);
        }

        internal void Use(Place place)
        {
            if (!Accepting) return;
            if (place!=Expected)
            {
                warning=place==Place.Cold ? "右侧是饮料冰柜，请用左侧消毒柜" :
                    step==Step.Empty ? "先将剩汤和残渣倒入滤篮" :
                    "位置不对，请操作"+fx.Points[Expected].Label;
                warningUntil=Time.time+2;
                RecordAction("误选"+fx.Points[place].Label);
                desk.flow.ShowTicket(warning);
                return;
            }
            warningUntil=0;
            busy=true;
            StartCoroutine(Process());
        }

        void LateUpdate()
        {
            if (!desk || !desk.flow.IsSessionActive || desk.flow.IsPaused) return;
            clock+=Time.deltaTime;
            water.Update(clock);
            Follow();
        }

        void Follow()
        {
            if (carrying==Carry.None && step!=Step.Unload && step!=Step.TakeBox && step!=Step.Drain) return;
            var cam=cameraView;
            var facing=Quaternion.Euler(0,cam.eulerAngles.y,0);
            hand.SetPositionAndRotation(cam.position+facing*new Vector3(.115f,-.27f,.42f),facing);
        }

        public bool Route(Vector3 eye,Vector3 goal,out Vector3 via,out string text)
        {
            bool toBar=Expected is Place.Cabinet or Place.Cold or Place.Sticks or Place.Spoons;
            return StaffCurtain.Waypoint(eye,toBar,goal.z < -2f,out via,out text);
        }

        IEnumerator Tween(float duration,Action<float> update)
        {
            for(float t=0;t<1;t+=Delta/duration)
            {
                update(Mathf.SmoothStep(0,1,t));
                yield return null;
            }
            update(1);
        }

        IEnumerator Move(Transform obj,Vector3 end,float duration,float lift=0,Quaternion rotation=default)
        {
            obj.SetParent(null,true);
            var start=obj.position;
            var before=obj.rotation;
            if (rotation==default) rotation=sink.rotation;
            yield return Tween(duration,t=>{
                obj.SetPositionAndRotation(Vector3.Lerp(start,end,t)+Vector3.up*(4*lift*t*(1-t)),
                    Quaternion.Slerp(before,rotation,t));
            });
        }

        IEnumerator Empty()
        {
            var d=current;
            carrying=Carry.None;
            d.bowl.SetParent(null,true);
            int i=batch.Count;
            var over=sink.TransformPoint(.534f,1.029f,-.175f);
            yield return Move(d.bowl,over,.46f,.06f);
            foreach (var part in new[]{d.sticks,d.spoon})
            {
                bool stick=part==d.sticks;
                float x=stick?.174f:.21f;
                yield return Move(part,sink.TransformPoint(x,.96f,-.079f),.35f,.1f);
                yield return Move(part,sink.TransformPoint(x,stick?.543f+i*.005f:.55f+i*.016f,-.065f),.32f);
            }
            var lip=sink.TransformPoint(.592f,.974f,-.114f);
            var rest=d.bowl.position;
            d.scraps.SetParent(null,true);
            var landing=sink.TransformPoint(.515f+.082f*i,.735f+i*.008f,-.105f);
            yield return Tween(1.55f,t=>{
                float tilt=Mathf.SmoothStep(0,119,Mathf.Clamp01(t*1.7f));
                var q=sink.rotation*Quaternion.Euler(tilt,0,0);
                d.bowl.SetPositionAndRotation(Vector3.Lerp(rest,lip-q*new Vector3(0,.092f,.109f),Mathf.Clamp01(t*2)),q);
                float drain=Mathf.InverseLerp(.18f,.83f,t);
                d.soup.localScale=new Vector3(.17f,.005f,.17f)*(1-drain);
                d.soup.rotation=Quaternion.identity;
                d.soup.position=d.bowl.TransformPoint(0,.045f,.035f*drain);
                var edge=d.bowl.TransformPoint(0,.092f,.109f);
                water.Pour(edge,landing,d.broth,.032f*Mathf.Sin(Mathf.PI*drain));
                float fall=Mathf.InverseLerp(.47f,.87f,t);
                d.scraps.position=t<.47f ? Vector3.Lerp(d.bowl.TransformPoint(0,.05f,0),edge,t/.47f) :
                    Vector3.Lerp(edge,landing,fall*fall);
            });
            water.StopPour();
            d.soup.gameObject.SetActive(false);
            d.scraps.SetParent(fx.Basket,true);
            yield return Move(d.bowl,over,.37f,.04f);
            yield return Move(d.bowl,sink.TransformPoint(-.056f,.995f,-.083f),.41f,.045f);
            yield return Move(d.bowl,sink.TransformPoint(-.102f,.54f+i*.042f,-.11f),.43f);
            batch.Add(d);
        }

        IEnumerator Tip()
        {
            yield return Tween(.72f,t=>fx.Basket.localRotation=Quaternion.Euler(121*t,0,0));
            var start=new Vector3[batch.Count];
            for(int i=0;i<batch.Count;i++)
            {
                start[i]=batch[i].scraps.position;
                batch[i].scraps.SetParent(null,true);
            }
            yield return Tween(.5f,t=>{
                for(int i=0;i<batch.Count;i++)
                {
                    var lip=sink.TransformPoint(.534f+.063f*i,.852f,.044f);
                    batch[i].scraps.position=t<.44f ? Vector3.Lerp(start[i],lip,t/.44f) :
                        Vector3.Lerp(lip,sink.TransformPoint(.601f,.426f,.128f),Mathf.Pow((t-.44f)/.56f,2));
                }
            });
            foreach (var d in batch) d.scraps.gameObject.SetActive(false);
            yield return Tween(.67f,t=>fx.Basket.localRotation=Quaternion.Euler((1-t)*121,0,0));
        }


        IEnumerator Tap(int index,bool open)
        {
            yield return Tween(.34f,t=>{
                float amount=open?t:1-t;
                fx.Levers[index].localRotation=Quaternion.Euler(-38*amount,0,0);
                water.Flow(index,amount);
            });
        }

        IEnumerator Scrub()
        {
            var pad=fx.Sponge;
            yield return Move(pad,sink.TransformPoint(-.056f,.94f,-.106f),.4f,.05f);
            for (int i=batch.Count-1;i>=0;i--)
            {
                var bowl=batch[i].bowl;
                yield return Move(bowl,sink.TransformPoint(-.041f,.731f+i*.026f,-.079f),.32f);
                water.Contact=bowl.position.y+.04f;
                water.Suds(bowl,true);
                yield return Tween(1.45f,t=>{
                    float a=t*6*Mathf.PI;
                    bowl.rotation=sink.rotation*Quaternion.Euler(6*Mathf.Sin(a),t*120,5*Mathf.Cos(a));
                    pad.SetPositionAndRotation(bowl.TransformPoint(.031f*Mathf.Cos(a),.063f+.015f*Mathf.Cos(a),.033f*Mathf.Sin(a)),
                        bowl.rotation*Quaternion.Euler(0,-a*Mathf.Rad2Deg,0));
                });
                water.Suds(bowl,false);
                pad.position=bowl.position+Vector3.up*.14f;
                // Leave washed bowls in the rear half so the next one is accessible.
                yield return Move(bowl,sink.TransformPoint(.035f,.54f+(batch.Count-1-i)*.042f,.08f),.46f,.07f);
            }
            water.Contact=0;
            yield return Move(pad,sink.TransformPoint(.189f,.59f,-.06f),.36f,.02f);
            yield return Tween(1,t=>pad.position=sink.TransformPoint(.189f,.566f+(batch.Count-1)*.016f,.083f*Mathf.Sin(6*Mathf.PI*t)-.06f));
            yield return Move(pad,sink.TransformPoint(.297f,.838f,-.09f),.48f,.1f);
        }

        IEnumerator Rinse()
        {
            for(int i=0;i<batch.Count;i++)
            {
                var d=batch[i];
                yield return Move(d.bowl,sink.TransformPoint(.035f,.906f,.075f),.35f);
                yield return Move(d.bowl,sink.TransformPoint(-.063f,.938f,-.108f),.28f);
                yield return Move(d.bowl,sink.TransformPoint(-.618f,.804f,-.028f),.62f,.062f);
                water.Contact=d.bowl.position.y+.044f;
                water.Suds(d.bowl,true);
                yield return Tween(1.23f,t=>{
                    d.bowl.rotation=sink.rotation*Quaternion.Euler(14*Mathf.Sin(t*2*Mathf.PI),215*t,12);
                    water.Fade(t);
                });
                water.Suds(d.bowl,false);
                yield return Move(d.bowl,sink.TransformPoint(-.655f,.54f+i*.042f,-.04f),.42f);
                water.Contact=0;
            }
            for(int j=batch.Count-1;j>=0;j--)
            {
                var d=batch[j];
                int i=batch.Count-1-j;
                yield return Move(d.sticks,sink.TransformPoint(.165f,.922f,-.079f),.31f);
                yield return Move(d.spoon,sink.TransformPoint(.204f,.922f,-.079f),.31f);
                var a=d.sticks.position;
                var b=d.spoon.position;
                yield return Tween(.83f,t=>{
                    var target=sink.TransformPoint(-.61f,.88f,.01f+.065f*Mathf.Sin(3*Mathf.PI*t));
                    d.sticks.position=Vector3.Lerp(a,target,Mathf.Min(t*1.8f,1));
                    d.spoon.position=Vector3.Lerp(b,target+sink.right*.04f,Mathf.Min(t*1.8f,1));
                });
                yield return Move(d.sticks,sink.TransformPoint(-.433f,.55f+.01f*i,-.05f),.31f);
                yield return Move(d.spoon,sink.TransformPoint(-.391f,.555f+.023f*i,-.05f),.31f);
            }
        }

        IEnumerator StoreTools()
        {
            for (int i=batch.Count-1;i>=0;i--)
            {
                var d=batch[i];
                var rot=sink.rotation*Quaternion.Euler(0,90,0);
                foreach (var part in new[]{d.sticks,d.spoon})
                {
                    yield return Move(part,sink.TransformPoint(-.42f,1.03f,-.12f),.36f);
                    yield return Move(part,sink.TransformPoint(-.33f,1.63f,-.15f),.46f,.03f,rot);
                    int layer=batch.Count-1-i;
                    var destination=fx.BoxBase+sink.forward*(part==d.sticks?-.064f+.021f*layer:.034f)+
                        Vector3.up*(part==d.sticks?.003f:.009f+.016f*layer);
                    yield return Move(part,destination+Vector3.up*.163f,.29f,.015f,rot);
                    yield return Move(part,destination,.16f,0,rot);
                }
            }
        }

        IEnumerator Drain()
        {
            for(int i=batch.Count-1;i>=0;i--)
            {
                var b=batch[i].bowl;
                yield return Move(b,sink.TransformPoint(-.65f,.907f,-.151f),.44f);
                yield return Tween(.82f,t=>{
                    float a=Mathf.Sin(t*Mathf.PI);
                    b.rotation=sink.rotation*Quaternion.Euler(119*a,0,0);
                    var edge=b.TransformPoint(0,.09f,.109f);
                    water.Pour(edge,sink.TransformPoint(-.65f,.734f,-.08f),WashWater.Aqua,.009f*Mathf.InverseLerp(.74f,1,a));
                });
                water.StopPour();
                yield return Move(b,sink.TransformPoint(-.65f,.54f+.042f*i,-.04f),.34f);
            }
            var pile=batch[0].bowl;
            for(int i=1;i<batch.Count;i++) Put(batch[i].bowl,pile,Vector3.up*(.042f*i));
            yield return Move(pile,sink.TransformPoint(-.65f,.958f,-.124f),.48f);
            yield return Move(pile,hand.position,.41f,.028f,hand.rotation);
            carrying=Carry.Bowls;
            for(int i=0;i<batch.Count;i++) Put(batch[i].bowl,hand,Vector3.up*(.042f*i));
        }

        void HoldTools()
        {
            carrying=Carry.Both;
            Follow();
            for(int i=0;i<batch.Count;i++)
            {
                Put(batch[i].sticks,hand,new(-.062f+i*.019f,0,0));
                Put(batch[i].spoon,hand,new(.014f+.043f*i,0,0));
            }
        }

        IEnumerator Cabinet(bool load)
        {
            var door=fx.Door;
            var bar=fx.Bar;
            yield return Tween(.62f,t=>door.localRotation=Quaternion.Euler(0,86*t,0));
            if (load) carrying=Carry.None;
            for(int i=0;i<batch.Count;i++)
            {
                var d=batch[i];
                foreach(var item in new[]{d.sticks,d.spoon})
                {
                    var stick=item==d.sticks;
                    float x=-.213f+(i-1)*.061f;
                    float y=stick?.521f:.345f;
                    var entry=bar.TransformPoint(x,y+.054f,-.435f);
                    if (load) yield return Move(item,entry,.29f,.019f,bar.rotation);
                    else yield return Move(item,entry,.3f,.025f,bar.rotation);
                    if (load) yield return Move(item,bar.TransformPoint(x,y,-.03f),.29f,.018f,bar.rotation);
                    else
                    {
                        var offset=new Vector3(stick?-.062f+i*.019f:.014f+.043f*i,0,0);
                        yield return Move(item,hand.TransformPoint(offset),.24f,.025f,hand.rotation);
                        Put(item,hand,offset);
                    }
                }
            }
            if (!load) HoldTools();
            yield return Tween(.6f,t=>door.localRotation=Quaternion.Euler(0,86*(1-t),0));
            if (load)
            {
                // Accelerated training cycle, not a real-world sterilization timer.
                for(seconds=6;seconds>0;seconds-=Delta) yield return null;
                seconds=0;
            }
        }

        IEnumerator Process()
        {
            switch (step)
            {
                case Step.Pick:
                    TakeReturn(batch.Count,null);
                    busy=false;
                    yield break;
                case Step.Empty:
                    yield return Empty();
                    RecordAction();
                    step=practice ? batch.Count==dishes.Length ? Step.Tip : Step.Pick : Step.Idle;
                    busy=false;
                    var cb=afterReturn;
                    afterReturn=null;
                    cb?.Invoke();
                    yield break;
                case Step.Tip: yield return Tip(); break;
                case Step.Soap:
                    var pump=fx.Soap.Find("Pump");
                    yield return Tween(.55f,t=>pump.localPosition=new(-.013f,.2f-.018f*Mathf.Sin(t*Mathf.PI),0));
                    break;
                case Step.WashOn: yield return Tap(0,true); break;
                case Step.Wash: yield return Scrub(); break;
                case Step.WashOff: yield return Tap(0,false); break;
                case Step.RinseOn: yield return Tap(1,true); break;
                case Step.Rinse: yield return Rinse(); break;
                case Step.RinseOff: yield return Tap(1,false); break;
                case Step.Box: yield return StoreTools(); break;
                case Step.Drain: yield return Drain(); break;
                case Step.Stack:
                    carrying=Carry.None;
                    for (int i=batch.Count-1;i>=0;i--)
                    {
                        yield return Move(batch[i].bowl,fx.StackBase+Vector3.up*(.042f*(fx.InitialBowls+stacked)),.4f,.11f);
                        stacked++;
                    }
                    break;
                case Step.TakeBox:
                    for(int i=0;i<batch.Count;i++)
                    {
                        foreach(var item in new[]{batch[i].sticks,batch[i].spoon})
                        {
                            yield return Move(item,item.position+Vector3.up*.162f,.16f,0,item.rotation);
                            yield return Move(item,sink.TransformPoint(-.33f,1.59f,-.147f),.21f,0,item.rotation);
                            var offset=new Vector3(item==batch[i].sticks?-.062f+i*.019f:.014f+.043f*i,0,0);
                            yield return Move(item,hand.TransformPoint(offset),.32f,0,hand.rotation);
                            Put(item,hand,offset);
                        }
                    }
                    HoldTools();
                    break;
                case Step.Load: yield return Cabinet(true); break;
                case Step.Unload: yield return Cabinet(false); break;
                case Step.Sticks:
                case Step.Spoons:
                    bool sticks=step==Step.Sticks;
                    var bin=fx.Points[Expected].Visual;
                    carrying=sticks?Carry.Spoons:Carry.None;
                    for(int i=0;i<batch.Count;i++)
                    {
                        var item=sticks?batch[i].sticks:batch[i].spoon;
                        var p=new Vector3((i-1)*.046f,sticks?.018f:.05f,0);
                        yield return Move(item,bin.TransformPoint(p+new Vector3(0,.037f,-.31f)),.28f,.02f,bin.rotation);
                        yield return Move(item,bin.TransformPoint(p+Vector3.up*.039f),.28f,0,bin.rotation);
                        yield return Move(item,bin.TransformPoint(p),.13f,0,bin.rotation);
                    }
                    break;
            }
            RecordAction();
            step++;
            busy=false;
            if (step==Step.Done) desk.FinishWash();
        }

        void OnDestroy()
        {
            water?.Dispose();
            fx?.Dispose();
        }
    }
}
