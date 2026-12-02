using System.Linq;
using UnityEditor;
using UnityEngine;
using TMPro;

public static class ChickenBroth_DiagnoseClipAndText
{
    public static object All()
    {
        var machine = GameObject.Find("ChickenBrothMachine");
        var tank = GameObject.Find("CookingTank");
        var vol = GameObject.Find("BrothVolume_Blockout");
        var temp = GameObject.Find("_TEMP_ChickenBroth_Blockout");
        var steps = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
            .Where(t => t.name == "WorkflowSteps_Blockout").ToArray();
        var tmps = UnityEngine.Object.FindObjectsByType<TextMeshPro>(FindObjectsInactive.Include);

        Bounds ShellBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true)
                .Where(r => r.enabled && !r.name.Contains("TEMP") && !r.name.Contains("Blockout") && !r.name.Contains("Broth") && !r.name.Contains("Chicken") && !r.name.Contains("Aromatic"))
                .ToArray();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var r in rs.Skip(1)) b.Encapsulate(r.bounds);
            return b;
        }

        Bounds TankMeshBounds()
        {
            if (tank == null) return default;
            var rs = tank.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return default;
            var b = rs[0].bounds;
            foreach (var r in rs.Skip(1)) b.Encapsulate(r.bounds);
            return b;
        }

        object T(Transform t) => t == null ? null : new
        {
            name = t.name,
            path = string.Join("/", t.GetComponentsInParent<Transform>(true).Reverse().Select(x => x.name)),
            pos = V(t.position),
            localPos = V(t.localPosition),
            euler = V(t.eulerAngles),
            localEuler = V(t.localEulerAngles),
            scale = V(t.lossyScale),
            localScale = V(t.localScale),
            forward = V(t.forward)
        };

        object V(Vector3 v) => new[] { Round(v.x), Round(v.y), Round(v.z) };
        float Round(float f) => Mathf.Round(f * 100000f) / 100000f;

        Bounds shell = machine != null ? ShellBounds(machine) : default;
        Bounds tankB = TankMeshBounds();
        Bounds volB = vol != null ? vol.GetComponent<Renderer>().bounds : default;

        var floor = GameObject.Find("Anchor_TankFloor");
        var rim = GameObject.Find("Anchor_TankRim");
        var cavity = GameObject.Find("Anchor_TankCavity");

        return new
        {
            machine = T(machine?.transform),
            tank = T(tank?.transform),
            temp = T(temp?.transform),
            vol = T(vol?.transform),
            shell = shell.size.sqrMagnitude > 0 ? new { min = V(shell.min), max = V(shell.max), center = V(shell.center), size = V(shell.size) } : null,
            tankMesh = tankB.size.sqrMagnitude > 0 ? new { min = V(tankB.min), max = V(tankB.max), center = V(tankB.center), size = V(tankB.size) } : null,
            volBounds = vol != null ? new { min = V(volB.min), max = V(volB.max), center = V(volB.center), size = V(volB.size) } : null,
            pokeFront = vol != null && tankB.size.sqrMagnitude > 0 ? volB.min.z - tankB.min.z : (float?)null,
            pokeBack = vol != null && tankB.size.sqrMagnitude > 0 ? tankB.max.z - volB.max.z : (float?)null,
            pokeLeft = vol != null && tankB.size.sqrMagnitude > 0 ? volB.min.x - tankB.min.x : (float?)null,
            pokeRight = vol != null && tankB.size.sqrMagnitude > 0 ? tankB.max.x - volB.max.x : (float?)null,
            anchors = new
            {
                floor = T(floor?.transform),
                rim = T(rim?.transform),
                cavity = T(cavity?.transform)
            },
            stepsCount = steps.Length,
            steps = steps.Select(s => T(s)).ToArray(),
            tmpCount = tmps.Length,
            tmps = tmps.Select(t => new
            {
                text = t.text,
                parent = t.transform.parent != null ? t.transform.parent.name : null,
                pos = V(t.transform.position),
                euler = V(t.transform.eulerAngles),
                forward = V(t.transform.forward),
                scale = V(t.transform.lossyScale)
            }).ToArray()
        };
    }
}
