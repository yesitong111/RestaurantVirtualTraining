using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

var scenePath = "Assets/Scenes/Integration/KitchenFullWorkflow_IntegrationPrototype.unity";
EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

var sb = new StringBuilder();
sb.AppendLine("scene=" + EditorSceneManager.GetActiveScene().path);
sb.AppendLine("rootCount=" + EditorSceneManager.GetActiveScene().rootCount);

var keywords = new[] { "Broth", "Ladle", "Meat", "Seasoning", "Topping", "SharedToppings", "BrothPot" };
var all = Resources.FindObjectsOfTypeAll<Transform>()
    .Where(t => t != null && t.gameObject.scene.IsValid())
    .Where(t => keywords.Any(k => t.name.Contains(k)))
    .OrderBy(t => t.name)
    .ToList();

sb.AppendLine("matches=" + all.Count);
foreach (var t in all)
{
    var path = t.name;
    var p = t.parent;
    var depth = 0;
    while (p != null && depth < 8)
    {
        path = p.name + "/" + path;
        p = p.parent;
        depth++;
    }
    var active = t.gameObject.activeInHierarchy;
    var comps = string.Join(",", t.GetComponents<Component>().Where(c => c != null).Select(c => c.GetType().Name));
    sb.AppendLine($"{(active ? "A" : "i")} {path} [{comps}]");
}

// Controllers
sb.AppendLine("BrothPrepCtrl=" + (Object.FindAnyObjectByType<RestaurantVirtualTraining.Training.BrothPreparation.BrothPreparationController>() != null));
sb.AppendLine("LadleCtrl=" + (Object.FindAnyObjectByType<RestaurantVirtualTraining.Training.BrothPreparation.BrothLadleController>() != null));
sb.AppendLine("PotVisual=" + (Object.FindAnyObjectByType<RestaurantVirtualTraining.Training.BrothPreparation.BrothPotVisualController>() != null));

System.IO.File.WriteAllText(@"G:\RestaurantVirtualTraining_Art\Analysis\BrothIngredients_v01\placeholder_inspect_integration.txt", sb.ToString());
return sb.ToString();
