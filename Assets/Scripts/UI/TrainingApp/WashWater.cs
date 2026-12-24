using UnityEngine;
using UnityEngine.Rendering;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    // Reuse ribbons, droplets and foam throughout a shift.
    internal sealed class WashWater
    {
        public static readonly Color Aqua = new(.53f,.84f,.94f,.59f);
        readonly Transform sink;
        readonly LineRenderer tap, pour, glint, drain;
        readonly Transform foam;
        readonly Transform[] spray = new Transform[14];
        int side;
        float strength;
        public float Contact;

        public WashWater(WashFixtures fx)
        {
            sink=fx.Sink;
            tap=Ribbon("Tap stream",Aqua);
            glint=Ribbon("Water glint",new Color(.94f,.99f,1,.86f));
            pour=Ribbon("Bowl stream",Aqua);
            drain=Ribbon("Filtered liquid",Aqua);
            foam=WashFixtures.Root(null,"Soap suds",Vector3.zero);
            for(int i=0;i<42;i++)
            {
                var a=i*2.4f;
                float r=.068f*Mathf.Sqrt((i+1)/42f);
                fx.Part(foam,"Foam",new(r*Mathf.Cos(a),.004f*Mathf.Sin(i),r*Mathf.Sin(a)),
                    Vector3.one*(.012f+.013f*(i%4)/3),new(.89f,.95f,.99f),PrimitiveType.Sphere);
            }
            for(int i=0;i<spray.Length;i++)
                spray[i]=fx.Part(null,"Splash",Vector3.zero,new(.003f,.005f,.003f),new(.79f,.93f,.99f),PrimitiveType.Sphere);
        }

        static LineRenderer Ribbon(string name,Color color)
        {
            var line=new GameObject(name).AddComponent<LineRenderer>();
            var mat=new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color=color,renderQueue=3000 };
            mat.SetFloat("_Surface",1);
            mat.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite",0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            line.sharedMaterial=mat;
            line.positionCount=14;
            line.numCapVertices=3;
            line.shadowCastingMode=ShadowCastingMode.Off;
            return line;
        }

        public void Reset()
        {
            StopPour();
            Flow(0,0);
            foam.SetParent(null,false);
            foam.gameObject.SetActive(false);
            Contact=0;
        }

        public void Suds(Transform on,bool visible)
        {
            foam.gameObject.SetActive(visible);
            foam.SetParent(on,false);
            foam.localPosition=Vector3.up*.053f;
            foam.localScale=Vector3.one;
        }

        public void Fade(float amount) => foam.localScale=Vector3.one*(1-amount);

        public void Flow(int index,float amount)
        {
            strength=amount;
            side=index;
            tap.enabled=glint.enabled=amount>.01f;
            foreach(var drop in spray) drop.gameObject.SetActive(amount>.2f);
        }

        static void Stream(LineRenderer line,Vector3 from,Vector3 to,float width)
        {
            line.enabled=width>.0002f;
            if (!line.enabled) return;
            line.startWidth=width;
            line.endWidth=width*.64f;
            for(int i=0;i<line.positionCount;i++)
            {
                float f=i/(line.positionCount-1f);
                var p=Vector3.Lerp(from,to,f);
                p.y=Mathf.Lerp(from.y,to.y,f*(.18f+.82f*f));
                line.SetPosition(i,p);
            }
        }

        public void Pour(Vector3 edge,Vector3 landing,Color color,float width)
        {
            pour.sharedMaterial.color=color;
            Stream(pour,edge,landing,width);
            if (color!=Aqua)
            {
                drain.sharedMaterial.color=color;
                Stream(drain,sink.TransformPoint(.601f,.558f,-.128f),sink.TransformPoint(.601f,.39f,-.128f),width*.57f);
            }
        }

        public void StopPour() => pour.enabled=drain.enabled=false;

        public void Update(float time)
        {
            if (strength<=.01f) return;
            var start=sink.TransformPoint(side==0?0:-.6f,1.044f,.019f);
            var end=start;
            end.y=Mathf.Lerp(start.y,Contact>0?Contact:sink.position.y+.54f,Mathf.Min(strength*2,1));
            end+=sink.right*(.0012f*Mathf.Sin(time*28));
            Stream(tap,start,end,.017f*strength);
            Stream(glint,start-sink.forward*.007f,end-sink.forward*.005f,.003f*strength);
            for(int i=0;i<spray.Length;i++)
            {
                float f=Mathf.Repeat(time*(3+i%3)+i*.618f,1);
                var dir=new Vector3(Mathf.Cos(i*2.4f),0,Mathf.Sin(i*2.4f));
                spray[i].position=end+dir*(.063f*f)+Vector3.up*(f*(1-f)*(.13f+.025f*(i%4)));
            }
        }

        public void Dispose()
        {
            foreach (var r in new[]{tap,glint,pour,drain}) if (r) Object.Destroy(r.sharedMaterial);
        }
    }
}
