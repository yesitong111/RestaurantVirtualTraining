using UnityEngine;
using RestaurantVirtualTraining.Training.ChickenStock;

namespace RestaurantVirtualTraining.Environment.Water
{
    // 水柱跟随可见水面，细小水滴沿重力方向加速，停止注水时立即收束。
    public sealed class FaucetJet : MonoBehaviour
    {
        public WaterFillController boiler;
        public ChickenStockPreparationControllerV2 stock;
        public Transform surface;
        public Material water, glint;
        public float bottom;
        private Transform column, highlight;
        private readonly Transform[] spray = new Transform[14];

        private Transform Visual(PrimitiveType type, Material finish)
        {
            var go = GameObject.CreatePrimitive(type);
            go.GetComponent<Collider>().enabled = false;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = finish;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        private void Awake()
        {
            column = Visual(PrimitiveType.Cylinder, water);
            highlight = Visual(PrimitiveType.Cylinder, glint);
            for (int i=0; i<spray.Length; i++) spray[i]=Visual(PrimitiveType.Sphere, i%2==0 ? water : glint);
            SetFlow(false);
        }

        private void SetFlow(bool on)
        {
            if (column.gameObject.activeSelf == on) return;
            column.gameObject.SetActive(on);
            highlight.gameObject.SetActive(on);
            foreach (var t in spray) t.gameObject.SetActive(on);
        }

        private void OnDisable() { if (column) SetFlow(false); }

        private void LateUpdate()
        {
            bool active = stock ? stock.IsFaucetOpen : boiler && boiler.CurrentState == WaterFillController.WaterState.Filling;
            SetFlow(active);
            if (!active) return;
            float end = surface && surface.gameObject.activeInHierarchy ? surface.position.y : bottom;
            float h = Mathf.Clamp(transform.position.y-end,.015f,.6f);
            float d = .0145f + .0009f*Mathf.Sin(Time.time*49);
            column.localPosition = Vector3.down * (h*.5f);
            column.localScale = new Vector3(d,h*.5f,d);
            highlight.localPosition = column.localPosition + new Vector3(-d*.45f,0,d*.16f);
            highlight.localScale = new Vector3(.003f,h*.5f,.003f);
            for(int i=0;i<spray.Length;i++)
            {
                float t=Mathf.Repeat(Time.time*(4+i%3)+i*.618f,1);
                float a=i*2.4f;
                var radial=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
                spray[i].localPosition=i<6 ? radial*.007f+Vector3.down*h*(.32f*t+.68f*t*t)
                    : radial*(.005f+.035f*t)+Vector3.up*(.093f*t*(1-t)-h);
                spray[i].localScale=new Vector3(.003f,i<6?.018f:.004f,.003f);
            }
        }
    }
}
