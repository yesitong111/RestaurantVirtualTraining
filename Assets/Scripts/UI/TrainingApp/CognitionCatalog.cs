using System.Collections.Generic;
using UnityEngine;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    /// <summary>食材/设备认知条目（可挂 SO，也可由控制器内置默认表填充）。</summary>
    [CreateAssetMenu(menuName = "Restaurant Virtual Training/Cognition Catalog", fileName = "CognitionCatalog")]
    public class CognitionCatalog : ScriptableObject
    {
        public List<CognitionEntry> entries = new List<CognitionEntry>();

        public static List<CognitionEntry> CreateDefaultEntries()
        {
            return new List<CognitionEntry>
            {
                Ing("tomato_whole", "完整番茄",
                    "整颗番茄，切配前状态。拿起后放到切配操作台再切丁。",
                    "流程：拿起 → 放操作台 → 切配 → 入配菜容器。",
                    "Assets/Art/Models/Food/Ingredients/TomatoWhole.prefab"),
                Ing("tomato_diced", "切丁番茄",
                    "切配完成后的番茄丁，用于公共配菜（Shared Toppings）。",
                    "未切配完成时，汤底配菜门控会拦截加入。",
                    "Assets/Art/Models/Food/Ingredients/TomatoDiced.prefab"),
                Ing("greens", "青菜",
                    "汤底公共配菜之一，与番茄、鹌鹑蛋、木耳同组加入。",
                    "在汤底工位对准配菜容器按 [E] 加入。",
                    "Assets/Art/Models/Food/Ingredients/Greens.prefab"),
                Ing("quail_egg", "鹌鹑蛋",
                    "汤底公共配菜。加入后计入配菜完成状态。",
                    "与青菜等同批加入公共配菜。",
                    "Assets/Art/Models/Food/Ingredients/QuailEgg.prefab"),
                Ing("wood_ear", "木耳",
                    "汤底公共配菜，增加口感层次。",
                    "与青菜等同批加入公共配菜。",
                    "Assets/Art/Models/Food/Ingredients/WoodEar.prefab"),
                Ing("meat_beef", "牛肉片",
                    "原味牛肉米线订单对应肉类。",
                    "按订单选择正确肉类后放入汤底锅。",
                    "Assets/Art/Models/Food/Ingredients/MeatSlice_Beef.prefab"),
                Ing("meat_pork", "猪肉片",
                    "番茄猪肉米线订单对应肉类。",
                    "按订单选择正确肉类后放入汤底锅。",
                    "Assets/Art/Models/Food/Ingredients/MeatSlice_Pork.prefab"),
                Ing("meat_chicken", "鸡肉片",
                    "香辣鸡肉米线订单对应肉类。",
                    "按订单选择正确肉类后放入汤底锅。",
                    "Assets/Art/Models/Food/Ingredients/MeatSlice_Chicken.prefab"),
                Ing("pack_original", "原味料包",
                    "原味汤底调味料包。",
                    "按订单选择对应料包投入锅中。",
                    "Assets/Art/Models/Food/Ingredients/SeasoningPack_Original.prefab"),
                Ing("pack_tomato", "番茄料包",
                    "番茄味汤底调味料包。",
                    "按订单选择对应料包投入锅中。",
                    "Assets/Art/Models/Food/Ingredients/SeasoningPack_Tomato.prefab"),
                Ing("pack_spicy", "香辣料包",
                    "香辣汤底调味料包。",
                    "按订单选择对应料包投入锅中。",
                    "Assets/Art/Models/Food/Ingredients/SeasoningPack_Spicy.prefab"),
                Ing("ladle", "汤勺",
                    "舀取鸡汤注入汤底锅的工具。",
                    "鸡汤 StockReady 后，用汤勺从鸡汤机取汤。",
                    "Assets/Art/Models/Food/Ingredients/BrothLadle.prefab"),
                Eq("chicken_machine", "鸡汤机（灰盒）",
                    "整鸡投放、香料篮、加水、开火与文火熬制，完成后进入 StockReady。",
                    "工位：ChickenBrothMachine。按提示完成盖/篮/水/开火。",
                    null),
                Eq("broth_station", "汤底工位",
                    "电磁炉、锅、料包、肉类与配菜交互物，调制可装碗的汤底。",
                    "需鸡汤就绪；番茄切配完成后方可加入公共配菜。",
                    null),
                Eq("tomato_station", "番茄切配台",
                    "完整番茄 → 操作台切配 → 切丁 → 配菜容器。非实时网格切割，状态切换驱动 Prefab 显隐。",
                    "对准番茄/台面按 [E] 推进状态。",
                    null),
                Eq("noodle_pot", "米线煮制锅炉",
                    "补水、装篮、煮制、升起网篮后装碗。",
                    "米线 IsNoodleReady 后对准出餐碗按 [E] 装碗；全流程默认要求汤底就绪。",
                    null),
                Eq("serving_bowl", "出餐碗",
                    "装碗终点。汤底 + 米线就绪后完成装碗即触发订单 Served。",
                    "全流程/考核需 BrothReady + NoodleReady + Served 才算 OrderCompleted。",
                    null),
            };
        }

        private static CognitionEntry Ing(string id, string name, string desc, string usage, string path)
        {
            return new CognitionEntry
            {
                category = CognitionCategory.Ingredient,
                id = id,
                displayName = name,
                description = desc,
                usageHint = usage,
                prefabAssetPath = path
            };
        }

        private static CognitionEntry Eq(string id, string name, string desc, string usage, string path)
        {
            return new CognitionEntry
            {
                category = CognitionCategory.Equipment,
                id = id,
                displayName = name,
                description = desc,
                usageHint = usage,
                prefabAssetPath = path
            };
        }
    }
}
