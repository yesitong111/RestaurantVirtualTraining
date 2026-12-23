using System.Collections;
using System.IO;
using UnityEngine;
using RestaurantVirtualTraining.Training.Noodles.Serving;
using RestaurantVirtualTraining.UI.TrainingApp;

public class Practice
{
    const string FilePath="Temp/Practice052.txt";
    static void Check(string label,bool ok) => File.AppendAllText(FilePath,(ok?"PASS ":"FAIL ")+label+"\n");

    public static string Run()
    {
        if(!Application.isPlaying)return "Play first";
        File.WriteAllText(FilePath,"");
        var d=Object.FindAnyObjectByType<TicketDesk>();
        Time.timeScale=3;
        d.flow.StartCoroutine(Exercise(d));
        return "testing";
    }

    static IEnumerator Exercise(TicketDesk d)
    {
        var v=Object.FindAnyObjectByType<NoodleServingController>();
        var f=d.flow;
        var b=d.broth;
        var soup=b.PotVisual.transfer;
        Vector3 home=soup.pan.position;
        foreach(int i in new[]{0,1,2,0})
        {
            f.ShowMainMenu();
            f.OnClickStartTraining();
            f.OnSelectModule(TrainingModuleId.BrothPrep);
            f.OnSelectOrderIndex(i);
            d.stock.DebugForceStockReady();
            yield return null;
            var o=b.ActiveOrder;
            Check(o.DisplayName+" reset", !v.HasServedInBowl && !soup.bowlSurface.gameObject.activeSelf);
            Check("stock",b.TryPickupLadle() && b.TryScoopStock() && b.TryPourStock());
            Check("recipe",b.TrySelectSeasoning(o.RequiredFlavor) && b.TomatoDicing.DebugForceReady() &&
                b.TryAddSharedToppings() && b.TrySelectMeat(o.RequiredMeat) && b.TryStartHeating());
            yield return new WaitForSeconds(b.HeatDurationSeconds+.5f);
            f.RequestFinishFromHud();
            Check("block early finish",f.IsSessionActive && v.CanPourSoup && !v.HasServedInBowl);
            Check("single pour only",v.PourSoup() && !v.PourSoup());
            yield return new WaitForSeconds(2.5f);
            Check("pour in progress",soup.Pouring && !v.HasServedInBowl && soup.bowlSurface.gameObject.activeSelf);
            if(i==0 && File.ReadAllText(FilePath).Contains("麻辣"))
            {
                f.RestartSession();
                yield return null;
                Check("restart during pour",!soup.Pouring && !soup.bowlSurface.gameObject.activeSelf && soup.pan.position==home && !v.HasServedInBowl);
                f.ShowMainMenu();
                yield break;
            }
            yield return new WaitForSeconds(3.6f);
            Check("finish after return",soup.Finished && v.HasServedInBowl && f.LastPassed && !f.IsSessionActive &&
                soup.bowlSurface.gameObject.activeSelf && !soup.surface.gameObject.activeSelf && soup.pan.position==home);
        }
    }
}
