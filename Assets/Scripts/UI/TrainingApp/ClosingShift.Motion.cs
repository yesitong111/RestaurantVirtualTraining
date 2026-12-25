using System;
using System.Collections;
using UnityEngine;
using static RestaurantVirtualTraining.UI.TrainingApp.WashFixtures;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    public sealed partial class ClosingShift
    {
        IEnumerator Tween(float seconds,Action<float> act)
        {
            for(float t=0;t<1;t+=Delta/seconds)
            {
                act(Mathf.SmoothStep(0,1,t));
                yield return null;
            }
            act(1);
        }

        IEnumerator Move(Transform t,Vector3 end,Quaternion rotation,float lift=.121f,float duration=.56f)
        {
            var start=t.position;
            var r=t.rotation;
            yield return Tween(duration,u=>{
                t.SetPositionAndRotation(Vector3.Lerp(start,end,u)+Vector3.up*(4*u*(1-u)*lift),
                    Quaternion.Slerp(r,rotation,u));
            });
        }

        bool PoleHeld=>carried==blue || carried==red || carried==broom;
        Quaternion Heading=>Quaternion.Euler(0,eye.eulerAngles.y,0);
        Vector3 Grip
        {
            get
            {
                if(PoleHeld)return eye.position+Heading*new Vector3(.137f,-1.084f,.235f);
                var v=eye.TransformPoint(.178f,-.205f,.412f);
                v.y=Mathf.Max(1.114f,v.y);
                return v;
            }
        }
        Quaternion HandAngle=>PoleHeld?Heading*Quaternion.Euler(-10,0,2):
            carried==nozzle?eye.rotation*Quaternion.Euler(84,0,0):Heading;
        void Hold()
        {
            carried.SetPositionAndRotation(Grip,HandAngle);
            if(carried==broom)pan.SetPositionAndRotation(Grip-Heading*Vector3.right*.326f,Heading);
            if(carried==spider && hen.gameObject.activeSelf && Next==targets[fx.Basket])
                hen.SetPositionAndRotation(Grip+Vector3.up*.052f,HandAngle);
        }

        IEnumerator Pick(Transform tool)
        {
            carried=tool;
            if(tool==nozzle){
                spraying=true;
                coil.gameObject.SetActive(false);
            }
            if(tool==tin)tethered=false;
            if(tool==tin)yield return Move(tin,tin.position+Vector3.up*.229f,tin.rotation,.015f);
            var start=tool.position;
            var rot=tool.rotation;
            yield return Tween(.58f,u=>{
                tool.SetPositionAndRotation(Vector3.Lerp(start,Grip,u)+Vector3.up*(.113f*Mathf.Sin(Mathf.PI*u)),
                    Quaternion.Slerp(rot,HandAngle,u));
                if(tool==broom)pan.SetPositionAndRotation(Vector3.Lerp(home[pan].p,Grip-Heading*Vector3.right*.326f,u),
                    Quaternion.Slerp(home[pan].r,Heading,u));
            });
        }
        IEnumerator PutBack(Transform tool)
        {
            var to=home[tool];
            if(tool==tin)yield return Move(tin,to.p+Vector3.up*.215f,to.r);
            if(tool==broom)yield return Move(pan,home[pan].p,home[pan].r);
            yield return Move(tool,to.p,to.r,tool==tin?0:.125f);
            if(tool==nozzle){
                spraying=hose.enabled=false;
                coil.gameObject.SetActive(true);
            }
            if(tool==tin)tethered=true;
            carried=null;
        }

        IEnumerator Scrub(Transform spot)
        {
            bool sweeping=carried==broom;
            bool floor=PoleHeld;
            var p=spot.position;
            var right=Heading*Vector3.right;
            var forward=Heading*Vector3.forward;
            var rot=floor?Heading*Quaternion.Euler(-5,0,0):Heading;
            if(sweeping)yield return Move(pan,p+forward*.237f,Heading);
            float sweep=floor?.142f:.054f;
            if(floor)p.y+=.006f;
            yield return Move(carried,p-forward*sweep,rot);
            yield return Tween(floor?1.6f:1.2f,u=>{
                float a=-Mathf.Cos(u*Mathf.PI*(sweeping?5:4));
                carried.position=p+forward*(a*sweep)+right*((u-.5f)*sweep*1.3f);
                if(floor)carried.rotation=Heading*Quaternion.Euler(-6-3*a,0,0);
                spot.localScale=Vector3.one*(1-u);
            });
            spot.gameObject.SetActive(false);
            if(sweeping)sweepings.gameObject.SetActive(true);
            if(sweeping)yield return Move(pan,Grip-right*.326f,Heading);
            yield return Move(carried,Grip,HandAngle);
        }

        IEnumerator Wring()
        {
            var p=bucket.position;
            yield return Move(blue,p+new Vector3(0,.37f,-.063f),Quaternion.identity);
            yield return Move(blue,p+new Vector3(0,.139f,-.063f),Quaternion.identity,0,.32f);
            yield return Move(blue,p+new Vector3(0,.36f,.101f),Quaternion.identity,.083f);
            yield return Tween(.85f,u=>{
                float pinch=Mathf.Sin(Mathf.PI*u);
                roller.localPosition=new(0,0,.026f*pinch);
                blue.position=p+new Vector3(0,.36f+.116f*u-.025f*pinch,.104f);
            });
            yield return Move(blue,Grip,HandAngle);
        }

        IEnumerator EmptyPan()
        {
            yield return Move(pan,targets[fx.Basket].transform.position+Vector3.up*.21f,Quaternion.Euler(-65,-90,0));
            sweepings.gameObject.SetActive(false);
            yield return Move(pan,Grip-Heading*Vector3.right*.326f,Heading);
            yield return Flip();
        }
        IEnumerator Flip()
        {
            var rest=fx.Basket.localRotation;
            yield return Tween(1.04f,u=>fx.Basket.localRotation=rest*Quaternion.Euler(102*Mathf.Sin(u*Mathf.PI),0,0));
            waste.gameObject.SetActive(true);
        }
        IEnumerator PowerOff()
        {
            machine.Heating=false;
            yield return Tween(1.23f,u=>machine.MoveSpoon=u);
        }
        IEnumerator LiftChicken()
        {
            var p=hen.position;
            var r=Face;
            // Enter beside the bird, slide the wire basket under it, then lift vertically.
            var side=p+Vector3.back*.169f;
            yield return Move(spider,side+Vector3.up*.215f,r);
            var low=p-Vector3.up*.052f;
            yield return Move(spider,low+Vector3.back*.169f,r,0,.51f);
            yield return Tween(.59f,u=>{
                spider.position=low+Vector3.back*(.169f*(1-u));
                hen.position=p+Vector3.up*(.021f*Mathf.Sin(Mathf.PI*u));
            });
            var basePos=spider.position;
            yield return Tween(1.24f,u=>{
                spider.position=basePos+Vector3.up*(.248f*u);
                hen.position=spider.position+Vector3.up*.053f;
            });
            // Hold the mesh above the liquid briefly to drain the bird.
            yield return Tween(.38f,u=>spider.position=basePos+Vector3.up*(.248f+.004f*Mathf.Sin(u*Mathf.PI)));
            yield return Tween(.6f,u=>{
                spider.SetPositionAndRotation(Vector3.Lerp(basePos+Vector3.up*.248f,Grip,u),Quaternion.Slerp(r,HandAngle,u));
                hen.position=spider.position+Vector3.up*.053f;
            });
        }
        void TinOpening(float t)
        {
            var turn=Quaternion.Euler(0,0,-106*t);
            lidOfTin.localRotation=turn;
            lidOfTin.localPosition=Vector3.up*.068f+Vector3.right*.067f-turn*Vector3.right*.067f;
        }

        IEnumerator Tip(bool spices)
        {
            var above=targets[fx.Basket].transform.position+Vector3.up*.209f;
            var start=carried.position;
            var r=carried.rotation;
            yield return Tween(.66f,u=>{
                carried.SetPositionAndRotation(Vector3.Lerp(start,above,u)+Vector3.up*(.068f*Mathf.Sin(Mathf.PI*u)),
                    Quaternion.Slerp(r,Face,u));
                if(!spices)hen.position=carried.position+Vector3.up*.054f;
                else TinOpening(u);
            });
            var contents=spices?scraps:hen;
            if(spices)scraps.SetParent(Model,true);
            yield return Tween(.76f,u=>{
                carried.rotation=Face*Quaternion.Euler(107*u,0,0);
                float fall=Mathf.InverseLerp(.42f,1,u);
                contents.position=above+new Vector3(.052f*u,.054f-.241f*fall*fall,0);
            });
            if(spices)yield return Tween(.33f,u=>TinOpening(1-u));
            yield return Move(carried,Grip,HandAngle);
            var source=contents.position;
            var rest=fx.Basket.localRotation;
            yield return Tween(1.36f,u=>{
                float angle=121*Mathf.Sin(u*Mathf.PI);
                fx.Basket.localRotation=rest*Quaternion.Euler(angle,0,0);
                float forward=Mathf.SmoothStep(0,1,Mathf.Clamp01(u*1.88f));
                float fall=Mathf.InverseLerp(.46f,.75f,u);
                contents.position=source+new Vector3(.194f*forward,.241f*Mathf.Sin(forward*Mathf.PI)-fall*fall*.435f,0);
                contents.rotation=Quaternion.AngleAxis(angle,Vector3.back);
                if(u>.71f)contents.gameObject.SetActive(false);
            });
            waste.gameObject.SetActive(true);
        }
        IEnumerator Drain(bool rice)
        {
            var lever=rice?riceValve:machine.Valve;
            var q=lever.rotation;
            yield return Tween(.43f,u=>lever.rotation=Quaternion.AngleAxis(90*u,Vector3.right)*q);
            yield return Tween(2,u=>{
                if(rice)boiler.SetWaterProgressImmediate(1-u);
                else soup.localPosition=new(0,.79f-.075f*u,-.157f);
            });
            if(!rice)soup.gameObject.SetActive(false);
            yield return Tween(.43f,u=>lever.rotation=Quaternion.AngleAxis(90*(1-u),Vector3.right)*q);
        }

        void Feed()
        {
            hose.enabled=true;
            // Run the feed through the gap between the racks before turning into the aisle.
            var a=tap.position;
            var b=nozzle.position;
            var bend=new Vector3(-1.524f,Tile+.027f,2.127f);
            var aisle=new Vector3(-.715f,Tile+.018f,Mathf.Min(1.39f,b.z+.46f));
            for(int i=0;i<20;i++){
                float u=i/19f;
                Vector3 v;
                if(i<5)v=Vector3.Lerp(a,bend,i/5f);
                else if(i<14)v=Vector3.Lerp(bend,aisle,(i-5)/9f);
                else{
                    float end=(i-14)/5f;
                    v=Vector3.Lerp(aisle,b,end);
                    v.y=Mathf.Lerp(aisle.y,b.y,end*end);
                }
                float slack=Mathf.InverseLerp(.17f,1.02f,Vector3.Distance(a,b));
                hose.SetPosition(i,Vector3.Lerp(Vector3.Lerp(a,b,u),v,slack));
            }
        }
        IEnumerator Rinse(Transform patch)
        {
            var pos=patch.position;
            var grip=Grip;
            yield return Move(nozzle,grip,Quaternion.FromToRotation(Vector3.up,pos-grip),.025f,.32f);
            jet.enabled=runoff.enabled=true;
            yield return Tween(1.73f,u=>{
                var end=pos+new Vector3(.118f*Mathf.Sin(4*Mathf.PI*u),.009f,(u-.5f)*.331f);
                nozzle.rotation=Quaternion.FromToRotation(Vector3.up,end-grip);
                var start=nozzle.TransformPoint(0,.164f,0);
                for(int i=0;i<19;i++){
                    float f=i/18f;
                    jet.SetPosition(i,Vector3.Lerp(start,end,f)+Vector3.up*(.215f*f*(1-f)));
                }
                var drain=new Vector3(-.692f,Tile+.009f,end.z);
                for(int i=0;i<11;i++)runoff.SetPosition(i,Vector3.Lerp(end,drain,Mathf.Min(1,u*3)*i/10f));
                patch.localScale=Vector3.one*(1-.55f*Mathf.Sin(u*Mathf.PI));
                if(u>.49f)foreach(var r in patch.GetComponentsInChildren<Renderer>())r.sharedMaterial=fx.Finish(Damp);
            });
            jet.enabled=runoff.enabled=false;
            yield return Move(nozzle,Grip,HandAngle,.012f,.28f);
        }

        IEnumerator RollOut()
        {
            yield return Move(liquid,new(.473f,Tile,-.46f),Face,0);
            yield return Move(liquid,new(.473f,Tile,.19f),Face,0);
            yield return Move(cart,new(.478f,Tile,-.46f),Face,0);
        }
        IEnumerator Roll(int i)
        {
            var to=checkpoints[i].position;
            var dir=to-cart.position;
            var angle=Quaternion.LookRotation(Vector3.ProjectOnPlane(dir,Vector3.up));
            yield return Move(cart,cart.position,angle,0,.35f);
            yield return Move(cart,to,angle,0,dir.magnitude/1.31f);
        }
        IEnumerator Unload()
        {
            var start=cart.position;
            var rot=cart.rotation;
            yield return Tween(2.24f,u=>{
                float lift=Mathf.SmoothStep(0,1,Mathf.Min(u,1-u)*3.5f);
                float tip=Mathf.SmoothStep(0,1,Mathf.Clamp01((.22f-Mathf.Abs(.5f-u))*6));
                cart.SetPositionAndRotation(start+new Vector3(.219f*tip,.985f*lift,0),
                    Quaternion.AngleAxis(-112*tip,Vector3.forward)*rot);
                if(u>.47f)waste.gameObject.SetActive(false);
            });
        }
        IEnumerator RollHome()
        {
            yield return Move(cart,new(.478f,Tile,-.46f),Face,0,.82f);
            yield return Move(cart,home[cart].p,home[cart].r,0);
            yield return Move(liquid,new(.473f,Tile,-.46f),Face,0);
            yield return Move(liquid,home[liquid].p,home[liquid].r,0);
        }
    }
}
