using UnityEngine;
namespace RestaurantVirtualTraining.Training.ChickenStock
{
    // 原设备的折页和外盖是同级网格。保留模型层级，由折页开度同步外盖、把手和命中区。
    public class StockLidLinkage : MonoBehaviour
    {
        public Transform outer, handle, hit;
        private Vector3 home, outerPos, handlePos, hitPos;
        private Quaternion outerRot, handleRot;
        void Awake(){
            home=transform.position;
            outerPos=outer.position; outerRot=outer.rotation;
            handlePos=handle.position; handleRot=handle.rotation;
            hitPos=hit.position;
        }
        void LateUpdate(){
            float t=Mathf.Clamp01(Quaternion.Angle(Quaternion.identity,transform.localRotation)/45f);
            var turn=Quaternion.AngleAxis(90*t,Vector3.forward);
            outer.SetPositionAndRotation(home+turn*(outerPos-home),turn*outerRot);
            handle.SetPositionAndRotation(home+turn*(handlePos-home),turn*handleRot);
            transform.position=home+new Vector3(-.474f*t,-.121f*t+.072f*Mathf.Sin(t*Mathf.PI),0);
            hit.position=Vector3.Lerp(hitPos,home+new Vector3(-.469f,.06f,0),t);
        }
    }
}
