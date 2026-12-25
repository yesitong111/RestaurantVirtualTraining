using UnityEngine;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    // Local X runs along the doorway. Both panels hang from the same fixed rail.
    public sealed class StaffCurtain : MonoBehaviour
    {
        sealed class Panel
        {
            readonly Mesh mesh;
            readonly Vector3[] rest, points;

            public Panel(MeshFilter filter)
            {
                mesh = filter.mesh;
                rest = mesh.vertices;
                points = new Vector3[rest.Length];
            }

            public void Pose(float opening, float sway)
            {
                for (int i = 0; i < rest.Length; i++)
                {
                    var p = rest[i];
                    float down = Mathf.Clamp01((2.076f - p.y) / 1.9f);
                    float free = Mathf.Clamp01(down * 6);
                    free *= 2 - free;
                    float inner = Mathf.Clamp01(1 - Mathf.Abs(p.x) / .43f);
                    p.x += Mathf.Sign(p.x) * .375f * inner * opening * free;
                    p.z += sway * inner * down;
                    p.y += .054f * opening * inner * down;
                    points[i] = p;
                }
                mesh.vertices = points;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
            }

            public void Release() => Object.Destroy(mesh);
        }

        // Approach the centre of the opening before turning down either aisle.
        public static bool Waypoint(Vector3 eye, bool toHall, bool pastBoiler, out Vector3 via, out string text)
        {
            const float hall = 2.24f, kitchen = -.32f, door = -1.42f;
            bool aligned = Mathf.Abs(eye.z - door) < .16f;
            text = toHall ? "从门帘回前厅" : "绕过吧台右端进后厨";
            via = new Vector3(hall,.18f,door);
            if (toHall)
            {
                if (eye.x >= 2.1f) return false;
                if (eye.x < 1.05f && !aligned) via.x = eye.z < -2 ? kitchen : .38f;
                return true;
            }
            if (eye.x > 1.95f && !aligned) return true;
            via.x = pastBoiler ? kitchen : .38f;
            if (pastBoiler && eye.z > -.94f && eye.x < 1f) via.z = eye.z;
            return eye.x > (pastBoiler ? -.04f : .68f);
        }

        internal Transform Cart;
        Transform player;
        Panel[] panels;
        float opening, speed, direction;

        void Start()
        {
            player = FindAnyObjectByType<RestaurantVirtualTraining.Player.FirstPersonController>()?.transform;
            var filters = GetComponentsInChildren<MeshFilter>();
            panels = new Panel[filters.Length];
            for (int i = 0; i < panels.Length; i++) panels[i] = new Panel(filters[i]);
        }

        void LateUpdate()
        {
            if (!player || Time.deltaTime <= 0) return;
            var p = transform.InverseTransformPoint(player.position);
            float approach = Mathf.InverseLerp(1.25f, .53f, Mathf.Abs(p.z))
                           * Mathf.InverseLerp(.89f, .36f, Mathf.Abs(p.x));
            if (Cart)
            {
                var bin=transform.InverseTransformPoint(Cart.position);
                float near=Mathf.InverseLerp(.85f,.4f,Mathf.Abs(bin.z))*Mathf.InverseLerp(.64f,.3f,Mathf.Abs(bin.x));
                approach=Mathf.Max(approach,near);
            }
            if (opening == 0 && approach == 0) return;
            if (opening < .04f && approach > 0) direction = -Mathf.Sign(p.z);
            opening = Mathf.SmoothDamp(opening, approach, ref speed, approach > opening ? .09f : .24f);
            if (opening < .001f && approach == 0) opening = speed = 0;
            float sway = direction * (.092f * opening + .022f * Mathf.Clamp(speed, -2, 2));
            foreach (var panel in panels) panel.Pose(opening, sway);
        }

        void OnDestroy()
        {
            if (panels != null) foreach (var panel in panels) panel.Release();
        }
    }
}
