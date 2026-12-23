using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Linq;
using RestaurantVirtualTraining.Training.ChickenStock;
public class Polish {
 static Transform T(string name)=>Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).First(t=>t.name==name);
 public static string Run(){
    var s=SceneManager.GetActiveScene();
    if(Application.isPlaying||s.isDirty||!GameObject.Find("Ingredients051")||Object.FindAnyObjectByType<StockLidLinkage>())return "skip";
    var p=T("LidPivot");
    var link=p.gameObject.AddComponent<StockLidLinkage>();link.outer=T("part_9");link.handle=T("part_3");link.hit=T("StockLid_InteractionTrigger");
    var o=new SerializedObject(Object.FindAnyObjectByType<ChickenStockPreparationControllerV2>());
    o.FindProperty("lidClosedLocalEuler").vector3Value=new Vector3(-45,0,0);o.ApplyModifiedPropertiesWithoutUndo();
    foreach(string n in new[]{"GarnishContainer_Plastic","CuttingBoard_PolyHaven"})T(n).gameObject.SetActive(false);
    // 单独的高位香料托架，避免与整鸡重叠。
    T("Spice shelf").position=new Vector3(.298f,1.174f,-7.005f);
    T("Spice shelf").localScale=new Vector3(.363f,.019f,.086f);
    foreach(string n in new[]{"Ginger","Garlic","Scallions"})T(n).position+=Vector3.up*.028f+Vector3.up*.186f;
    foreach(float x in new[]{.134f,.448f}){
        var t=Object.Instantiate(T("Spice shelf"),T("Ingredients051"));
        t.name="Shelf pin";t.localScale=new Vector3(.012f,.236f,.012f);t.position=new Vector3(x,1.061f,-7.024f);
    }
    T("ChickenPrepVisualAnchor").position=new Vector3(.273f,1.018f,-6.89f);
    T("ChickenStagingPoint").position=T("ChickenPrepVisualAnchor").position;
    T("WholeChicken_Blockout_01").position=T("ChickenPrepVisualAnchor").position;
    T("Stock prep ledge").position+=Vector3.forward*.014f;
    T("BasketLiftTarget").position=new Vector3(.591f,.944f,-6.886f);
    T("AromaticsBasket_Root").position=T("BasketLiftTarget").position;
    T("Visual_CookedChickenChunks").position=new Vector3(.41f,.831f,-6.311f);
    foreach(var r in T("AromaticsIngredientSet_Blockout").GetComponentsInChildren<Renderer>(true))r.enabled=false;
    var root=T("BrothLadle_Station");
    root.position=new Vector3(.33f,1.317f,-5.219f);
    T("LadleRestAnchor").position=root.position;
    T("Ladle_InteractionTrigger").position=root.position+Vector3.down*.169f;
    var top=Object.Instantiate(T("Spice shelf"),T("Ingredients051"));top.name="Ladle hanger";
    top.localScale=new Vector3(.259f,.019f,.019f);top.position=new Vector3(.441f,1.313f,-5.218f);
    foreach(var text in Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsInactive.Include)){
        string label=text.text;
        if(string.IsNullOrEmpty(label))continue;
        var updated=label.Replace("番茄猪肉","番茄肥牛").Replace("原味牛肉","土鸡汤").Replace("香辣鸡肉","麻辣火锅").Replace("V0.5.0","V0.5.1");
        if(updated!=label)text.text=updated;
    }
    EditorSceneManager.MarkSceneDirty(s);return EditorSceneManager.SaveScene(s).ToString();
 }
}
