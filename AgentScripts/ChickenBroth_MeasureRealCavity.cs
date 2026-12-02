using System.Linq;
using UnityEngine;

public static class ChickenBroth_MeasureRealCavity
{
    public static object All()
    {
        object V(Vector3 v) => new[] {
            Mathf.Round(v.x * 1e5f) / 1e5f,
            Mathf.Round(v.y * 1e5f) / 1e5f,
            Mathf.Round(v.z * 1e5f) / 1e5f
        };

        var machine = GameObject.Find("ChickenBrothMachine");
        Transform FindDeep(Transform t, string token)
        {
            if (t.name.IndexOf(token, System.StringComparison.OrdinalIgnoreCase) >= 0) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                var f = FindDeep(t.GetChild(i), token);
                if (f != null) return f;
            }
            return null;
        }

        var part10 = FindDeep(machine.transform, "part_10");
        var basket = FindDeep(machine.transform, "AromaticsBasket_Root");
        var surface = FindDeep(machine.transform, "WaterSurfaceAnchor");
        var cookingTank = FindDeep(machine.transform, "CookingTank");

        var mf = part10.GetComponent<MeshFilter>();
        var verts = mf.sharedMesh.vertices.Select(v => part10.TransformPoint(v)).ToList();
        float yMin = verts.Min(v => v.y), yMax = verts.Max(v => v.y);
        float ySpan = yMax - yMin;

        // Rim band (top ~12%)
        float rimBand = yMin + ySpan * 0.88f;
        var rimVerts = verts.Where(v => v.y >= rimBand).ToList();
        float rimY = rimVerts.Select(v => v.y).OrderBy(y => y).Skip(rimVerts.Count / 10)
            .Take(Mathf.Max(1, rimVerts.Count * 8 / 10)).Average();

        // Floor band: low verts that are still above cabinet ( > 0.45 )
        var floorCandidates = verts.Where(v => v.y > 0.45f && v.y < yMin + ySpan * 0.35f).ToList();
        float floorY = floorCandidates.Count > 30
            ? floorCandidates.Select(v => v.y).Average()
            : BoundsOf(basket.gameObject).min.y - 0.004f;

        // Open mouth: verts near rim, use their XZ hull as outer mouth; inset for inner cavity
        var mouth = rimVerts;
        float mouthMinX = mouth.Min(v => v.x), mouthMaxX = mouth.Max(v => v.x);
        float mouthMinZ = mouth.Min(v => v.z), mouthMaxZ = mouth.Max(v => v.z);

        // Mid-height ring (better for inner wall): verts around mid tank
        float midLo = floorY + 0.02f, midHi = rimY - 0.02f;
        var mid = verts.Where(v => v.y >= midLo && v.y <= midHi).ToList();
        float midMinX = mid.Min(v => v.x), midMaxX = mid.Max(v => v.x);
        float midMinZ = mid.Min(v => v.z), midMaxZ = mid.Max(v => v.z);

        // Inner cavity estimate: take mid XZ and shrink by wall thickness guess,
        // also clamp using basket/surface cluster which sit inside.
        Vector3 sc = surface.position;
        Vector3 bc = basket.position;
        var basketB = BoundsOf(basket.gameObject);

        // Use percentile trim on mid verts to reject outer flange outliers
        float Pct(System.Collections.Generic.List<float> a, float p)
        {
            var s = a.OrderBy(x => x).ToList();
            int i = Mathf.Clamp(Mathf.RoundToInt((s.Count - 1) * p), 0, s.Count - 1);
            return s[i];
        }
        var xs = mid.Select(v => v.x).ToList();
        var zs = mid.Select(v => v.z).ToList();
        float pMinX = Pct(xs, 0.08f), pMaxX = Pct(xs, 0.92f);
        float pMinZ = Pct(zs, 0.08f), pMaxZ = Pct(zs, 0.92f);

        // Wall inset from percentile outer
        const float wall = 0.045f;
        float cavMinX = pMinX + wall, cavMaxX = pMaxX - wall;
        float cavMinZ = pMinZ + wall, cavMaxZ = pMaxZ - wall;

        // Dim box (possibly stale)
        Bounds dimB = default;
        var dim = GameObject.Find("TankInterior_DimBox");
        bool dimOn = dim != null && dim.activeInHierarchy;
        if (dim != null)
        {
            var r = dim.GetComponent<Renderer>();
            dimB = r != null ? r.bounds : BoundsOf(dim);
        }

        var vol = GameObject.Find("ChickenBrothVolume_Blockout");
        Bounds volB = vol != null ? BoundsOf(vol) : default;

        Bounds BoundsOf(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        return new
        {
            part10Y = new { yMin, yMax, floorY, rimY },
            mouth = new { mouthMinX, mouthMaxX, mouthMinZ, mouthMaxZ },
            midRaw = new { midMinX, midMaxX, midMinZ, midMaxZ },
            midPct = new { pMinX, pMaxX, pMinZ, pMaxZ },
            proposedCavity = new
            {
                min = V(new Vector3(cavMinX, floorY, cavMinZ)),
                max = V(new Vector3(cavMaxX, rimY - 0.015f, cavMaxZ)),
                center = V(new Vector3((cavMinX + cavMaxX) * 0.5f, (floorY + rimY - 0.015f) * 0.5f, (cavMinZ + cavMaxZ) * 0.5f)),
                size = V(new Vector3(cavMaxX - cavMinX, rimY - 0.015f - floorY, cavMaxZ - cavMinZ))
            },
            surface = V(sc),
            basket = new { pos = V(bc), bounds = new { min = V(basketB.min), max = V(basketB.max) } },
            dimBox = dim == null ? null : new { active = dimOn, min = V(dimB.min), max = V(dimB.max), center = V(dimB.center), size = V(dimB.size) },
            currentVol = vol == null ? null : new { min = V(volB.min), max = V(volB.max), center = V(volB.center), size = V(volB.size) },
            cookingTankEuler = V(cookingTank.eulerAngles),
            machineEuler = V(machine.transform.eulerAngles),
            machineScale = V(machine.transform.lossyScale)
        };
    }
}
