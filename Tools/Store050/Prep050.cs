using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
// Keep the staging trigger and chicken loading destination intact.
public static class Prep050 {
    public static string Run(){
        var scene=SceneManager.GetActiveScene();
        var kitchen=GameObject.Find("Store_V050/04 Prep and washing");
        if(!kitchen||Application.isPlaying||scene.isDirty||GameObject.Find("Stock prep ledge"))return "skip";
        var anchor=GameObject.Find("ChickenPrepVisualAnchor").transform;
        var display=GameObject.Find("WholeChicken_Blockout_01").transform;
        var ledge=GameObject.CreatePrimitive(PrimitiveType.Cube);
        ledge.name="Stock prep ledge";
        ledge.transform.SetParent(kitchen.transform);
        ledge.transform.position=new Vector3(.292f,.923f,-6.908f);
        ledge.transform.localScale=new Vector3(.677f,.036f,.202f);
        ledge.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Store050/Inox.mat");
        anchor.position=new Vector3(.285f,.99f,-6.907f);
        display.SetPositionAndRotation(anchor.position,anchor.rotation);
        var bounds=new Bounds(display.position,Vector3.zero);
        foreach(var r in display.GetComponentsInChildren<Renderer>())bounds.Encapsulate(r.bounds);
        anchor.position+=Vector3.up*(.942f-bounds.min.y);
        display.position=anchor.position;
        EditorSceneManager.MarkSceneDirty(scene);
        return "Food extents "+bounds.size.ToString("F3")+" anchor "+anchor.position.ToString("F3");
    }
}
