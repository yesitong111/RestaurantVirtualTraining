using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;
using UnityEngine.Experimental.Rendering;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    // Only the training camera submits this pass. The shared URP asset stays unchanged.
    sealed class GuideOutline : ScriptableRenderPass, System.IDisposable
    {
        readonly Material material;
        readonly List<(MeshRenderer renderer,int count)> meshes = new();
        Camera view;
        Rect region;

        public GuideOutline()
        {
            material = CoreUtils.CreateEngineMaterial(Resources.Load<Shader>("GuideSilhouette"));
            renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
            RenderPipelineManager.beginCameraRendering += Enqueue;
        }

        public void Dispose()
        {
            RenderPipelineManager.beginCameraRendering -= Enqueue;
            CoreUtils.Destroy(material);
        }

        public void Clear() => view = null;

        public void Select(List<MeshRenderer> parts)
        {
            meshes.Clear();
            foreach (var r in parts)
                if (r && r.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh)
                    meshes.Add((r,filter.sharedMesh.subMeshCount));
        }

        public void Show(Camera camera, bool focused, Bounds clip, bool optional=false)
        {
            view = camera;
            material.SetVector("_RegionCenter",clip.center);
            material.SetVector("_RegionExtent",clip.extents);
            var tint = focused ? new Color(.33f,1f,.74f) : new Color(1f,.78f,.22f);
            tint.a = focused ? 1 : .92f + .08f * Mathf.Sin(Time.unscaledTime * 4);
            if (optional) tint = new Color(.82f,.93f,1f,.52f);
            material.SetColor("_Tint",tint);
        }

        void Enqueue(ScriptableRenderContext context, Camera camera)
        {
            if (!view || camera != view || meshes.Count == 0) return;
            // Restrict the multi-sample glow to the projected area of visible parts.
            Vector2 lo = Vector2.one, hi = Vector2.zero;
            foreach (var (r,_) in meshes)
            {
                if (!r || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                var b = r.bounds;
                bool behind=false, ahead=false;
                for (int i=0; i<8; i++)
                {
                    var p = camera.WorldToViewportPoint(new Vector3(
                        (i&1)==0 ? b.min.x : b.max.x, (i&2)==0 ? b.min.y : b.max.y,
                        (i&4)==0 ? b.min.z : b.max.z));
                    if (p.z <= 0) { behind=true; continue; }
                    ahead=true;
                    lo = Vector2.Min(lo,p);
                    hi = Vector2.Max(hi,p);
                }
                if (behind && ahead) { lo = Vector2.zero; hi = Vector2.one; }
            }
            if (lo.x>=hi.x || lo.y>=hi.y) return;
            region = Rect.MinMaxRect(lo.x,lo.y,hi.x,hi.y);
            camera.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(this);
        }

        class MaskData { public GuideOutline owner; }
        class GlowData { public TextureHandle mask; public Material material; public Rect rect; }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
        {
            var res = frameData.Get<UniversalResourceData>();
            var desc = graph.GetTextureDesc(res.activeColorTexture);
            desc.name = "Training target silhouette";
            desc.colorFormat = GraphicsFormat.R8_UNorm;
            desc.msaaSamples = graph.GetTextureDesc(res.activeDepthTexture).msaaSamples;
            desc.bindTextureMS = false;
            desc.clearBuffer = true;
            desc.clearColor = Color.clear;
            var mask = graph.CreateTexture(desc);
            using (var pass = graph.AddRasterRenderPass<MaskData>("Guide visible silhouette",out var data))
            {
                data.owner = this;
                pass.SetRenderAttachment(mask,0,AccessFlags.Write);
                pass.SetRenderAttachmentDepth(res.activeDepthTexture,AccessFlags.Read);
                pass.SetRenderFunc(static (MaskData d, RasterGraphContext ctx) =>
                {
                    foreach (var (r,count) in d.owner.meshes)
                        if (r && r.enabled && r.gameObject.activeInHierarchy)
                            for (int i=0;i<count;i++) ctx.cmd.DrawRenderer(r,d.owner.material,i,0);
                });
            }
            using (var pass = graph.AddRasterRenderPass<GlowData>("Guide outline and glow",out var data))
            {
                data.mask = mask;
                data.material = material;
                data.rect = Rect.MinMaxRect(Mathf.Max(0,region.xMin*desc.width-16),
                    Mathf.Max(0,region.yMin*desc.height-16),Mathf.Min(desc.width,region.xMax*desc.width+16),
                    Mathf.Min(desc.height,region.yMax*desc.height+16));
                pass.UseTexture(mask,AccessFlags.Read);
                pass.SetRenderAttachment(res.activeColorTexture,0,AccessFlags.ReadWrite);
                pass.SetRenderFunc(static (GlowData d, RasterGraphContext ctx) =>
                {
                    ctx.cmd.EnableScissorRect(d.rect);
                    Blitter.BlitTexture(ctx.cmd,d.mask,new Vector4(1,1,0,0),d.material,1);
                    ctx.cmd.DisableScissorRect();
                });
            }
        }
    }
}
