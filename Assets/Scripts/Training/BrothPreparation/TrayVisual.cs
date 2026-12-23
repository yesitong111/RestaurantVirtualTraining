using UnityEngine;
namespace RestaurantVirtualTraining.Training.BrothPreparation
{
    public class TrayVisual : MonoBehaviour
    {
        public BrothPreparationController broth;
        public GameObject vegetables, tomato;
        void OnEnable(){broth.OnStateChanged+=Show; Show(broth.State);}
        void OnDisable(){broth.OnStateChanged-=Show;}
        void Show(BrothPreparationState state){
            vegetables.SetActive(state<BrothPreparationState.AwaitMeat);
            if(state>=BrothPreparationState.AwaitMeat)tomato.SetActive(false);
        }
    }
}
