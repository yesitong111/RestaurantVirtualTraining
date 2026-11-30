namespace RestaurantVirtualTraining.Interaction
{
    /// <summary>
    /// 通用可交互对象接口。所有可由玩家准星瞄准并通过交互键操作的设备部件或道具均应实现此接口。
    /// </summary>
    public interface IInteractable
    {
        /// <summary>获取当前目标的显示名称（例如 "Noodle Basket 01"）。</summary>
        string GetTargetName();

        /// <summary>获取当前状态下的操作提示文本（例如 "[E] Lift Basket"）。</summary>
        string GetInteractionPrompt();

        /// <summary>当前是否允许交互（例如动画播放中返回 false）。</summary>
        bool CanInteract();

        /// <summary>执行一次交互操作。</summary>
        void Interact();

        /// <summary>当玩家准星聚焦到此对象时调用（用于高亮提示）。</summary>
        void OnFocusEnter();

        /// <summary>当玩家准星离开此对象时调用（关闭高亮提示）。</summary>
        void OnFocusExit();
    }
}
