using System;
using UnityEngine;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    public enum CognitionCategory
    {
        Ingredient = 0,
        Equipment = 1
    }

    [Serializable]
    public class CognitionEntry
    {
        public CognitionCategory category;
        public string id;
        public string displayName;
        [TextArea(3, 8)] public string description;
        public string usageHint;
        public GameObject previewPrefab;
        public string prefabAssetPath;
    }
}
