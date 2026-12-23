using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    public sealed class GuideMarker : MaskableGraphic
    {
        TextMeshProUGUI label;
        Vector2 center, direction, tag, size;
        float scale, radius;
        bool outside;
        Color accent;
        static readonly Color Ink=new Color(.035f,.096f,.105f,.94f);

        public static GuideMarker Create(Transform parent,TMP_FontAsset font)
        {
            var root=new GameObject("Training guidance",typeof(RectTransform),typeof(Canvas));
            root.transform.SetParent(parent,false);
            var canvas=root.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder=31000;
            canvas.overrideSorting=true;
            var overlay=new GameObject("Step indicator",typeof(RectTransform),typeof(CanvasRenderer));
            overlay.transform.SetParent(root.transform,false);
            var marker=overlay.AddComponent<GuideMarker>();
            marker.rectTransform.anchorMin=Vector2.zero;
            marker.rectTransform.anchorMax=Vector2.one;
            marker.rectTransform.sizeDelta=Vector2.zero;
            marker.raycastTarget=false;
            var text=new GameObject("Next action",typeof(RectTransform),typeof(TextMeshProUGUI));
            text.transform.SetParent(overlay.transform,false);
            marker.label=text.GetComponent<TextMeshProUGUI>();
            if(font) marker.label.font=font;
            marker.label.alignment=TextAlignmentOptions.Center;
            marker.label.textWrappingMode=TextWrappingModes.NoWrap;
            marker.label.raycastTarget=false;
            marker.Hide();
            return marker;
        }

        public void Hide()
        {
            if(gameObject.activeSelf) gameObject.SetActive(false);
        }

        string lastLabel;
        int lastDistance;
        bool lastFocus;

        public void Show(Camera view,Bounds bounds,string action,bool focus)
        {
            if(!gameObject.activeSelf) gameObject.SetActive(true);
            var screen=view.WorldToScreenPoint(bounds.center);
            Vector2 half=new Vector2(Screen.width,Screen.height)*.5f;
            scale=Mathf.Clamp(Mathf.Min(half.y/405,half.x/640),.75f,2f);
            Vector2 limit=half-new Vector2(40,110)*scale;
            limit=Vector2.Max(limit,half*.54f);
            center=(Vector2)screen-half;
            outside=screen.z<=0 || Mathf.Abs(center.x)>limit.x || Mathf.Abs(center.y)>limit.y;
            direction=Vector2.down;
            float pulse=Mathf.Sin(Time.unscaledTime*4);
            if(outside)
            {
                if(screen.z<=0)
                {
                    var local=view.transform.InverseTransformPoint(bounds.center);
                    center=new Vector2(local.x<0?-1:1,Mathf.Clamp(local.y*.09f,-.3f,.3f));
                }
                direction=center.normalized;
                center=direction/Mathf.Max(Mathf.Abs(direction.x)/limit.x,Mathf.Abs(direction.y)/limit.y);
                center+=direction*scale*pulse*3;
            }
            var delta=bounds.center-view.transform.position;
            int distance=Mathf.RoundToInt(delta.magnitude*10);
            if(action!=lastLabel || focus!=lastFocus || distance!=lastDistance)
            {
                label.text=focus ? $"<color=#80FFCC><b>[E]</b></color>  {action}" : $"{action}   <color=#FFDB83>{distance*.1f:0.0} m</color>";
                lastLabel=action;
                lastDistance=distance;
                lastFocus=focus;
            }
            label.fontSize=18*scale;
            size=new Vector2(Mathf.Min(label.preferredWidth+28*scale,half.x*1.95f),35*scale);
            radius=Mathf.Clamp(bounds.extents.magnitude*half.y/(Mathf.Max(.1f,screen.z)*Mathf.Tan(view.fieldOfView*Mathf.Deg2Rad*.5f)),20*scale,69*scale);
            radius+=scale*(focus?0:2*pulse);
            accent=focus?new Color(.32f,1f,.76f):new Color(1,.79f,.26f);
            // 标签跟随箭头内侧，预留文字宽度，避免方向符号遮住距离。
            float gap=Mathf.Abs(direction.x)*size.x*.5f+Mathf.Abs(direction.y)*size.y*.5f+30*scale;
            tag=outside ? center-direction*gap : center+Vector2.up*(radius+41*scale);
            if (!outside && tag.y>limit.y) tag.y=center.y-radius-42*scale;
            float edge=Mathf.Max(0,half.x-size.x*.5f-12*scale);
            tag.x=Mathf.Clamp(tag.x,-edge,edge);
            tag.y=Mathf.Clamp(tag.y,-limit.y,limit.y);
            if (outside && tag.y>half.y*.43f && Mathf.Abs(tag.x)>half.x*.46f)
                tag.y=half.y*.43f;
            label.rectTransform.sizeDelta=size;
            label.rectTransform.anchoredPosition=tag;
            SetVerticesDirty();
        }

        static void Bar(VertexHelper vh,Vector2 a,Vector2 b,float thickness,Color tint)
        {
            var v=(b-a).normalized;
            var offset=new Vector2(-v.y,v.x)*thickness*.5f;
            int i=vh.currentVertCount;
            vh.AddVert(a-offset,tint,Vector2.zero);
            vh.AddVert(a+offset,tint,Vector2.zero);
            vh.AddVert(b+offset,tint,Vector2.zero);
            vh.AddVert(b-offset,tint,Vector2.zero);
            vh.AddTriangle(i,i+1,i+2);
            vh.AddTriangle(i,i+2,i+3);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if(!label) return;
            var width=Vector2.right*(size.x*.5f);
            Bar(vh,tag-width,tag+width,size.y,Ink);
            Bar(vh,tag-width+Vector2.down*size.y*.34f,tag-width+Vector2.up*size.y*.34f,3*scale,accent);
            for(int pass=0;pass<2;pass++)
            {
                var tint=pass==0?Ink:accent;
                float line=(pass==0?5.5f:3)*scale;
                if(!outside)
                {
                    for(int x=-1;x<=1;x+=2)
                    for(int y=-1;y<=1;y+=2)
                    {
                        var corner=center+new Vector2(x,y)*radius;
                        var length=Mathf.Min(radius*.52f,16*scale);
                        Bar(vh,corner,corner-Vector2.right*x*length,line,tint);
                        Bar(vh,corner,corner-Vector2.up*y*length,line,tint);
                    }
                    direction=tag.y>center.y?Vector2.down:Vector2.up;
                }
                var tip=outside?center:center-direction*(radius+3*scale);
                var tail=tip-direction*(outside?16:8)*scale;
                var side=new Vector2(-direction.y,direction.x)*(outside?12:8)*scale;
                Bar(vh,tail+side,tip,line*1.32f,tint);
                Bar(vh,tail-side,tip,line*1.32f,tint);
            }
        }
    }
}
