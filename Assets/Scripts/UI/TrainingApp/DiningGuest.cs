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
        readonly AnimationClip walk;
        readonly Dictionary<string,Transform> joints = new();
        readonly List<(Transform bone,Vector3 position,Quaternion rotation,Vector3 scale)> rest = new();
        readonly List<Vector3> path = new();
        readonly Material skin;
        Vector3 seat, forward, code;
        float stride;
        public string Message { get; private set; }
        float Delta => desk.flow.IsPaused ? 0 : Time.deltaTime;

        public DiningGuest(TicketDesk owner,Transform mobile,Transform strands)
        {
            desk = owner;
            phone = mobile;
            noodles = strands;
            actor = new GameObject("Dining guest").transform;
            model = Object.Instantiate(Resources.Load<GameObject>("Guest/character-medium"),actor).transform;
            model.localScale = Vector3.one*.465f;
            foreach (var t in model.GetComponentsInChildren<Transform>())
            {
                joints[t.name] = t;
                rest.Add((t,t.localPosition,t.localRotation,t.localScale));
            }
            rig = joints["Root"];
            foreach (var clip in Resources.LoadAll<AnimationClip>("Guest/walk"))
                if (clip.name.EndsWith("Walk")) walk = clip;
            skin = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            skin.mainTexture = Resources.Load<Texture2D>("Guest/skater-masculine");
            skin.SetFloat("_Smoothness",.18f);
            var renderer = model.GetComponentInChildren<SkinnedMeshRenderer>();
            renderer.sharedMaterial = skin;
            renderer.updateWhenOffscreen = true;
            Reset();
        }

        public void Dispose() => Object.Destroy(skin);

        public void Reset()
        {
            actor.gameObject.SetActive(false);
            phone.gameObject.SetActive(false);
            noodles.gameObject.SetActive(false);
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

        public IEnumerator Enter(Vector3 table,int number,bool scan)
        {
            Reset();
            Restore();
            code = table;
            forward = number == 7 || number == 8 ? Vector3.forward : Vector3.right;
            seat = new Vector3(table.x,0,table.z) - forward * (number == 9 ? .38f : .52f);
            path.Clear();
            path.Add(new Vector3(1.25f,0,-8.95f));
            path.Add(new Vector3(1.25f,0,-8.12f));
            if (number == 9)
            {
                forward = Vector3.left;
                seat = new Vector3(.77f,0,-7.91f);
                path.Add(new Vector3(1.26f,0,-7.54f));
            }
            else
            {
                path.Add(new Vector3(2.14f,0,-7.63f));
                path.Add(new Vector3(2.14f,0,seat.z+(number == 7 || number == 8 ? -.4f : .4f)));
            }
            path.Add(seat + (number == 7 || number == 8 ? Vector3.back : Vector3.forward)*.4f);
            actor.position = path[0];
            actor.rotation = Quaternion.identity;
            actor.gameObject.SetActive(true);
            Message = $"顾客进店，寻找 {number:00} 桌";
            for (int i=1;i<path.Count;i++) yield return WalkTo(path[i]);
            Message = $"顾客在 {number:00} 桌入座";
            yield return Sit(false);
            if (scan)
            {
                Message = $"顾客正在扫描 {number:00} 桌桌码";
                phone.gameObject.SetActive(true);
                for (float t=0;t<2.4f;t+=Delta)
                {
                    Pose(1,Mathf.Clamp01(Mathf.Min(t,2.4f-t)*2),0);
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
                    var origin = rig.localPosition;
                    var rotation = rig.localRotation;
                    walk.SampleAnimation(rig.gameObject,stride%walk.length);
                    rig.SetLocalPositionAndRotation(origin,rotation);
                }
                yield return null;
            }
        }

        IEnumerator Sit(bool rising)
        {
            var start = path[path.Count-1];
            var facing = Quaternion.LookRotation(forward);
            var outside = rising ? Quaternion.LookRotation(path[path.Count-2]-start) : actor.rotation;
            for (float t=0;t<1;t+=Delta/1.25f)
            {
                float u = rising ? 1-t : t;
                actor.position = Vector3.Lerp(start,seat,Mathf.SmoothStep(0,1,u*1.45f));
                actor.rotation = Quaternion.Slerp(outside,facing,Mathf.Clamp01(u*2.3f));
                Pose(Mathf.SmoothStep(0,1,Mathf.InverseLerp(.28f,1,u)),0,0);
                yield return null;
            }
            actor.position = rising ? start : seat;
            actor.rotation = rising ? outside : facing;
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
            model.localPosition = Vector3.up*(.038f-.014f*sit);
            var f = actor.forward;
            foreach (var side in Sides)
            {
                Aim(side+"UpLeg",side+"Leg",Vector3.Lerp(Vector3.down,f-Vector3.up*.32f,sit));
                Aim(side+"Leg",side+"Foot",Vector3.down);
                var foot = joints[side+"Foot"];
                foot.position = Vector3.Lerp(foot.position,new Vector3(foot.position.x,.098f,foot.position.z),sit);
                Aim(side+"Foot",side+"Toes",f-Vector3.up*.55f);
            }
            float lean = sit*(7+scan*5+bite*12);
            joints["Spine"].Rotate(actor.right,lean,Space.World);
            joints["Head"].Rotate(actor.right,9*sit+scan*17+bite*9,Space.World);
            var left = actor.TransformPoint(new Vector3(-.19f,.86f,.26f));
            var right = actor.TransformPoint(new Vector3(.18f,.86f,.25f));
            right = Vector3.Lerp(right,actor.TransformPoint(new Vector3(.09f,1.08f,.34f)),scan);
            right = Vector3.Lerp(right,actor.TransformPoint(new Vector3(.18f,1.13f,.29f)),bite);
            Arm("Left",Vector3.Lerp(actor.TransformPoint(new Vector3(-.23f,.68f,.06f)),left,sit),-1);
            Arm("Right",Vector3.Lerp(actor.TransformPoint(new Vector3(.23f,.68f,.06f)),right,sit),1);
            if (phone.gameObject.activeSelf)
            {
                phone.position = joints["RightHand"].position + f*.066f;
                phone.rotation = Quaternion.LookRotation(code-phone.position);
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
            Vector3 mouth = joints["Head"].position + forward*.174f - Vector3.up*.052f;
            Vector3 tip = Vector3.Lerp(bowl+Vector3.up*.064f,mouth,lift);
            Vector3 grip = joints["RightHand"].position + forward*.04f;
            sticks.SetPositionAndRotation(tip+(grip-tip).normalized*.115f,Quaternion.FromToRotation(Vector3.up,grip-tip));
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
