using System.Collections;
using UnityEngine;

namespace RestaurantVirtualTraining.Training.BrothPreparation
{
    // 汤锅、汤面和食材各自独立，锅倾斜时汤面保持水平。
    public sealed class SoupTransfer : MonoBehaviour
    {
        public Transform pan, surface, bowlSurface, ladle, spoonLiquid;
        public Transform[] toppings;
        public Material ribbon;
        public bool Pouring { get; private set; }
        public bool Finished { get; private set; }

        Vector3 home, spoonSize, spoonCenter;
        Vector3[] offsets, sizes;
        Quaternion rest;
        Renderer potRenderer, bowlRenderer;
        MaterialPropertyBlock props;
        LineRenderer stream;
        Color tint;
        float heat;
        const float Level = .071f;
        const float Rim = .098f;
        static readonly Vector3 Lip = new Vector3(0, Rim, .093f);

        // 每个横截面取锅壁内侧两点，拼出倾斜圆筒与水平面相交的湿润区域。
        const int Sections = 40;
        readonly Vector3[] wet = new Vector3[2*(Sections+1)];
        MeshFilter filter;
        Mesh upright, tiltedSurface;

        void PrepareSurface()
        {
            filter=surface.GetComponent<MeshFilter>();
            upright=filter.sharedMesh;
            tiltedSurface=new Mesh { name="Liquid cross section" };
            tiltedSurface.MarkDynamic();
            int[] indices=new int[Sections*6];
            for(int i=0;i<Sections;i++)
            {
                int a=2*i, k=6*i;
                indices[k]=a; indices[k+1]=a+2; indices[k+2]=a+1;
                indices[k+3]=a+1; indices[k+4]=a+2; indices[k+5]=a+3;
            }
            tiltedSurface.vertices=wet;
            tiltedSurface.triangles=indices;
        }

        void OnDestroy()
        {
            if(tiltedSurface) Destroy(tiltedSurface);
        }

        void LevelDuringTilt(Vector3 lip,float angle,float fill)
        {
            const float radius=.091f;
            float rad=Mathf.Min(angle,89)*Mathf.Deg2Rad;
            float sin=Mathf.Sin(rad), cos=Mathf.Cos(rad);
            float y=Mathf.Min(pan.position.y+Level,lip.y-.001f);
            float depth=y-pan.position.y;
            float low=Mathf.Max(-radius,(.006f*cos-depth)/Mathf.Max(.001f,sin));
            float high=Mathf.Min(radius,(Rim*cos-depth)/Mathf.Max(.001f,sin));
            if (angle>=89 || low>=high || fill>=.99f)
            {
                surface.gameObject.SetActive(false);
                return;
            }
            surface.position=new Vector3(pan.position.x,y,pan.position.z);
            surface.localScale=Vector3.one;
            surface.rotation=Quaternion.identity;
            for(int i=0;i<=Sections;i++)
            {
                float z=Mathf.Lerp(low,high,i/(float)Sections);
                float width=Mathf.Sqrt(Mathf.Max(0,radius*radius-z*z));
                float offset=(z+depth*sin)/cos;
                wet[2*i]=new Vector3(-width,0,offset);
                wet[2*i+1]=new Vector3(width,0,offset);
            }
            tiltedSurface.vertices=wet;
            tiltedSurface.RecalculateBounds();
            filter.sharedMesh=tiltedSurface;
        }

        void Awake()
        {
            PrepareSurface();
            home = pan.position;
            rest = pan.rotation;
            spoonSize = spoonLiquid.localScale;
            spoonCenter = spoonLiquid.localPosition;
            potRenderer = surface.GetComponent<Renderer>();
            bowlRenderer = bowlSurface.GetComponent<Renderer>();
            offsets = new Vector3[toppings.Length];
            sizes = new Vector3[toppings.Length];
            for (int i=0;i<toppings.Length;i++)
            {
                offsets[i]=toppings[i].position-home;
                sizes[i]=toppings[i].localScale;
            }
            props = new MaterialPropertyBlock();
            stream = new GameObject("Soup stream").AddComponent<LineRenderer>();
            stream.transform.SetParent(transform,false);
            stream.useWorldSpace=true;
            stream.positionCount=16;
            stream.numCapVertices=4;
            stream.sharedMaterial=ribbon;
            stream.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            Clear();
        }

        public void Clear()
        {
            if (!stream) return;
            stream.enabled=false;
            filter.sharedMesh=upright;
            pan.SetPositionAndRotation(home,rest);
            surface.gameObject.SetActive(false);
            bowlSurface.gameObject.SetActive(false);
            spoonLiquid.localScale=spoonSize;
            spoonLiquid.localPosition=spoonCenter;
            Pouring=Finished=false;
            heat=.1f;
            for(int i=0;i<toppings.Length;i++)
            {
                toppings[i].position=home+offsets[i];
                toppings[i].localScale=sizes[i];
            }
        }

        void Shade(Renderer target,float impact)
        {
            props.SetColor("_BaseColor",tint);
            props.SetFloat("_Impact",impact);
            props.SetFloat("_Heat",heat);
            target.SetPropertyBlock(props);
        }

        public void Fill(Color color,float fraction,float boiling=0)
        {
            if (!stream || Pouring || Finished) return;
            tint=color;
            tint.a=Mathf.Lerp(.58f,.76f,boiling);
            heat=boiling;
            surface.gameObject.SetActive(fraction>0);
            surface.position=home+Vector3.up*Mathf.Lerp(.009f,Level,fraction);
            surface.localScale=new Vector3(.181f,.001f,.181f);
            Shade(potRenderer, fraction<1 ? 1 : 0);
        }

