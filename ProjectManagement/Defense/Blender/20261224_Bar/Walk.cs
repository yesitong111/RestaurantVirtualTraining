using System.Collections;
using System.Linq;
using UnityEngine;
using RestaurantVirtualTraining.UI.TrainingApp;
var cc=GameObject.Find("Player").GetComponent<CharacterController>();
var desk=Object.FindAnyObjectByType<TicketDesk>();
var fabric=GameObject.Find("Staff fabric").GetComponentsInChildren<MeshFilter>();
var path="Temp/Walk.txt";
System.IO.File.WriteAllText(path,"");
void Log(string s) => System.IO.File.AppendAllText(path,s+"\n");
float Gap() => fabric.Sum(f=>f.sharedMesh.vertices.Where(v=>v.y<1.78f).Min(v=>Mathf.Abs(v.x)));
IEnumerator Walk()
{
    var start=cc.transform.position;
    var initial=Time.timeScale;
    Time.timeScale=1;
    cc.enabled=false;
    cc.transform.position=new Vector3(2.26f,.1f,-4.55f);
    cc.enabled=true;
    bool pass=true;
    foreach(var p in new[]{new Vector2(2.26f,-1.42f),new Vector2(1.16f,-1.42f),new Vector2(-.32f,-1.42f),new Vector2(-.32f,-3.28f),new Vector2(-.32f,-1.42f),new Vector2(1.16f,-1.42f),new Vector2(2.26f,-1.42f),new Vector2(2.26f,-4.55f)})
    {
        float end=Time.time+4;
        float dist=0;
        while(Time.time<end)
        {
            Vector3 delta=new Vector3(p.x-cc.transform.position.x,0,p.y-cc.transform.position.z);
            dist=delta.magnitude;
            if(dist<.025f)break;
            cc.Move(Vector3.ClampMagnitude(delta,Time.deltaTime*2.2f)+Vector3.down*Time.deltaTime);
            yield return null;
        }
        var gap=Gap();
        Log(cc.transform.position.ToString("F3")+" error="+dist+" gap="+gap);
        if(dist>.025f || (p.x==1.16f && gap<2*cc.radius))pass=false;
    }
    yield return new WaitForSeconds(1.2f);
    pass &= Gap()<.02f;
    Log("Closed gap="+Gap());
    Log(pass?"PASS":"FAIL");
    cc.enabled=false;
    cc.transform.position=start;
    cc.enabled=true;
    Time.timeScale=initial;
}
desk.StartCoroutine(Walk());
