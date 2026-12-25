using UnityEngine;
using RestaurantVirtualTraining.Interaction;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    public sealed class CleanTarget : MonoBehaviour, IInteractable
    {
        internal ClosingShift Shift;
        internal Transform Visual;
        internal string Label;
        public void OnFocusEnter() {}
        public void OnFocusExit() {}
        public bool CanInteract()=>Shift.Accepts(this);
        public void Interact(){ if(CanInteract()) Shift.Use(this); }
        public string GetTargetName()=>Label;
        public string GetInteractionPrompt()=>"[E] "+(Shift.Next==this?Shift.Hint:Label);
    }
}