        void Jet(Vector3 start,Vector3 end,float width)
        {
            stream.enabled=width>.0004f;
            stream.startColor=stream.endColor=new Color(tint.r,tint.g,tint.b,.92f);
            stream.startWidth=width;
            stream.endWidth=width*(.66f+.062f*Mathf.Sin(Time.time*18));
            for(int j=0;j<stream.positionCount;j++)
            {
                float u=j/(float)(stream.positionCount-1);
                Vector3 point=Vector3.Lerp(start,end,u);
                point.y=Mathf.Lerp(start.y,end.y,u*u);
                point.x+=Mathf.Sin(14*u-Time.time*16)*.0013f*u;
                stream.SetPosition(j,point);
            }
        }

        public IEnumerator LadlePour(Transform pose,Color stock)
        {
            for(float t=0;t<1;t+=Time.deltaTime/1.28f)
            {
                float tilt=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.84f));
                ladle.rotation=Quaternion.AngleAxis(tilt*86,Vector3.right)*pose.rotation;
                float fill=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.18f,.96f,t));
                // 低边贴着勺口，液面从靠柄的一侧退去。
                float remain=1-fill;
                spoonLiquid.localScale=Vector3.Scale(spoonSize,new Vector3(Mathf.Sqrt(remain),remain,remain));
                spoonLiquid.localPosition=Vector3.Lerp(spoonCenter,Vector3.forward*.049f,fill);
                Fill(stock,fill);
                if(t>.18f)
                {
                    Vector3 lip=ladle.TransformPoint(new Vector3(0,-.004f,.046f));
                    Jet(lip,surface.position,.016f*Mathf.Clamp01(Mathf.Min((t-.18f)*9,(.97f-t)*8)));
                }
                yield return null;
            }
            stream.enabled=false;
            spoonLiquid.gameObject.SetActive(false);
            spoonLiquid.localScale=spoonSize;
            spoonLiquid.localPosition=spoonCenter;
            Fill(stock,1);
        }

        void LateUpdate()
        {
            if (!stream || Pouring || Finished || !surface.gameObject.activeSelf) return;
            for(int i=0;i<toppings.Length;i++)
                if(toppings[i].gameObject.activeSelf)
                    toppings[i].position=home+offsets[i]+Vector3.up*(.0018f*Mathf.Sin(Time.time*(1.8f+heat)+i*2));
        }

        public IEnumerator PourBowl(Vector3 bowl)
        {
            Pouring=true;
            Vector3 above=bowl+new Vector3(-.076f,.244f,-.162f);
            Vector3 outlet=bowl+new Vector3(-.049f,.208f,-.076f);
            yield return Carry(home,above);
            for(float t=0;t<1;t+=Time.deltaTime/2.16f)
            {
                float fill=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.18f,.79f,t));
                float tilt=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.96f));
                var rotation=Quaternion.AngleAxis(tilt*101,Vector3.right);
                pan.rotation=rotation*rest;
                pan.position=Vector3.Lerp(above,outlet-rotation*Lip,Mathf.SmoothStep(0,1,t/.33f));
                var lip=pan.position+rotation*Lip;
                LevelDuringTilt(lip,tilt*101,fill);
                bowlSurface.gameObject.SetActive(fill>0);
                bowlSurface.position=bowl+Vector3.up*Mathf.Lerp(.028f,.058f,fill);
                float diameter=Mathf.Lerp(.118f,.154f,fill);
                bowlSurface.localScale=new Vector3(diameter,.001f,diameter);
                Shade(bowlRenderer,1-fill);
                Jet(lip,bowlSurface.position,.026f*Mathf.Clamp01(Mathf.Min((t-.18f)*10,(.79f-t)*9)));
                for(int i=0;i<toppings.Length;i++)
                {
                    var item=toppings[i];
                    if (!item.gameObject.activeSelf) continue;
                    float slide=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.15f+.056f*i,.39f+i*.061f,t));
                    float fall=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.39f+i*.061f,.61f+i*.061f,t));
                    var origin=pan.position+rotation*offsets[i];
                    var final=bowlSurface.position+(offsets[i]-Vector3.up*Level)*.76f;
                    var dropping = Vector3.Lerp(Vector3.Lerp(origin,lip,slide),final,fall);
                    dropping.y += .108f*fall*(1-fall);
                    item.position=dropping;
                    item.localScale=sizes[i]*Mathf.Lerp(1,.76f,slide);
                }
                yield return null;
            }
            stream.enabled=false;
            Shade(bowlRenderer,0);
            Vector3 from=pan.position;
            Quaternion tilted=pan.rotation;
            for(float t=0;t<1;t+=Time.deltaTime/.55f)
            {
                float u=Mathf.SmoothStep(0,1,t);
                pan.SetPositionAndRotation(Vector3.Lerp(from,above,u),Quaternion.Slerp(tilted,rest,u));
                yield return null;
            }
            pan.rotation=rest;
            yield return Carry(above,home);
            Pouring=false;
            Finished=true;
        }

        IEnumerator Carry(Vector3 a,Vector3 b)
        {
            for(float t=0;t<1;t+=Time.deltaTime/1.16f)
            {
                float u=Mathf.SmoothStep(0,1,t);
                pan.position=Vector3.Lerp(a,b,u)+new Vector3(-.176f,.16f,0)*Mathf.Sin(u*Mathf.PI);
                if(!bowlSurface.gameObject.activeSelf)
                {
                    surface.position=pan.position+Vector3.up*Level;
                    for(int i=0;i<toppings.Length;i++) toppings[i].position=pan.position+offsets[i];
                }
                yield return null;
            }
            pan.position=b;
        }
    }
}
