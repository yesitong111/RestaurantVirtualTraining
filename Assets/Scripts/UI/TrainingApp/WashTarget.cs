using UnityEngine;
using RestaurantVirtualTraining.Interaction;

namespace RestaurantVirtualTraining.UI.TrainingApp
{
    public sealed class WashTarget : MonoBehaviour, IInteractable
    {
        internal Dishwashing Station;
        internal Dishwashing.Place Place;
        internal Transform Visual;
        internal string Label;

        public void OnFocusEnter() { }
        public void OnFocusExit() { }
        public bool CanInteract() => Station && Station.Accepting;
        public void Interact() { if (CanInteract()) Station.Use(Place); }
        public string GetTargetName() => Label;
        public string GetInteractionPrompt() => "[E] " + (Station.Expected == Place ? Station.Hint : Label);
    }
}
