using UnityEngine;

namespace RestaurantVirtualTraining.Player
{
    /// <summary>
    /// 给开放厨房隔断的窗框、玻璃和柜台顶补镜头碰撞，不改设备坐标。
    /// </summary>
    public static class CameraClipVolumeSetup
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AfterSceneLoad()
        {
            EnsurePartitionClipVolumes();
        }

        public static int EnsurePartitionClipVolumes()
        {
            Transform partition = FindActivePartition();
            if (partition == null) return 0;

            int added = 0;
            Renderer[] renderers = partition.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null) continue;
                GameObject go = renderer.gameObject;
                if (!go.activeInHierarchy) continue;
                if (!NeedsClipVolume(go.name)) continue;

                BoxCollider box = go.GetComponent<BoxCollider>();
                bool created = false;
                if (box == null)
                {
                    box = go.AddComponent<BoxCollider>();
                    FitBoxToRenderer(box, renderer);
                    created = true;
                    added++;
                }

                // 只把新补的镜头体做成 Trigger，已有柜台实体碰撞必须继续挡走路。
                if (created)
                {
                    box.isTrigger = true;
                }

                if (go.GetComponent<CameraClipVolume>() == null)
                {
                    go.AddComponent<CameraClipVolume>();
                }
            }

            return added;
        }

        private static Transform FindActivePartition()
        {
            Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude);
            for (int i = 0; i < all.Length; i++)
            {
                Transform t = all[i];
                if (t.name == "OpenKitchen_GlassPartition" && t.gameObject.activeInHierarchy)
                {
                    return t;
                }
            }

            return null;
        }

        private static bool NeedsClipVolume(string name)
        {
            return name.StartsWith("Frame_")
                || name.StartsWith("GlassPane_")
                || name == "CounterTop"
                || name == "CounterTileFace"
                || name == "CounterBase";
        }

        private static void FitBoxToRenderer(BoxCollider box, Renderer renderer)
        {
            MeshFilter filter = renderer.GetComponent<MeshFilter>();
            if (filter != null && filter.sharedMesh != null)
            {
                Bounds local = filter.sharedMesh.bounds;
                box.center = local.center;
                box.size = local.size;
                return;
            }

            Bounds world = renderer.bounds;
            Transform t = renderer.transform;
            box.center = t.InverseTransformPoint(world.center);
            Vector3 lossy = t.lossyScale;
            box.size = new Vector3(
                SafeDiv(world.size.x, lossy.x),
                SafeDiv(world.size.y, lossy.y),
                SafeDiv(world.size.z, lossy.z));
        }

        private static float SafeDiv(float value, float scale)
        {
            float abs = Mathf.Abs(scale);
            return abs < 0.0001f ? value : value / abs;
        }
    }
}
