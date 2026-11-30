using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class AccidentRoad : MonoBehaviour
{
    Transform player;
    Camera cam;
    readonly List<Material> materials = new List<Material>();
    readonly List<Bounds> obstacles = new List<Bounds>();
    bool oldFog;
    Color oldFogColor;
    FogMode oldFogMode;
    float oldDensity;
    bool fogApplied;
    public bool CanExit => player != null && player.position.z >= 12f;
    Material Make(Color color)
    {
        var shader=Shader.Find("Universal Render Pipeline/Lit");
        if(shader==null) shader=Shader.Find("Standard");
        var m=new Material(shader);m.color=color;materials.Add(m);return m;
    }
    GameObject Block(string label,Vector3 p,Vector3 size,Material m,bool solid=false,PrimitiveType type=PrimitiveType.Cube)
    {
        var o=GameObject.CreatePrimitive(type);o.name=label;o.transform.SetParent(transform,false);
        o.transform.localPosition=p;o.transform.localScale=size;o.GetComponent<Renderer>().sharedMaterial=m;
        if(solid)obstacles.Add(new Bounds(p,size+new Vector3(.65f,0,.65f)));
        return o;
    }
    public void Build()
    {
        var earth=Make(new Color(.35f,.24f,.16f));var asphalt=Make(new Color(.19f,.18f,.17f));
        var cream=Make(new Color(.65f,.55f,.39f));var bark=Make(new Color(.23f,.15f,.10f));
        var leaves=Make(new Color(.23f,.29f,.19f));var white=Make(new Color(.72f,.70f,.61f));
        var blue=Make(new Color(.12f,.22f,.39f));var black=Make(new Color(.09f,.08f,.07f));
        Block("Ground",new Vector3(0,-.25f,0),new Vector3(34,.4f,40),earth);
        Block("Road",new Vector3(0,-.04f,0),new Vector3(8,.12f,36),asphalt);
        for(int i=-16;i<=16;i+=4)Block("Road marking",new Vector3(0,.035f,i),new Vector3(.12f,.025f,1.6f),cream);
        for(int side=-1;side<=1;side+=2)
        {
            Block("Sidewalk",new Vector3(side*4.6f,.05f,0),new Vector3(1.2f,.2f,36),cream);
            for(int i=-16;i<=16;i+=4)
            {
                float x=side*(7+Mathf.Abs(Mathf.Sin(i*1.7f))*3);
                Block("Tree trunk",new Vector3(x,1.5f,i),new Vector3(.6f,3,.6f),bark,true);
                Block("Tree crown",new Vector3(x,3.6f,i),new Vector3(3,3.5f,3),leaves,false,PrimitiveType.Sphere);
            }
        }
        var van=Block("Overturned van",new Vector3(-2,.95f,-8),new Vector3(2.5f,1.8f,4.5f),white,true);
        van.transform.localRotation=Quaternion.Euler(0,0,90);
        for(int i=0;i<4;i++)Block("Wheel",new Vector3(-.95f,1.25f,-9.5f+i),new Vector3(.55f,.55f,.55f),black,false,PrimitiveType.Sphere);
        for(int i=0;i<7;i++)Block("Debris",new Vector3(Mathf.Sin(i*3.7f)*3,.2f,-5+i*2),new Vector3(.5f,.4f,.65f),bark,true);
        Block("Exit marker",new Vector3(3,.9f,13),new Vector3(.3f,1.8f,.3f),bark);
        Block("Aire Libre sign",new Vector3(3,1.9f,13),new Vector3(1.6f,.55f,.15f),cream);
        player=Block("Player prototype",new Vector3(2,.75f,-11),new Vector3(.65f,1.4f,.65f),blue,false,PrimitiveType.Capsule).transform;
        var c=new GameObject("Road camera");c.transform.SetParent(transform,false);cam=c.AddComponent<Camera>();
        cam.orthographic=true;cam.orthographicSize=8;cam.depth=10;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.65f,.40f,.23f);
        Follow();
    }
    void OnEnable(){oldFog=RenderSettings.fog;oldFogColor=RenderSettings.fogColor;oldFogMode=RenderSettings.fogMode;oldDensity=RenderSettings.fogDensity;RenderSettings.fog=true;RenderSettings.fogColor=new Color(.65f,.40f,.23f);RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.045f;fogApplied=true;}
    void OnDisable(){if(!fogApplied)return;RenderSettings.fog=oldFog;RenderSettings.fogColor=oldFogColor;RenderSettings.fogMode=oldFogMode;RenderSettings.fogDensity=oldDensity;fogApplied=false;}
    void OnDestroy(){foreach(var m in materials)if(m!=null)Destroy(m);}
    bool Free(Vector3 p){foreach(var b in obstacles)if(p.x>b.min.x&&p.x<b.max.x&&p.z>b.min.z&&p.z<b.max.z)return false;return true;}
    void Follow(){if(cam==null||player==null)return;cam.transform.position=player.position+new Vector3(9,13,-9);cam.transform.LookAt(player.position);}
    public void Move(Keyboard k)
    {
        if(player==null)return;
        var input=new Vector2((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0));
        var delta=(new Vector3(1,0,1)*input.x+new Vector3(-1,0,1)*input.y).normalized*Mathf.Min(1,input.magnitude)*3.5f*Time.deltaTime;
        var p=player.position;var q=p+new Vector3(delta.x,0,0);q.x=Mathf.Clamp(q.x,-5.5f,5.5f);if(Free(q))p=q;
        q=p+new Vector3(0,0,delta.z);q.z=Mathf.Clamp(q.z,-15,15);if(Free(q))p=q;player.position=p;Follow();
    }
}
