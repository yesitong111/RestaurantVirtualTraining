using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class ChickenBrothMachine_FixBasketMats
{
    const string PrefabPath = "Assets/Art/Models/Kitchen/ChickenBrothMachine/ChickenBrothMachine.prefab";
    const string MatDir = "Assets/Art/Materials/Kitchen/ChickenBrothMachine";
    const string ScenePath = "Assets/Scenes/Tests/ChickenBrothMachine_Import_Test.unity";

    public static string Run()
    {
        // BasketFineMesh: opaque flat stainless (no UV → no textured maps)
        var basketMat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_ChickenBroth_BasketFineMesh.mat");
        StripTexturesToFlatMetal(basketMat, new Color(0.72f, 0.74f, 0.76f), metallic: 0.88f, smoothness: 0.55f);

        // Also ensure interior used on no-UV patches doesn't depend on bad UV sample:
        // Create a dedicated untextured interior for no-UV meshes.
        var flatInteriorPath = MatDir + "/M_ChickenBroth_Stainless_Interior_NoUV.mat";
        var flatInterior = AssetDatabase.LoadAssetAtPath<Material>(flatInteriorPath);
        if (flatInterior == null)
        {
            flatInterior = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                name = "M_ChickenBroth_Stainless_Interior_NoUV"
            };
            AssetDatabase.CreateAsset(flatInterior, flatInteriorPath);
        }
        StripTexturesToFlatMetal(flatInterior, new Color(0.78f, 0.80f, 0.82f), metallic: 0.86f, smoothness: 0.62f);

        var chrome = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_ChickenBroth_ChromeMetal.mat");

        string[] noUvNames = { "AromaticsBasket_Mesh", "ChainAssembly", "DetachableHook", "CookingTank_FloorHole_Patch" };

        void FixGo(GameObject root)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!noUvNames.Any(n => r.name.IndexOf(n, System.StringComparison.OrdinalIgnoreCase) >= 0))
                    continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string n = mats[i].name;
                    if (n.Contains("BasketFineMesh"))
                        mats[i] = basketMat;
                    else if (n.Contains("Stainless_Interior"))
                        mats[i] = flatInterior;
                    else if (n.Contains("Chrome"))
                        mats[i] = chrome;
                }
                r.sharedMaterials = mats;
            }
        }

        var prefab = PrefabUtility.LoadPrefabContents(PrefabPath);
        FixGo(prefab);
        PrefabUtility.SaveAsPrefabAsset(prefab, PrefabPath);
        PrefabUtility.UnloadPrefabContents(prefab);

        // Update scene instance
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath);
        var inst = GameObject.Find("ChickenBrothMachine");
        if (inst != null)
        {
            // Revert to prefab overrides cleanly
            PrefabUtility.RevertPrefabInstance(inst, InteractionMode.AutomatedAction);
            UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
            UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
        }

        AssetDatabase.SaveAssets();
        return "{\"fixed\":true,\"basketMatTextured\":false,\"flatInterior\":\"" + flatInteriorPath + "\"}";
    }

    static void StripTexturesToFlatMetal(Material mat, Color baseColor, float metallic, float smoothness)
    {
        mat.SetTexture("_BaseMap", null);
        mat.SetTexture("_MetallicGlossMap", null);
        mat.SetTexture("_BumpMap", null);
        mat.DisableKeyword("_METALLICSPECGLOSSMAP");
        mat.DisableKeyword("_NORMALMAP");
        mat.DisableKeyword("_ALPHATEST_ON");
        mat.SetFloat("_AlphaClip", 0f);
        mat.SetColor("_BaseColor", baseColor);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);
        mat.SetOverrideTag("RenderType", "Opaque");
        mat.renderQueue = -1;
        EditorUtility.SetDirty(mat);
    }
}
