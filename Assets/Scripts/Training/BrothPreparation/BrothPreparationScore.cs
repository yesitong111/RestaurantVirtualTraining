using System;
using System.Collections.Generic;
using UnityEngine;

namespace RestaurantVirtualTraining.Training.BrothPreparation
{
    /// <summary>
    /// 汤底调制考核预留数据，集中记录供岗位考核模块读取。
    /// </summary>
    [Serializable]
    public class BrothPreparationScore
    {
        public string orderId;
        public string orderDisplayName;
        public bool scoopedStock;
        public bool pouredStock;
        public bool choseCorrectSeasoning;
        public bool dicedTomatoReady;
        public bool addedSharedToppings;
        public bool choseCorrectMeat;
        public bool startedHeatInOrder;
        public bool completed;
        public float elapsedSeconds;
        public int errorCount;
        public readonly List<string> errorLog = new List<string>();

        public void Reset(BrothOrderDefinition order)
        {
            orderId = order != null ? order.OrderId : string.Empty;
            orderDisplayName = order != null ? order.DisplayName : string.Empty;
            scoopedStock = false;
            pouredStock = false;
            choseCorrectSeasoning = false;
            dicedTomatoReady = false;
            addedSharedToppings = false;
            choseCorrectMeat = false;
            startedHeatInOrder = false;
            completed = false;
            elapsedSeconds = 0f;
            errorCount = 0;
            errorLog.Clear();
        }

        public void RecordError(string message)
        {
            errorCount++;
            if (!string.IsNullOrEmpty(message))
                errorLog.Add($"[{Time.time:0.00}] {message}");
        }
    }
}
