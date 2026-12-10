// Capture STORE-008 scene + play screenshots.
using System.IO;
using UnityEditor;
using UnityEngine;

string dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "ProjectManagement/Reports/Store008_Screenshots");
Directory.CreateDirectory(dir);

// Frame Scene View on store + kitchen
var store = GameObject.Find("StoreRestore_Root");
var view = SceneView.lastActiveSceneView;
if (view != null && store != null)
{
    var rends = store.GetComponentsInChildren<Renderer>();
    if (rends.Length > 0)
    {
        Bounds b = rends[0].bounds;
        for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
        // include floor
        var floor = GameObject.Find("KitchenFloor");
        if (floor != null)
        {
            var fr = floor.GetComponent<Renderer>();
            if (fr != null) b.Encapsulate(fr.bounds);
        }
        view.Frame(b, false);
        view.Repaint();
    }
}

string sceneShot = Path.Combine(dir, "01_scene_overview.png").Replace('\\', '/');
return "READY_FOR_CAPTURE dir=" + dir + " sceneHint=" + sceneShot;
