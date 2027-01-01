using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    // Positions are in metres. The imported rig faces +Z with its origin at floor level.
    public sealed class DiningGuest
    {
        readonly TicketDesk desk;
        readonly Transform actor, model, rig, phone, noodles;
        readonly Dictionary<string,Transform> joints = new();
        readonly List<(Transform bone,Vector3 position,Quaternion rotation,Vector3 scale)> rest = new();
        readonly List<Vector3> path = new();
        Vector3 seat, forward, code;
        float stride;
        public string Message { get; private set; }
        public bool HeadingToCounter { get; private set; }
        float Delta => desk.flow.IsPaused ? 0 : Time.deltaTime;

        public DiningGuest(TicketDesk owner,Transform mobile,Transform strands,int slot=0)
        {
            desk = owner;
            phone = mobile;
            noodles = strands;
            actor = new GameObject("Dining guest").transform;
            model = Object.Instantiate(Resources.Load<GameObject>("Studio/Visitor"),actor).transform;
            if(slot!=0)
            {
                var block=new MaterialPropertyBlock();
                Color coat=slot==1?new Color32(167,97,67,255):new Color32(75,87,125,255);
                block.SetVector("_CoatColor",coat.linear);
                model.GetComponent<SkinnedMeshRenderer>().SetPropertyBlock(block);
            }
            foreach (var t in model.GetComponentsInChildren<Transform>())
            {
                joints[t.name] = t;
                rest.Add((t,t.localPosition,t.localRotation,t.localScale));
            }
            // 09 桌的活动凳原先贴着桌边。把凳面和碰撞体作为整体移出。
            foreach (var pad in Object.FindObjectsByType<Renderer>())
            {
                if (pad.name != "SeatPad_V051" || !pad.transform.parent) continue;
                var stool = pad.transform.parent;
                if (Vector3.Distance(stool.position,new Vector3(.76f,.05f,-7.91f))<.04f)
                    stool.position = new Vector3(.91f,stool.position.y,stool.position.z);
            }
            rig = joints["Root"];
            Reset();
        }

        public void Dispose() { if(actor) Object.Destroy(actor.gameObject); }

        public void Reset()
        {
            actor.gameObject.SetActive(false);
            phone.gameObject.SetActive(false);
            noodles.gameObject.SetActive(false);
            HeadingToCounter = false;
            stride = 0;
            Message = "";
        }

        void Restore()
        {
            foreach (var b in rest)
            {
                b.bone.SetLocalPositionAndRotation(b.position,b.rotation);
                b.bone.localScale = b.scale;
            }
        }

        public IEnumerator ApproachCounter()
        {
            HeadingToCounter = true;
            Message = "顾客起身前往吧台";
            yield return Sit(true);
            yield return WalkTo(path[path.Count-2]);
            if (forward == Vector3.left)
                yield return WalkTo(new Vector3(2.24f,0,-7.63f));
            yield return WalkTo(new Vector3(2.22f,0,-2.97f));
            var start = actor.rotation;
            for (float t=0;t<1;t+=Delta*3)
            {
                actor.rotation = Quaternion.Slerp(start,Quaternion.LookRotation(new Vector3(-1,0,.65f)),t);
                Pose(0,0,0);
                yield return null;
            }
            Message = "顾客在吧台等候点单";
        }

        public IEnumerator Enter(Vector3 table,int number,bool scan,bool fromCounter=false)
        {
            HeadingToCounter = false;
            if (!fromCounter) Reset();
            Restore();
            code = table;
            forward = number == 7 || number == 8 ? Vector3.forward : Vector3.right;
            seat = new Vector3(table.x,0,table.z) - forward * (forward == Vector3.forward ? .52f : .51f);
            path.Clear();
            path.Add(new Vector3(1.25f,0,-8.95f));
            path.Add(new Vector3(1.25f,0,-8.12f));
            if (number == 9)
            {
                forward = Vector3.left;
                seat = new Vector3(.91f,0,-7.91f);
                path.Add(new Vector3(1.26f,0,-7.54f));
            }
            else
            {
                path.Add(new Vector3(2.24f,0,-7.63f));
                path.Add(new Vector3(2.24f,0,seat.z+(number == 7 || number == 8 ? -.4f : .4f)));
            }
            // Approach the side of the stool before bending. Walking through its centre clips both shins.
            path.Add(seat + (forward==Vector3.forward ? Vector3.left : Vector3.forward)*.38f);
            if (forward==Vector3.right) path[path.Count-1] -= forward*.01f;
            if (!fromCounter)
                actor.SetPositionAndRotation(path[0],Quaternion.identity);
            else if (number == 9)
                yield return WalkTo(new Vector3(2.24f,0,-7.63f));
            actor.gameObject.SetActive(true);
            Message = fromCounter ? $"顾客返回 {number:00} 桌" : $"顾客进店，寻找 {number:00} 桌";
            int first = fromCounter ? (number == 9 ? 2 : 3) : 1;
            for (int i=first;i<path.Count;i++) yield return WalkTo(path[i]);
            Message = $"顾客在 {number:00} 桌入座";
            yield return Sit(false);
            if (scan)
            {
                Message = $"顾客正在扫描 {number:00} 桌桌码";
                phone.localScale = Vector3.zero;
                phone.gameObject.SetActive(true);
                for (float t=0;t<2.4f;t+=Delta)
                {
                    float raise = Mathf.SmoothStep(0,1,Mathf.Min(t,2.4f-t)*2);
                    phone.localScale = Vector3.one*Mathf.Clamp01(raise*4);
                    Pose(1,raise,0);
                    yield return null;
                }
                phone.gameObject.SetActive(false);
            }
            Pose(1,0,0);
        }

        IEnumerator WalkTo(Vector3 point)
        {
            while (Vector3.Distance(actor.position,point)>.005f)
            {
                float dt = Delta;
                if (dt>0)
                {
                    var direction = (point-actor.position).normalized;
                    actor.rotation = Quaternion.RotateTowards(actor.rotation,Quaternion.LookRotation(direction),410*dt);
                    float distance = Mathf.Min(dt*1.18f,Vector3.Distance(actor.position,point));
                    actor.position += direction*distance;
                    stride += distance/1.18f;
                    WalkPose(stride*2*Mathf.PI);
                }
                yield return null;
            }
        }

        void WalkPose(float phase)
        {
            Restore();
            float swing=Mathf.Sin(phase);
            rig.localPosition+=new Vector3(.014f*swing,.039f-.028f*swing*swing,0);
            joints["Spine"].localRotation=Quaternion.Euler(3,-6*swing,0);
            foreach(var side in Sides)
            {
                float sign=side=="Right"?1:-1;
                float step=sign*swing;
                float lift=Mathf.Max(0,sign*Mathf.Cos(phase));
                var foot=joints[side+"Foot"];
                var target=actor.TransformPoint(new Vector3(sign*.093f,.135f+.074f*lift,.26f*step));
                var thigh=joints[side+"UpLeg"];
                var delta=target-thigh.position;
                Vector3 knee=.5f*delta+Vector3.ProjectOnPlane(actor.forward,delta).normalized*
                    Mathf.Sqrt(Mathf.Max(0,.397f*.397f-.25f*delta.sqrMagnitude));
                Aim(side+"UpLeg",side+"Leg",knee);
                Aim(side+"Leg",side+"Foot",target-joints[side+"Leg"].position);
                foot.SetPositionAndRotation(target,actor.rotation*Quaternion.Euler(13*lift,0,0));
                joints[side+"Arm"].localRotation=Quaternion.Euler(18*step,0,sign*5);
                joints[side+"ForeArm"].localRotation=Quaternion.Euler(-11,0,0);
            }
        }

        IEnumerator Sit(bool rising)
        {
            var start = path[path.Count-1];
            var outside = rising ? Quaternion.LookRotation(path[path.Count-2]-start) : actor.rotation;
            for (float t=0;t<1;t+=Delta/1.25f)
            {
                SeatPose(rising ? 1-t : t,outside);
                yield return null;
            }
            SeatPose(rising ? 0 : 1,outside);
        }

        void SeatPose(float u,Quaternion outside)
        {
            float slide = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.5f,1,u));
            actor.position = Vector3.Lerp(path[path.Count-1],seat,slide);
            actor.rotation = Quaternion.Slerp(outside,Quaternion.LookRotation(forward),Mathf.SmoothStep(0,1,u*2.3f));
            Pose(Mathf.SmoothStep(0,1,Mathf.InverseLerp(.16f,.77f,u)),0,0);
        }

        void Aim(string bone,string child,Vector3 direction)
        {
            var joint = joints[bone];
            joint.rotation = Quaternion.FromToRotation(joints[child].position-joint.position,direction)*joint.rotation;
        }

        void Arm(string side,Vector3 target,float sign)
        {
            var shoulder = joints[side+"Arm"];
            var elbow = joints[side+"ForeArm"];
            var wrist = joints[side+"Hand"];
            var delta = target-shoulder.position;
            float a = Vector3.Distance(shoulder.position,elbow.position);
            float b = Vector3.Distance(elbow.position,wrist.position);
            float length = Mathf.Clamp(delta.magnitude,.06f,a+b);
            float along = (a*a-b*b+length*length)/(2*length);
            var bend = Vector3.ProjectOnPlane(Vector3.down+actor.right*sign*.48f,delta).normalized;
            var arm = delta.normalized*along + bend*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            Aim(side+"Arm",side+"ForeArm",arm);
            Aim(side+"ForeArm",side+"Hand",target-elbow.position);
            Aim(side+"Hand",side+"HandIndex1",actor.forward*.85f+actor.right*sign*-.4f);
        }

        void Pose(float sit,float scan,float bite)
        {
            Restore();
            // Hip and knee flex together. Keep the ankle planted as the diner settles on the seat.
            var f=actor.forward;
            float reach=.352f*sit;
            float drop=Mathf.Sqrt(.397f*.397f-reach*reach);
            // Heel on the tile, toe over the low table base.
            float shin=.132f*sit;
            float heel=.0134f*sit;
            float pelvis=.135f+heel+drop+Mathf.Sqrt(.397f*.397f-shin*shin);
            rig.localPosition=Vector3.up*pelvis;
            foreach(var side in Sides)
            {
                Aim(side+"UpLeg",side+"Leg",f*reach-Vector3.up*drop);
                Aim(side+"Leg",side+"Foot",-f*shin-Vector3.up*Mathf.Sqrt(.397f*.397f-shin*shin));
                joints[side+"Foot"].rotation=actor.rotation*Quaternion.Euler(-11*sit,0,0);
            }
            float lean = sit*(5+scan*4+bite*12);
            joints["Spine"].Rotate(actor.right,lean,Space.World);
            joints["Head"].Rotate(actor.right,13*sit+scan*11+bite*7,Space.World);
            var left = actor.TransformPoint(new Vector3(-.18f,.873f,.265f));
            var right = actor.TransformPoint(new Vector3(.184f,.878f,.245f));
            right = Vector3.Lerp(right,actor.TransformPoint(new Vector3(.132f,1.096f,.296f)),scan);
            right = Vector3.Lerp(right,actor.TransformPoint(new Vector3(.18f,1.13f,.29f)),bite);
            float reachTable=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.28f,1,sit));
            // Lift hands clear of the edge before turning toward the aisle.
            float turning=1-Mathf.Clamp01(Vector3.Dot(forward,f));
            Vector3 arc=Vector3.up*(.095f*Mathf.Sin(Mathf.PI*sit)+.162f*Mathf.SmoothStep(0,1,turning*7));
            Arm("Left",Vector3.Lerp(actor.TransformPoint(new Vector3(-.226f,.887f,.018f)),left,reachTable)+arc,-1);
            Arm("Right",Vector3.Lerp(actor.TransformPoint(new Vector3(.226f,.887f,.018f)),right,reachTable)+arc,1);
            // Roll the left palm toward the table. Soften the fingertips at rest.
            var leftPalm=Quaternion.LookRotation(actor.right, -f);
            joints["LeftHand"].rotation=Quaternion.Slerp(joints["LeftHand"].rotation,
                Quaternion.AngleAxis(20,Vector3.up)*leftPalm,sit);
            joints["LeftHandIndex1"].localRotation=Quaternion.Euler(0,0,12*sit);
            if(sit<1)
                foreach(string side in Sides)
                    Aim(side+"Hand",side+"HandIndex1",Vector3.Slerp(Vector3.down,actor.forward*.85f+actor.right*(side=="Left"?.4f:-.4f),Mathf.SmoothStep(0,1,sit)));
            if (phone.gameObject.activeSelf)
            {
                var wrist = joints["RightHand"];
                phone.rotation=Quaternion.LookRotation(code-wrist.position,Vector3.up);
                wrist.rotation=Quaternion.LookRotation(phone.right,-phone.up);
                phone.position=wrist.position+phone.up*.118f-phone.forward*.038f-phone.right*.012f;
                Aim("RightHandThumb1","RightHandThumb2",phone.right*.9f+phone.up*.4f-phone.forward*.17f);
            }
        }
        static readonly string[] Sides = { "Left","Right" };

        public void Wait(float time)
        {
            Pose(1,0,.05f+.05f*Mathf.Sin(time*2));
        }

        public void Eat(float time,Transform sticks,Vector3 bowl)
        {
            float phase = time%2/2;
            float lift = Mathf.SmoothStep(0,1,Mathf.Clamp01(Mathf.Min((phase-.12f)*2.5f,(1-phase)*3)));
            Pose(1,0,lift);
            Vector3 mouth = joints["Head"].TransformPoint(new Vector3(0,-.021f,.108f));
            Vector3 dip = bowl + Vector3.up*.068f + actor.right*.034f;
            Vector3 tip = Vector3.Lerp(dip,mouth,lift) + Vector3.up*(.038f*Mathf.Sin(lift*Mathf.PI));
            var axis = (actor.right*.87f + forward*Mathf.Lerp(-.4f,.66f,lift) + Vector3.up*Mathf.Lerp(1.08f,-.53f,lift)).normalized;
            // Hold the pair between the pads, just outside the palm. Bend around the shared grip.
            var grip = tip + axis*.153f;
            var across=Vector3.ProjectOnPlane(forward-actor.right*.5f,axis).normalized;
            var dorsal=Vector3.Cross(axis,across).normalized;
            var hand=joints["RightHand"];
            Arm("Right",grip-across*.085f+dorsal*.029f,1);
            hand.rotation=Quaternion.LookRotation(axis,-across);
            joints["RightHandIndex1"].localRotation=Quaternion.Euler(0,0,-24);
            joints["RightHandIndex2"].localRotation=Quaternion.Euler(0,0,-41);
            Aim("RightHandThumb1","RightHandThumb2",grip+axis*.023f-joints["RightHandThumb1"].position);
            sticks.SetPositionAndRotation(tip+axis*.115f,Quaternion.LookRotation(Vector3.Cross(axis,actor.right),axis));
            float opening = Mathf.SmoothStep(0,1,1-lift);
            sticks.GetChild(1).localRotation = Quaternion.Euler(0,0,3*opening);
            noodles.gameObject.SetActive(lift>.04f && lift<.96f && phase<.54f);
            noodles.position = tip;
            noodles.localScale = new Vector3(1,Mathf.Sin(lift*Mathf.PI),1);
        }

        public IEnumerator Leave()
        {
            noodles.gameObject.SetActive(false);
            Message = "顾客用餐完毕，正在离店";
            yield return Sit(true);
            for (int i=path.Count-2;i>=0;i--) yield return WalkTo(path[i]);
            Reset();
        }
    }
}
