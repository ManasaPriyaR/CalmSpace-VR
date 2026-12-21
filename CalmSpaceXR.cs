using UnityEngine;
using UnityEngine.XR;
using UnityEngine.Networking;
using System.Collections;

// Attach to an empty, unscaled object at the XR Origin's floor centre.
public class CalmSpaceXR : MonoBehaviour {
    [System.Serializable] public class Snapshot {
        public bool running;
        public int scene,level,hr,distress,size,speed,count,distance,dusk,pace;
    }
    const string Root="http://127.0.0.1:8765";
    Snapshot s=new Snapshot();
    GameObject stage;
    Transform lake,front,back,left,right;
    Transform[] bugs=new Transform[13];
    float last=-10, depth=1;
    int scene=-1;
    bool blocked,pressed;

    Transform Make(Vector3 p,Vector3 scale,Color color,PrimitiveType type=PrimitiveType.Cube) {
        var obj=GameObject.CreatePrimitive(type);
        Destroy(obj.GetComponent<Collider>());
        obj.transform.SetParent(stage.transform,false);
        obj.transform.localPosition=p;
        obj.transform.localScale=scale;
        var renderer=obj.GetComponent<Renderer>();
        var shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if(shader!=null) renderer.material=new Material(shader);
        renderer.material.color=color;
        return obj.transform;
    }
    void Build() {
        if(stage!=null) {stage.SetActive(false); Destroy(stage);}
        stage=new GameObject("CalmSpace environment");
        stage.transform.SetParent(transform,false);
        scene=s.scene;depth=1;
        var wood=new Color(.66f,.42f,.23f);
        var wall=new Color(.68f,.8f,.75f);
        if(scene!=2) Make(new Vector3(0,-.08f,0),new Vector3(scene==0?4:9,.15f,scene==0?4:9),scene==0?Color.gray:wood);
        if(scene==1){
            front=Make(Vector3.zero,new Vector3(9,3.5f,.1f),wall);
            back=Make(Vector3.zero,new Vector3(9,3.5f,.1f),wall);
            right=Make(Vector3.zero,new Vector3(.1f,3.5f,9),wall);
            left=Make(Vector3.zero,new Vector3(.1f,3.5f,9),wall);
            Make(new Vector3(0,3.45f,0),new Vector3(9,.1f,9),Color.white);
        }else{
            lake=Make(Vector3.zero,new Vector3(120,.1f,120),scene==0?Color.gray:new Color(.44f,.71f,.25f));
            if(scene==0){
                for(int k=-4;k<=4;k++)for(int m=-3;m<=3;m++){
                    if(k==0)continue;
                    float h=3+Mathf.Abs(Mathf.Sin(k*7+m*3))*15;
                    var tower=Make(new Vector3(k*11,h/2,m*13),new Vector3(8,h,9),new Color(.31f,.49f,.62f));
                    tower.SetParent(lake,true);
                    for(float y=1;y<h;y+=2.4f)
                        Make(new Vector3(k*11,y,m*13),new Vector3(8.05f,.62f,9.05f),new Color(.16f,.27f,.39f)).SetParent(lake,true);
                }
                for(int k=-1;k<=1;k+=2)
                    Make(new Vector3(k*1.92f,.48f,1.95f),new Vector3(.08f,.96f,.08f),Color.gray);
                Make(new Vector3(0,.96f,1.95f),new Vector3(4,.07f,.07f),Color.gray);
            }else{
                for(int k=0;k<55;k++){
                    float a=k*2.4f,r=2.5f+k%8;
                    Vector3 pos=new Vector3(r*Mathf.Sin(a),.3f+.2f*Mathf.Sin(k),r*Mathf.Cos(a));
                    Make(pos,new Vector3(.03f,pos.y*2,.03f),new Color(.12f,.44f,.09f));
                    Make(pos*1f+Vector3.up*pos.y,new Vector3(.32f,.21f,.29f),k%2==0?Color.white:Color.yellow,PrimitiveType.Sphere);
                }
                for(int i=0;i<bugs.Length;i++){
                    var bug=bugs[i]=Make(Vector3.zero,Vector3.one,Color.black,PrimitiveType.Sphere);
                    foreach(int side in new[]{-1,1}){
                        for(int k=0;k<2;k++){
                            var wing=Make(Vector3.zero,new Vector3(2.9f,.57f,.5f),i%3==0?new Color(1,.38f,.04f):Color.yellow,PrimitiveType.Sphere);
                            wing.SetParent(bug,false);
                            wing.localPosition=new Vector3(side*1.6f,k==0?.29f:-.23f,0);
                            wing.localRotation=Quaternion.Euler(0,0,side*(k==0?12:-10));
                        }
                    }
                }
            }
        }
    }
    IEnumerator Start(){
        Application.runInBackground=true;
        while(true){
            using(var req=UnityWebRequest.Get(Root+"/state")){
                req.timeout=2;
                yield return req.SendWebRequest();
                if(req.result==UnityWebRequest.Result.Success){
                    s=JsonUtility.FromJson<Snapshot>(req.downloadHandler.text);
                    last=Time.realtimeSinceStartup;
                    if(!s.running)blocked=false;
                }else s.running=false;
            }
            yield return new WaitForSecondsRealtime(.1f);
        }
    }
    IEnumerator SendStop(){
        using(var req=UnityWebRequest.Put(Root+"/stop","{}")){
            req.method="POST";req.timeout=2;
            req.SetRequestHeader("X-CalmSpace","controller");
            yield return req.SendWebRequest();
        }
    }
    bool Trigger(XRNode node){
        var device=InputDevices.GetDeviceAtXRNode(node);
        return device.TryGetFeatureValue(CommonUsages.triggerButton,out bool held)&&held;
    }
    void OnDisable(){if(stage!=null)stage.SetActive(false);}
    void Update(){
        bool down=Trigger(XRNode.LeftHand)||Trigger(XRNode.RightHand);
        if(down&&!pressed){
            blocked=true;StartCoroutine(SendStop());
            InputDevices.GetDeviceAtXRNode(XRNode.RightHand).SendHapticImpulse(0,.18f,.08f);
        }
        pressed=down;
        if(!s.running||blocked||down||Time.realtimeSinceStartup-last>1.5f){
            if(stage!=null)stage.SetActive(false);return;
        }
        if(s.scene!=scene)Build();
        stage.SetActive(true);
        depth=Mathf.MoveTowards(depth,s.level,Time.deltaTime*.7f);
        if(scene==1){
            float w=3.6f-depth*.58f+s.distance*.14f;
            front.localPosition=new Vector3(0,1.7f,w);back.localPosition=new Vector3(0,1.7f,-w);
            left.localPosition=new Vector3(-w,1.7f,0);right.localPosition=new Vector3(w,1.7f,0);
        }else lake.localPosition=Vector3.down*(scene==0?2+depth*5+depth*depth:.06f);
        if(scene==2)for(int i=0;i<bugs.Length;i++){
            bugs[i].gameObject.SetActive(i<Mathf.Max(1,s.count-3+2*(s.level-1)));
            float a=Time.time*s.speed*.24f+4*i;
            bugs[i].localPosition=new Vector3(Mathf.Sin(a)*(i==0?.32f:1.2f),1.45f+.35f*Mathf.Cos(2*a+i),s.distance*.4f+2.4f-depth*.55f+.25f*Mathf.Sin(Time.time*6.28f/s.pace));
            bugs[i].localScale=new Vector3(.04f,.14f,.05f)*(.86f+s.size*.29f);
            for(int j=0;j<4;j++)
                bugs[i].GetChild(j).localRotation=Quaternion.Euler(0,(j<2?-1:1)*32*Mathf.Sin(15*a),(j<2?-1:1)*(j%2==0?12:-10));
        }
    }
}
