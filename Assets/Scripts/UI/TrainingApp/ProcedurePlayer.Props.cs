using UnityEngine;
using UnityEngine.EventSystems;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    internal sealed partial class ProcedurePlayer
    {
        MeshFilter[] parts;
        bool inspect;
        readonly Vector4[] shadows = new Vector4[8];
        readonly Vector4[] softness = new Vector4[8];
        readonly Transform[] casters = new Transform[8];
        readonly Renderer[] surfaces = new Renderer[3];
        MaterialPropertyBlock lighting;
        int casterCount, surfaceCount;

        void SetupParts()
        {
            parts=model.GetComponentsInChildren<MeshFilter>();
            lighting ??= new MaterialPropertyBlock();
            lighting.SetVector("_Origin",model.transform.position);
            casterCount=surfaceCount=0;
            foreach (var part in parts)
            {
                string id=part.name.Split('.')[0];
                if (id is "Set" or "Box" or "Rear cover")
                    surfaces[surfaceCount++]=part.GetComponent<Renderer>();
                // Local footprint relative to the articulated object's origin, in metres.
                Vector4 footprint=id switch
                {
                    "Lunch" or "Bowl"=>new(0,0,.145f,.141f),
                    "Old" or "Fresh"=>new(0,0,.112f,.112f),
                    "Carry"=>new(part.name=="Carry"?-.14f:.14f,-.05f,.085f,.132f),
                    "Cloth"=>new(0,0,.12f,.082f),
                    "Sticks" or "SortTool"=>new(0,0,.032f,.162f),
                    "Spoon"=>new(0,-.021f,.036f,.139f),
                    "Index" or "Guide"=>new(0,-.03f,.1f,.18f),
                    "Grip" or "SortGrip"=>new(0,.12f,.083f,.129f),
                    "Transfer"=>new(0,.135f,.084f,.121f),
                    "Basket" or "WashBowl"=>new(0,0,.178f,.177f),
                    "Front cover"=>new(0,0,.407f,.206f),
                    _=>default
                };
                if (footprint.z==0 || casterCount>=casters.Length) continue;
                casters[casterCount]=part.transform;
                softness[casterCount++]=footprint;
            }
        }

        void UpdateShadows()
        {
            if (casterCount==0) return;
            for (int i=0;i<casterCount;i++)
            {
                var pos=casters[i].localPosition;
                var f=softness[i];
                shadows[i]=new Vector4(pos.x+f.x+.012f,pos.z+f.y+.009f,pos.y,1);
            }
            lighting.SetFloat("_Count",casterCount);
            lighting.SetVectorArray("_Shadow",shadows);
            lighting.SetVectorArray("_Footprint",softness);
            for(int i=0;i<surfaceCount;i++) surfaces[i].SetPropertyBlock(lighting);
        }

        void Inspect(PointerEventData e)
        {
            if (e.button!=PointerEventData.InputButton.Left || !clip) return;
            var rect=screen.rectTransform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect,e.position,e.pressEventCamera,out var point)) return;
            var ray=lens.ViewportPointToRay(Rect.PointToNormalized(rect.rect,point));
            // Pick in the preview alone. Never register demo colliders in the live training scene.
            float closest=float.PositiveInfinity;
            string hit=null;
            foreach (var part in parts)
            {
                string name=part.name.Split('.')[0];
                if (name is "Set" or "Guide" or "Index" or "Grip" or "Transfer" or "Carry" or
                    "SortGrip" or "Drop" or "Foam" or "Water" or "Highlight" or "Spill") continue;
                var t=part.transform;
                var local=new Ray(t.InverseTransformPoint(ray.origin),t.worldToLocalMatrix.MultiplyVector(ray.direction));
                var bounds=part.sharedMesh.bounds;
                bounds.Expand(.012f);
                if (!bounds.IntersectRay(local,out var d)) continue;
                float distance=(t.TransformPoint(local.GetPoint(d))-ray.origin).sqrMagnitude;
                if (distance>=closest) continue;
                closest=distance;
                hit=name;
            }
            var id=lessons[current].id;
            var (label,detail)=(hit??id) switch
            {
                "Spoon"=>("汤勺","握勺柄取放，勺面朝上，避免手指触碰勺面。"),
                "Sticks"=>("筷子","拿住筷尾，两根对齐，筷尖留在餐垫内。"),
                "Bowl" or "Place"=>("餐碗","摆放前检查碗口和碗内。发现破损或污渍，换用洁净餐碗。"),
                "Lunch"=>("米线碗","两手托稳碗身，碗口保持水平。落碗后提醒顾客小心烫。"),
                "Serve"=>("出餐凭证","对照两联的单号、桌号和餐品。有出入时先复核。"),
                "Printer" or "Receipt"=>("小票机","确认收款后检查出票，核对桌号和订单号。"),
                "Order"=>("点餐终端","复述餐品和桌号，确认无误后模拟收款。"),
                "Old" or "Fresh" or "Clear"=>("餐碟与托盘","旧碟放回收盘，净碟单独取放。及时撤走有残渣的餐具。"),
                "Cloth" or "Wipe"=>("前厅抹布","用于餐桌和前厅台面。分区擦拭，避开桌号牌。"),
                "Basket"=>("米线篮","垂直提放，提篮后在锅口上方沥水，再移向大碗。"),
                "Sponge"=>("洗碗海绵","在右槽刷洗碗内外，再移至左槽漂洗。"),
                "WashBowl" or "Wash"=>("双水槽","右槽刷洗，左槽漂洗。移槽时避开隔板和龙头。"),
                "Box" or "SortTool" or "Sort"=>("餐具收纳","从白盒中取出已消毒的餐具。左格放筷子，右格放汤勺。"),
                "Welcome"=>("桌号牌","向顾客介绍扫码点餐。到吧台点餐时，请顾客报原桌号。"),
                "Front cover" or "Rear cover"=>("汤槽盖板","整块提起，先避开龙头，再斜靠后挡板。后槽一般保持盖好。"),
                _=>("鸡汤机","前槽用于煮汤，先注水再按工位提示投料。注意及时关水。")
            };
            Seek(time,false);
            inspect=true;
            note.text=label;
            tip.text=detail;
        }
    }
}
