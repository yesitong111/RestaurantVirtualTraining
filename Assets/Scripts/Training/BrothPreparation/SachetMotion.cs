using UnityEngine;
using System.Collections;
using RestaurantVirtualTraining.Interaction;

namespace RestaurantVirtualTraining.Training.BrothPreparation
{
    public sealed class SachetMotion : MonoBehaviour, IInteractable
    {
        public BrothPreparationController broth;
        public BrothFlavorType flavor;
        public Transform packet, seal, pour, pot;
        public string label;
        private Vector3 home;
        private Quaternion facing;
        private void Awake(){
            home=packet.position;facing=packet.rotation;
            broth.OnTrainingReset+=Restore;Restore();
        }
        private void OnDestroy(){if(broth)broth.OnTrainingReset-=Restore;}
        private void Restore(){
            StopAllCoroutines();
            seal.localPosition=Vector3.up*.079f;seal.localRotation=Quaternion.identity;
            packet.SetPositionAndRotation(home,facing);packet.gameObject.SetActive(true);
            seal.gameObject.SetActive(true);pour.gameObject.SetActive(false);
        }
        public string GetTargetName()=>label;
        public string GetInteractionPrompt()=>"[E] 取出、撕开并倒入"+label;
        public bool CanInteract()=>broth&&broth.State==BrothPreparationState.AwaitSeasoning&&!broth.IsBusy;
        public void Interact(){
            if(!CanInteract()||!broth.BeginPacket(flavor))return;
            StartCoroutine(Pour());
        }
        private IEnumerator Pour(){
            var grab=pot.position+new Vector3(-.07f,.323f,0);
            for(float t=0;t<1;t+=Time.deltaTime/.59f){
                float u=Mathf.SmoothStep(0,1,t);
                packet.position=Vector3.Lerp(home,grab,u)+Vector3.up*(.125f*Mathf.Sin(Mathf.PI*u));
                yield return null;
            }
            packet.position=grab;
            for(float t=0;t<1;t+=Time.deltaTime/.32f){
                seal.localPosition=new Vector3(0,.079f+.037f*t,.12f*t);
                seal.localRotation=Quaternion.Euler(67*t,0,0);yield return null;
            }
            seal.gameObject.SetActive(false);
            for(float t=0;t<1;t+=Time.deltaTime/.42f){
                packet.rotation=Quaternion.Euler(0,0,-147*Mathf.SmoothStep(0,1,t))*facing;
                packet.position=Vector3.Lerp(grab,pot.position+Vector3.up*.241f,t);yield return null;
            }
            var lip=packet.TransformPoint(Vector3.up*.074f);
            var end=lip;end.y=pot.position.y;
            pour.position=(lip+end)*.5f;pour.localScale=new Vector3(.011f,(lip.y-end.y)/2,.011f);
            pour.gameObject.SetActive(true);
            yield return new WaitForSeconds(.56f);
            pour.gameObject.SetActive(false);packet.gameObject.SetActive(false);
            broth.FinishPacket(flavor);
        }
        public void OnFocusEnter(){}
        public void OnFocusExit(){}
    }
}
