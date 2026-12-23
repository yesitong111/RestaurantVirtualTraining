using UnityEngine;
using System.Collections;
using RestaurantVirtualTraining.Interaction;

namespace RestaurantVirtualTraining.Training.ChickenStock
{
    // 盖子、姜和蒜独立命中。合盖完成后才提交香料准备步骤。
    public sealed class Infuser : MonoBehaviour, IInteractable
    {
        public enum Part { Lid, Ginger, Garlic, Scallion }
        public Part part;
        public Infuser box;
        public ChickenStockPreparationControllerV2 stock;
        public Transform hinge, ginger, garlic, scallion, container;
        private bool open, moving, hasGinger, hasGarlic, hasScallion;
        private Vector3 gingerStart, garlicStart, onionStart;
        private Transform gingerHome, garlicHome, onionHome;
        private void Awake()
        {
            if(part!=Part.Lid) return;
            box=this; onionHome=scallion.parent; onionStart=scallion.position;
            gingerStart=ginger.position; garlicStart=garlic.position;
            gingerHome=ginger.parent; garlicHome=garlic.parent;
            stock.OnTrainingReset+=ResetBox;
        }
        private void OnDestroy(){if(part==Part.Lid && stock) stock.OnTrainingReset-=ResetBox;}
        private void ResetBox()
        {
            StopAllCoroutines();
            open=moving=hasGinger=hasGarlic=hasScallion=false;
            scallion.SetParent(onionHome,true);scallion.position=onionStart;
            hinge.localRotation=Quaternion.identity;
            ginger.SetParent(gingerHome,true);garlic.SetParent(garlicHome,true);
            ginger.position=gingerStart; garlic.position=garlicStart;
        }
        public Part NextPart => !open || moving ? Part.Lid :
            !hasGinger ? Part.Ginger : !hasGarlic ? Part.Garlic : !hasScallion ? Part.Scallion : Part.Lid;

        public string Hint => !open ? "打开香料盒" : !hasGinger && !hasGarlic ? "分别装入姜、蒜和大葱" :
            !hasGinger ? "放入生姜" : !hasGarlic ? "放入大蒜" : !hasScallion ? "放入大葱" : "合上香料盒";
        public string GetTargetName()=>part==Part.Lid?"香料盒":part==Part.Ginger?"生姜":part==Part.Garlic?"大蒜":"大葱";
        public string GetInteractionPrompt()=> "[E] "+(part==Part.Lid?(box.stock.State==ChickenStockStateV2.AromaticsPrepared?"浸入汤槽":box.Hint):"放入"+GetTargetName());
        public bool CanInteract()
        {
            if(!box || box.moving || !box.stock || box.stock.IsBusy) return false;
            if(box.stock.State==ChickenStockStateV2.AromaticsPrepared)return part==Part.Lid;
            if(box.stock.State!=ChickenStockStateV2.ChickenLoaded)return false;
            return part==Part.Lid || (box.open && (part==Part.Ginger?!box.hasGinger:part==Part.Garlic?!box.hasGarlic:!box.hasScallion));
        }
        public void Interact()
        {
            if(!CanInteract())return;
            if(box.stock.State==ChickenStockStateV2.AromaticsPrepared){box.stock.TryPlaceBasket();return;}
            if(part==Part.Lid && box.open && !(box.hasGinger&&box.hasGarlic&&box.hasScallion)){
                box.stock.ShowError(box.Hint);return;
            }
            box.StartCoroutine(box.Move(part));
        }
        private IEnumerator Move(Part action)
        {
            moving=true;
            var item=action==Part.Ginger?ginger:action==Part.Garlic?garlic:scallion;
            var start=item.position;
            var end=container.TransformPoint(new Vector3(action==Part.Scallion?.034f:-.015f,.024f,action==Part.Ginger?-.027f:action==Part.Garlic?.026f:0));
            for(float t=0;t<1;t+=Time.deltaTime/.44f){
                float u=Mathf.SmoothStep(0,1,t);
                if(action==Part.Lid)hinge.localRotation=Quaternion.Euler(0,0,-105*(open?1-u:u));
                else item.position=Vector3.Lerp(start,end,u)+Vector3.up*(.107f*Mathf.Sin(u*Mathf.PI));
                yield return null;
            }
            if(action==Part.Lid){
                open=!open;hinge.localRotation=Quaternion.Euler(0,0,open?-105:0);
                if(!open)stock.TryPrepareAromatics();
            }else{
                item.position=end;item.SetParent(container,true);
                if(action==Part.Ginger)hasGinger=true;else if(action==Part.Garlic)hasGarlic=true;else hasScallion=true;
            }
            moving=false;
        }
        public void OnFocusEnter(){}
        public void OnFocusExit(){}
    }
}
