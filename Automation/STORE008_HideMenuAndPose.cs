using UnityEngine;
using UnityEngine.UI;

// Hide training main menu so Game View shows the 3D scene.
foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include))
{
    if (canvas.name.Contains("TrainingUI") || canvas.name.Contains("HUD"))
    {
        // Prefer disable MainMenu panel if present
        var mainMenu = canvas.transform.Find("MainMenu");
        if (mainMenu == null)
        {
            foreach (var t in canvas.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.IndexOf("MainMenu", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    t.name.IndexOf("主菜单", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    t.gameObject.SetActive(false);
                }
            }
        }
        else mainMenu.gameObject.SetActive(false);

        // Also hide root if it still covers
        foreach (var img in canvas.GetComponentsInChildren<Image>(true))
        {
            if (img.gameObject.name.Contains("Menu") || img.gameObject.name.Contains("Overlay"))
                img.gameObject.SetActive(false);
        }
        canvas.enabled = false;
    }
}

var player = GameObject.Find("Player");
var cam = player != null ? player.GetComponentInChildren<Camera>() : null;
if (player != null)
{
    player.transform.position = new Vector3(0.3f, 0.02f, -1.15f);
    player.transform.rotation = Quaternion.Euler(0, 175, 0); // toward dining -Z
    if (cam != null) cam.transform.localRotation = Quaternion.Euler(12, 0, 0);
}
Physics.SyncTransforms();
return "MENU_HIDDEN_POSE_DINING";
