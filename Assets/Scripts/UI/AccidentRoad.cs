using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class AccidentRoad : MonoBehaviour
{
    Transform player;
    GameObject supply, creature;
    public bool NearSupply => supply != null && player != null && Vector3.Distance(player.position,supply.transform.position)<1.8f;
    public bool TakeSupply(){if(!NearSupply)return false;Destroy(supply);supply=null;return true;}
    readonly List<GameObject> loot=new List<GameObject>();
    readonly List<int> lootTypes=new List<int>();
    Light flashlight;
    public void SetFlashlight(bool on){if(flashlight!=null)flashlight.enabled=on;}
    AudioSource whisperAudio, branchAudio;
    GameObject apparition;
    float nextScare=12f, apparitionTime, hallucinationFlicker;
    AudioSource scareDrone;
    void BuildPsychologicalEvents(){
        int style=EnemyStyle;
        string label=style==2?"Distant crash":style==3?"Branch snap":style==4?"Door slam":style==5?"Medical trolley rattle":style==6?"Pipe knock":style==7?"Stone scrape":"Ritual echo";
        whisperAudio=Sound(gameObject,NoiseClip("Distant whisper texture",2.2f,1),.30f,false,0);
        branchAudio=Sound(gameObject,NoiseClip(label,style>=7?.85f:.32f,2),.48f,false,0);
        branchAudio.pitch=style==6?.65f:style==5?1.35f:style>=7?.55f:1;
        scareDrone=Sound(gameObject,NoiseClip("Unnatural resonance",2.6f,1),.32f,false,0);scareDrone.pitch=style>=7?.5f:.75f;
        apparition=new GameObject("Psychological apparition");apparition.transform.SetParent(transform,false);
        var shadow=Make(style>=7?new Color(.12f,.045f,.035f):new Color(.045f,.05f,.045f));
        Part(apparition.transform,"Silhouette body",new Vector3(0,.9f,0),new Vector3(.35f,1.4f,.22f),shadow);
        Part(apparition.transform,"Silhouette head",new Vector3(0,1.75f,0),new Vector3(.28f,.35f,.25f),shadow);
        foreach(var c in apparition.GetComponentsInChildren<Collider>()){c.enabled=false;Destroy(c);}
        apparition.SetActive(false);
    }
    void ClearPsychologicalEvents(){
        if(apparition!=null)apparition.SetActive(false);apparitionTime=hallucinationFlicker=0;
        if(whisperAudio!=null)whisperAudio.Stop();if(branchAudio!=null)branchAudio.Stop();if(scareDrone!=null)scareDrone.Stop();
    }
    public int ScareCount {get;private set;}
    public bool NearSurvivor=>Forest&&player!=null&&Vector3.Distance(player.position,new Vector3(4,0,-4))<1.8f;
    Vector3 CampSpot=>Village?new Vector3(0,0,-13):Forest?new Vector3(-4,0,2.5f):new Vector3(0,0,-13);
    public bool NearShelter=>player!=null&&Vector3.Distance(player.position,CampSpot)<1.6f;
    public void TickAtmosphere(float battery,float sanity)
    {scoreSanity=Mathf.Clamp(sanity,0,100);
        if(combatView||player==null)return;
        float dt=Time.deltaTime;
        if(flashlight!=null){flashlight.intensity=(Forest?.85f:.35f)*Mathf.Lerp(.45f,1,Mathf.Clamp01(battery/20f));if(battery<15)flashlight.intensity*=.65f+.35f*Mathf.Abs(Mathf.Sin(Time.time*31));}
        if(NearShelter){ClearPsychologicalEvents();nextScare=Mathf.Max(nextScare,8);return;}
        if(apparitionTime>0){apparitionTime-=dt;if(apparitionTime<=0&&apparition!=null)apparition.SetActive(false);}
        if(hallucinationFlicker>0){hallucinationFlicker-=dt;if(flashlight!=null)flashlight.intensity*=.55f+.45f*Mathf.Abs(Mathf.Sin(Time.time*18));}
        nextScare-=dt;if(nextScare>0)return;
        nextScare=Random.Range(24f,42f)*Mathf.Lerp(.55f,1.3f,Mathf.Clamp01(sanity/100f));
        int eventId=sanity>=75?Random.Range(0,2):sanity>=35?Random.Range(0,4):Random.Range(2,5);
        if(eventId==0){if(whisperAudio!=null)whisperAudio.Play();}
        else if(eventId==1){if(branchAudio!=null)branchAudio.Play();}
        else if(eventId==2&&apparition!=null){
            Vector3 p=player.position+new Vector3(Random.value<.5f?-2.5f:2.5f,0,3);
            p.x=Mathf.Clamp(p.x,-5,5);p.z=Mathf.Clamp(p.z,-14,14);
            if(!Free(p)){if(scareDrone!=null)scareDrone.Play();}
            else{apparition.transform.position=p;apparition.SetActive(true);apparitionTime=sanity<35?1.8f:1.1f;}
        }else if(eventId==3){hallucinationFlicker=1.2f;if(scareDrone!=null)scareDrone.Play();}
        else if(scareDrone!=null)scareDrone.Play();
        if(sanity<75)ScareCount++;
    }
    void SpawnLoot(int type,Vector3 p){var o=Block("Supply "+type,p,new Vector3(.42f,.22f,.42f),Make(type==0?Color.white:type==4?Color.yellow:new Color(.45f,.45f,.42f)));loot.Add(o);lootTypes.Add(type);}
    public void DropItem(int type){if(player!=null)SpawnLoot(type,player.position+player.forward*.65f+Vector3.up*.15f);}
    public int CollectItem(){if(TakeSupply())return 1;for(int i=0;i<loot.Count;i++){if(Vector3.Distance(player.position,loot[i].transform.position)<1.8f){int type=lootTypes[i];Destroy(loot[i]);loot.RemoveAt(i);lootTypes.RemoveAt(i);return type;}}return -1;}
    readonly List<int> corpseLoot=new List<int>();
    bool searched;
    public bool NearCorpse=>defeated&&creature!=null&&player!=null&&Vector3.Distance(player.position,creature.transform.position)<2f;
    public bool ActiveEncounter=>engaged;
    public int CorpseCount=>corpseLoot.Count;
    public int CorpseItem(int index)=>index>=0&&index<corpseLoot.Count?corpseLoot[index]:-1;
    public int TakeCorpseItem(int index){if(!NearCorpse||index<0||index>=corpseLoot.Count)return -1;int item=corpseLoot[index];corpseLoot.RemoveAt(index);return item;}
    public void SearchCorpse(bool hard){if(!NearCorpse||searched)return;searched=true;if(Random.value<(hard?.35f:.65f))corpseLoot.Add(0);if(Random.value<(hard?.15f:.35f))corpseLoot.Add(1);if(Random.value<(hard?.05f:.15f))corpseLoot.Add(2);}
    bool lunging, defeated, engaged;
    float lungeTime, fallTime;
    Vector3 lungeStart;
    enum EnemyState { Patrol, Investigate, Chase, Search }
    EnemyState enemyState;
    Vector3 patrolOrigin,lastKnown;
    bool patrolReady, sneaking;
    float noiseRadius, searchTime, escapeGrace;
    int patrolIndex;
    public string AlertState=>defeated?"":escapeGrace>0?"Patrol":enemyState.ToString();
    bool ClearSight(Vector3 a,Vector3 b){
        float d=Vector3.Distance(a,b);int steps=Mathf.Max(1,Mathf.CeilToInt(d/.15f));
        for(int i=1;i<steps;i++)if(!Free(Vector3.Lerp(a,b,(float)i/steps)))return false;
        return true;
    }
    bool StepEnemy(Vector3 target,float speed){
        Vector3 p=creature.transform.position;target.y=p.y;
        Vector3 dir=target-p;if(dir.sqrMagnitude<.04f)return false;
        Vector3 step=dir.normalized*Mathf.Min(dir.magnitude,speed*Time.deltaTime);
        for(int i=0;i<7;i++){
            float angle=i==0?0:((i+1)/2)*45*(i%2==1?1:-1);
            Vector3 q=p+Quaternion.Euler(0,angle,0)*step;
            if(Mathf.Abs(q.x)>5.5f||Mathf.Abs(q.z)>14.5f||!Free(q))continue;
            creature.transform.position=q;creature.transform.rotation=Quaternion.LookRotation(q-p);return true;
        }
        return false;
    }
    int EnemyStyle=>Expansion>=5?Expansion:Village?4:Forest?3:2;
    float ambushWait;
    bool FlashlightHits(Vector3 p){
        if(flashlight==null||!flashlight.enabled)return false;
        Vector3 delta=p+Vector3.up*.8f-flashlight.transform.position;
        return delta.magnitude<flashlight.range&&Vector3.Angle(flashlight.transform.forward,delta)<flashlight.spotAngle*.5f&&ClearSight(player.position,p);
    }
    public bool Encounter(){
        if(creature==null||player==null)return false;
        if(defeated){fallTime=Mathf.Min(1,fallTime+Time.deltaTime*2);creature.transform.rotation=Quaternion.Euler(0,creature.transform.eulerAngles.y,fallTime*90);return false;}
        if(engaged)return false;
        if(NearShelter){lunging=false;enemyState=EnemyState.Patrol;escapeGrace=2;return false;}
        Vector3 p=creature.transform.position,target=player.position;
        if(!patrolReady){patrolOrigin=p;patrolReady=true;}
        float distance=Vector3.Distance(p,target);
        int style=EnemyStyle;
        float sight=style==4?9:style==6?4:style==7?5:style==8?10:7;
        float hearing=style==6?1.65f:style==3?1.35f:style==7?.65f:1f;
        float pursuit=style==3?3.1f:style==6?3.3f:style==7?1.55f:style==8?2.8f:2.4f;
        float memory=style==6?8:style==4?6:style==7?3:4;
        bool lit=FlashlightHits(p);
        if(lit&&style==5&&distance>1.5f){lunging=false;enemyState=EnemyState.Search;lastKnown=target;searchTime=memory;AnimateCreature(false);creature.transform.rotation=Quaternion.LookRotation(new Vector3(target.x-p.x,0,target.z-p.z));return false;}
        if(lunging){
            lungeTime+=Time.deltaTime;AnimateCreature(true);
            if(distance>1.8f||!ClearSight(p,target)){lunging=false;return false;}
            if(lungeTime>=(style==7?.65f:style==6?.22f:.35f)){lunging=false;engaged=true;return true;}return false;
        }
        escapeGrace=Mathf.Max(0,escapeGrace-Time.deltaTime);
        bool visible=escapeGrace<=0&&distance<=(sneaking?sight*.5f:sight)&&(distance<1.3f||Vector3.Angle(creature.transform.forward,target-p)<(style==4?75:55))&&ClearSight(p,target);
        bool heard=escapeGrace<=0&&distance<=noiseRadius*hearing&&noiseRadius>0;
        if(lit&&(style==4||style==8)&&escapeGrace<=0)visible=true;
        if(visible){enemyState=EnemyState.Chase;lastKnown=target;searchTime=memory;}
        else if(heard){lastKnown=target;searchTime=memory;if(enemyState!=EnemyState.Chase)enemyState=EnemyState.Investigate;}
        else if(enemyState==EnemyState.Chase){enemyState=EnemyState.Search;searchTime=memory;}
        if((style==3||style==6)&&enemyState==EnemyState.Investigate&&distance>2&&distance<5){
            ambushWait+=Time.deltaTime;
            if(ambushWait<1.1f){AnimateCreature(false);return false;}
            enemyState=EnemyState.Chase;ambushWait=0;
        }else ambushWait=0;
        bool walking=false;
        if(enemyState==EnemyState.Patrol){
            Vector3 waypoint=patrolOrigin+new Vector3(patrolIndex%2==0?1.5f:-1.5f,0,patrolIndex<2?-2:2);
            if(!Free(waypoint)||Vector3.Distance(p,waypoint)<.35f)patrolIndex=(patrolIndex+1)%4;
            else walking=StepEnemy(waypoint,style==7?.45f:style==4?1.1f:.8f);
        }else{
            walking=StepEnemy(lastKnown,enemyState==EnemyState.Chase?pursuit:style==6?1.6f:1.2f);
            if(!visible&&!heard){searchTime-=Time.deltaTime;if(Vector3.Distance(p,lastKnown)<.4f)creature.transform.Rotate(0,90*Time.deltaTime,0);if(searchTime<=0)enemyState=EnemyState.Patrol;}
        }
        AnimateCreature(walking);if(breathAudio!=null)breathAudio.pitch=enemyState==EnemyState.Chase?1.3f:.85f;
        if(escapeGrace<=0&&distance<=1.2f&&ClearSight(p,target)){lunging=true;lungeTime=0;lungeStart=p;}
        return false;
    }
    Vector3 creatureShape=Vector3.one;
    bool specialMotion;
    void CustomizeCreature(){
        int style=Expansion>=5?Expansion:Village?4:Forest?3:2;
        creatureShape=style==3?new Vector3(1.25f,.78f,1.35f):style==5?new Vector3(.75f,1.2f,.85f):style==6?new Vector3(1.25f,.68f,1.35f):style==7?new Vector3(1.25f,1.15f,1.15f):style==8?new Vector3(1.3f,1.35f,1.2f):Vector3.one;
        Color tint=style==3?new Color(.25f,.30f,.17f):style==4?new Color(.36f,.29f,.20f):style==5?new Color(.43f,.48f,.45f):style==6?new Color(.17f,.23f,.26f):style>=7?new Color(.39f,.31f,.22f):new Color(.45f,.22f,.14f);
        var body=Make(tint);var accent=Make(style==8?new Color(.8f,.22f,.08f):style==5?new Color(.48f,.65f,.49f):new Color(.64f,.49f,.25f));
        foreach(Transform limb in creature.transform)if(limb.name=="Hunched torso"||limb.name=="Long upper arm"||limb.name=="Long forearm"||limb.name=="Bent leg")limb.GetComponent<Renderer>().sharedMaterial=body;
        for(int side=-1;side<=1;side+=2){
            if(style==3||style==6){var spike=Part(creature.transform,"Dorsal spike",new Vector3(side*.23f,1.48f,-.16f),new Vector3(.12f,.48f,.13f),accent);spike.transform.localRotation=Quaternion.Euler(-35,0,side*25);}
            if(style==4||style>=7)Part(creature.transform,"Shoulder armor",new Vector3(side*.45f,1.38f,.04f),new Vector3(.36f,.26f,.4f),accent);
            if(style==5)Part(creature.transform,"Tattered shroud",new Vector3(side*.25f,.72f,.27f),new Vector3(.19f,.95f,.05f),accent);
            if(style==8){var horn=Part(creature.transform,"Solar horn",new Vector3(side*.28f,2.05f,.18f),new Vector3(.15f,.55f,.18f),accent);horn.transform.localRotation=Quaternion.Euler(0,0,-side*25);}
        }
        var darkDetail=Make(new Color(.10f,.09f,.075f));
        for(int side=-1;side<=1;side+=2){
            if(style==2||style==3||style==6){
                for(int j=0;j<3;j++){var claw=Part(creature.transform,"Claw",new Vector3(side*(.49f+j*.055f),.39f,.18f),new Vector3(.045f,.23f,.055f),accent);claw.transform.localRotation=Quaternion.Euler(-20,0,side*12);}
                for(int j=0;j<3;j++)Part(creature.transform,"Exposed rib",new Vector3(side*.19f,1.03f+j*.14f,.30f),new Vector3(.25f,.055f,.07f),darkDetail);
            }
            if(style==4||style==7||style==8)for(int j=0;j<3;j++)Part(creature.transform,"Ritual armor plate",new Vector3(side*.29f,.72f+j*.19f,.29f),new Vector3(.24f,.14f,.10f),accent);
            if(style==5)for(int j=0;j<3;j++){var strip=Part(creature.transform,"Loose shroud strip",new Vector3(side*(.16f+j*.09f),.45f,.31f),new Vector3(.065f,.55f+j*.08f,.035f),body);strip.transform.localRotation=Quaternion.Euler(0,0,side*8);}
        }
        if(style==8)for(int j=0;j<12;j++){float a=j*Mathf.PI/6;var ray=Part(creature.transform,"Solar crown ray",new Vector3(Mathf.Sin(a)*.53f,1.85f+Mathf.Cos(a)*.53f,-.20f),new Vector3(.10f,.30f,.12f),accent);ray.transform.localRotation=Quaternion.Euler(0,0,-a*Mathf.Rad2Deg);}
        creature.transform.localScale=creatureShape;
    }
    void AnimateCreature(bool walking)
    {
        float t=Time.time;
        float cadence=EnemyStyle==6?12:EnemyStyle>=7?4:EnemyStyle==3?10:8;
        creature.transform.localScale=Vector3.Scale(regularCreature!=null?Vector3.one:creatureShape,new Vector3(1,1+Mathf.Sin(t*(walking?8:2.4f))*(walking?.035f:.018f),1));
        int arm=0,leg=0;
        foreach(Transform part in creature.transform)
        {
            if(part.name=="Long upper arm"){int side=arm++==0?-1:1;part.localRotation=Quaternion.Euler(-15+(walking?Mathf.Sin(t*cadence)*20*side:Mathf.Sin(t*2)*4),0,side*12);}
            if(part.name=="Bent leg"){int side=leg++==0?-1:1;part.localRotation=Quaternion.Euler(walking?Mathf.Sin(t*cadence)*22*side:0,0,0);}
            if(part.name=="Loose shroud strip")part.localRotation=Quaternion.Euler(Mathf.Sin(t*3+part.localPosition.x*8)*14,0,0);
        }
    }
#if UNITY_EDITOR
    public void StartDeveloperEncounter(){if(creature==null)return;defeated=false;engaged=true;lunging=false;}
#endif
    public void RestoreDefeatedEncounter(){if(creature==null)return;engaged=false;defeated=true;searched=true;corpseLoot.Clear();fallTime=1;creature.transform.rotation=Quaternion.Euler(0,creature.transform.eulerAngles.y,90);if(breathAudio!=null)breathAudio.Stop();}
    public void ResolveEncounter(bool victory)
    {
        if(!engaged||creature==null)return;
        engaged=false;defeated=victory;fallTime=0;if(victory&&breathAudio!=null)breathAudio.Stop();
        if(!victory&&player!=null){escapeGrace=5;enemyState=EnemyState.Patrol;lunging=false;var p=player.position;p.z=Mathf.Clamp(p.z-4,-15,15);p.x=0;if(Free(p))player.position=p;}
    }
    AudioSource windAudio, breathAudio, stepAudio;
    readonly List<AudioClip> generatedAudio=new List<AudioClip>();
    float nextStep;
    AudioClip NoiseClip(string label,float duration,int kind)
    {
        const int rate=22050;int count=Mathf.RoundToInt(rate*duration);var samples=new float[count];var rng=new System.Random(41+kind);float smooth=0;
        for(int i=0;i<count;i++){float t=(float)i/rate;float n=(float)(rng.NextDouble()*2-1);smooth=Mathf.Lerp(smooth,n,kind==0?.018f:.12f);float env=kind==0?.55f+.35f*Mathf.Sin(t*2*Mathf.PI/duration):kind==1?Mathf.Pow(Mathf.Sin(Mathf.PI*t/duration),2):Mathf.Exp(-t*22)*Mathf.Min(1,t*180);samples[i]=smooth*env*.65f;}
        var clip=AudioClip.Create(label,count,1,rate,false);clip.SetData(samples,0);generatedAudio.Add(clip);return clip;
    }
    AudioSource Sound(GameObject host,AudioClip clip,float volume,bool loop,float spatial)
    {
        var a=host.AddComponent<AudioSource>();a.clip=clip;a.volume=volume;a.loop=loop;a.spatialBlend=spatial;a.minDistance=1;a.maxDistance=12;a.rolloffMode=AudioRolloffMode.Linear;a.playOnAwake=false;return a;
    }
    AudioSource zoneScore;
    float scoreSanity=100;
    AudioClip MakeZoneScore(){
        const int rate=22050,seconds=16;int count=rate*seconds;var samples=new float[count];
        int style=EnemyStyle;float root=style==2?55:style==3?49:style==4?65.406f:style==5?58.27f:style==6?41.203f:style==7?73.416f:55;
        // Integer cycle counts keep the synthesized ambience seamless.
        float f=Mathf.Round(root*seconds)/seconds;
        for(int i=0;i<count;i++){
            float t=(float)i/rate,p=2*Mathf.PI*t;
            float swell=.55f+.25f*Mathf.Sin(p/seconds);
            float interval=style==5||style==8?1.4142f:style==7?1.5f:1.125f;
            float second=Mathf.Round(f*interval*seconds)/seconds;
            float pulse=.5f+.5f*Mathf.Cos(p*(style>=7?.5f:.25f));
            samples[i]=swell*(.16f*Mathf.Sin(p*f)+.075f*Mathf.Sin(p*second)+.035f*pulse*Mathf.Sin(p*f*2));
        }
        var clip=AudioClip.Create("Zone score "+style,count,1,rate,false);clip.SetData(samples,0);generatedAudio.Add(clip);return clip;
    }
    void SetupAudio()
    {
        windAudio=Sound(gameObject,NoiseClip("Road wind",8,0),.24f,true,0);windAudio.Play();
        breathAudio=Sound(creature,NoiseClip("Creature breath",2.4f,1),.65f,true,1);breathAudio.Play();
        stepAudio=Sound(player.gameObject,NoiseClip("Surface step "+EnemyStyle,.22f,2),.45f,false,0);stepAudio.pitch=EnemyStyle==3?.75f:EnemyStyle==5?1.25f:EnemyStyle==6?.85f:1f;
        zoneScore=Sound(gameObject,MakeZoneScore(),.25f,true,0);zoneScore.Play();
    }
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
    GameObject Part(Transform parent,string name,Vector3 p,Vector3 size,Material m,PrimitiveType type=PrimitiveType.Cube)
    {
        var o=Block(name,Vector3.zero,size,m,false,type);o.transform.SetParent(parent,false);o.transform.localPosition=p;return o;
    }
    void Branch(Vector3 a,Vector3 b,float width,Material m)
    {
        var o=Block("Dry branch",(a+b)*.5f,new Vector3(width,Vector3.Distance(a,b),width),m);
        o.transform.rotation=Quaternion.FromToRotation(Vector3.up,b-a);
    }
    void Vehicle(Vector3 p,bool overturned,Material body,Material glass,Material tire,Material trim)
    {
        var pivot=new GameObject(overturned?"Overturned combi":"Abandoned car").transform;
        pivot.SetParent(transform,false);pivot.localPosition=p;
        float length=overturned?4.6f:3.4f;
        Part(pivot,"Body",new Vector3(0,.65f,0),new Vector3(1.9f,.85f,length),body);
        Part(pivot,"Cabin",new Vector3(0,1.3f,-.25f),new Vector3(1.7f,.65f,length-.8f),body);
        Part(pivot,"Windshield",new Vector3(0,1.32f,-length*.5f+.37f),new Vector3(1.45f,.48f,.06f),glass);
        for(int side=-1;side<=1;side+=2)
        {
            for(int j=0;j<3;j++)Part(pivot,"Side window",new Vector3(side*.86f,1.32f,-1.05f+j*.85f),new Vector3(.035f,.45f,.68f),glass);
            for(int j=-1;j<=1;j+=2){var wheel=Part(pivot,"Wheel",new Vector3(side*.94f,.38f,j*(length*.32f)),new Vector3(.66f,.18f,.66f),tire,PrimitiveType.Cylinder);wheel.transform.localRotation=Quaternion.Euler(0,0,90);}
        }
        for(int j=-1;j<=1;j+=2)Part(pivot,"Bumper",new Vector3(0,.42f,j*length*.5f),new Vector3(1.95f,.2f,.16f),trim);
        if(overturned)pivot.localRotation=Quaternion.Euler(0,0,90);
        obstacles.Add(new Bounds(p,new Vector3(2.8f,3,length+.65f)));
    }
    Transform leftLeg,rightLeg;
    Animator playerAnimator; readonly Animator[] allyAnimators=new Animator[4];
    Animator AttachModel(Transform parent,string name){var prefab=Resources.Load<GameObject>("QuintoSolCharacters/"+name);if(prefab==null)return null;var model=Instantiate(prefab,parent,false);model.transform.localPosition=Vector3.zero;foreach(var importedLight in model.GetComponentsInChildren<Light>(true))importedLight.enabled=false;foreach(var importedCamera in model.GetComponentsInChildren<Camera>(true))importedCamera.enabled=false;return model.GetComponent<Animator>();}
    void PlayModel(Animator a,string state,bool restart=false){if(a==null||!a.isActiveAndEnabled||a.runtimeAnimatorController==null)return;int hash=Animator.StringToHash(state);if(a.HasState(0,hash)&&(restart||a.GetCurrentAnimatorStateInfo(0).shortNameHash!=hash))a.Play(hash,0,0);}

    void BuildPlayer(Vector3 p,Material blue,Material green,Material denim,Material skin,Material black)
    {
        player=new GameObject("Low poly protagonist").transform;player.SetParent(transform,false);player.localPosition=p;
        playerAnimator=AttachModel(player,"Protagonista");if(playerAnimator!=null)return;
        Part(player,"Jacket",new Vector3(0,.94f,0),new Vector3(.48f,.58f,.29f),blue);
        Part(player,"Green shirt",new Vector3(0,.94f,.155f),new Vector3(.22f,.43f,.035f),green);
        Part(player,"Head",new Vector3(0,1.42f,0),new Vector3(.34f,.37f,.32f),skin);
        Part(player,"Hair",new Vector3(0,1.62f,-.035f),new Vector3(.38f,.16f,.36f),black);
        Part(player,"Shoulder bag",new Vector3(.29f,.77f,-.10f),new Vector3(.25f,.30f,.20f),green);
        for(int i=-1;i<=1;i+=2)
        {
            Part(player,"Sleeve",new Vector3(i*.31f,.94f,0),new Vector3(.15f,.49f,.17f),blue);
            var leg=Part(player,"Jeans",new Vector3(i*.13f,.35f,0),new Vector3(.20f,.62f,.22f),denim).transform;
            Part(leg,"Shoe",new Vector3(0,-.46f,.23f),new Vector3(1.1f,.19f,1.5f),black);
            if(i<0)leftLeg=leg;else rightLeg=leg;
        }
    }
    public bool Forest {get;private set;}
    public bool NearNote=>Forest&&player!=null&&Vector3.Distance(player.position,new Vector3(-3,0,2))<2f;
    public bool NearAltar=>Forest&&player!=null&&Vector3.Distance(player.position,new Vector3(3,0,9))<2f;
    public bool Village {get;private set;}
    GameObject villageKey,churchDoor;
    public bool NearVillageKey=>Village&&villageKey!=null&&player!=null&&Vector3.Distance(player.position,villageKey.transform.position)<1.6f;
    public bool NearWorkbench=>Village&&player!=null&&Vector3.Distance(player.position,new Vector3(0,0,-8))<1.7f;
    public bool NearDrawer=>Village&&player!=null&&Vector3.Distance(player.position,new Vector3(4,0,-6))<1.6f;
    public bool NearDocument=>Village&&player!=null&&Vector3.Distance(player.position,new Vector3(-4,0,0))<1.6f;
    public bool NearTablet=>Village&&player!=null&&Vector3.Distance(player.position,new Vector3(0,0,13))<1.6f;
    public bool NearChurch=>Village&&player!=null&&Vector3.Distance(player.position,new Vector3(0,0,10))<2f;
    public void TakeVillageKey(){if(villageKey!=null){Destroy(villageKey);villageKey=null;}}
    public void OpenChurch(){if(churchDoor!=null)churchDoor.SetActive(false);}
    public int Expansion {get;private set;}
    public void Build(bool forest=false,bool village=false,int expansion=0)
    {
        Forest=forest;Village=village;Expansion=expansion;
        var earth=Make(new Color(.48f,.32f,.17f));var asphalt=Make(new Color(.25f,.23f,.20f));
        var cream=Make(new Color(.60f,.49f,.32f));var bark=Make(new Color(.13f,.105f,.08f));
        var ochre=Make(new Color(.65f,.40f,.12f));var white=Make(new Color(.76f,.73f,.63f));
        var blue=Make(new Color(.12f,.22f,.39f));var black=Make(new Color(.07f,.08f,.08f));
        var glass=Make(new Color(.10f,.17f,.17f));var green=Make(new Color(.30f,.36f,.17f));
        var skin=Make(new Color(.70f,.45f,.28f));var denim=Make(new Color(.18f,.24f,.30f));
        var yellow=Make(new Color(.94f,.65f,.19f));
        if(expansion>=5){
            int expansionStart=transform.childCount;
            var wall=Make(expansion==5?new Color(.48f,.53f,.49f):expansion==6?new Color(.19f,.22f,.24f):new Color(.38f,.29f,.18f));
            Block("Expansion floor",new Vector3(0,-.25f,0),new Vector3(34,.4f,40),wall);
            for(int side=-1;side<=1;side+=2){
                Block("Outer wall",new Vector3(side*5.8f,1.5f,0),new Vector3(.3f,3,30),wall,true);
                for(int z=-9;z<=9;z+=6){
                    Block(expansion==5?"Hospital bed":expansion==6?"Tunnel support":"Stone pillar",new Vector3(side*3.7f,expansion==5?.45f:1.4f,z),new Vector3(expansion==5?1.4f:.8f,expansion==5?.8f:2.8f,expansion==5?2f:.8f),wall,true);
                    Block("Broken partition",new Vector3(side*4.5f,1,z+2),new Vector3(2,2,.25f),wall,true);
                }
            }
            Block("Exit shrine",new Vector3(0,.5f,14),new Vector3(2,1,.7f),ochre);
            string environmentName=expansion==5?"Hospital":expansion==6?"Tuneles":expansion==7?"Templo":"Santuario";
            var expansionVisual=Resources.Load<GameObject>("QuintoSolEnvironment/"+environmentName);
            if(expansionVisual!=null){
                for(int i=expansionStart;i<transform.childCount;i++){
                    foreach(var renderer in transform.GetChild(i).GetComponentsInChildren<Renderer>(true))renderer.enabled=false;
                }
                var visual=Instantiate(expansionVisual,transform,false);
                visual.transform.localPosition=Vector3.zero;
                visual.transform.localRotation=Quaternion.Euler(0,180,0)*visual.transform.localRotation;
                foreach(var importedLight in visual.GetComponentsInChildren<Light>(true))importedLight.enabled=false;
                foreach(var importedCamera in visual.GetComponentsInChildren<Camera>(true))importedCamera.enabled=false;
                foreach(var importedCollider in visual.GetComponentsInChildren<Collider>(true))importedCollider.enabled=false;
            }
        }else if(village){
            int villageStart=transform.childCount;
            Block("Village ground",new Vector3(0,-.25f,0),new Vector3(34,.4f,40),earth);
            Block("Workbench top",new Vector3(0,.85f,-8),new Vector3(1.2f,.15f,.65f),bark);
            for(int side=-1;side<=1;side+=2)Block("Workbench leg",new Vector3(side*.45f,.4f,-8),new Vector3(.15f,.8f,.5f),bark);
            Block("Village street",new Vector3(0,-.04f,0),new Vector3(6,.12f,36),asphalt);
            for(int side=-1;side<=1;side+=2)for(int z=-12;z<=6;z+=6){
                float x=side*5;
                Block("House rear",new Vector3(x,1.3f,z+1.8f),new Vector3(3,2.6f,.25f),cream,true);
                Block("House outer wall",new Vector3(x+side*1.5f,1.3f,z),new Vector3(.25f,2.6f,3.6f),cream,true);
                Block("House inner wall",new Vector3(x-side*1.5f,1.3f,z+1),new Vector3(.25f,2.6f,1.6f),cream,true);
                Block("Broken roof",new Vector3(x,2.75f,z+.8f),new Vector3(3.3f,.22f,2),ochre);
                Block("Window",new Vector3(x-side*1.34f,1.65f,z+1),new Vector3(.05f,.65f,.7f),black);
            }
            Block("Church back",new Vector3(0,2,15),new Vector3(7,4,.3f),cream,true);
            for(int side=-1;side<=1;side+=2){Block("Church side",new Vector3(side*3.5f,2,12.5f),new Vector3(.3f,4,5),cream,true);Block("Church facade",new Vector3(side*2.1f,2,10),new Vector3(2.8f,4,.3f),cream,true);}
            Block("Bell tower",new Vector3(2.6f,5,11),new Vector3(1.5f,2.5f,1.5f),cream);
            Block("Cross vertical",new Vector3(0,5,10),new Vector3(.18f,1.5f,.18f),bark);
            Block("Cross horizontal",new Vector3(0,5.2f,10),new Vector3(.9f,.18f,.18f),bark);
            churchDoor=Block("Locked church door",new Vector3(0,1.2f,10),new Vector3(1.4f,2.4f,.25f),bark);
            for(int side=-1;side<=1;side+=2)for(int z=-12;z<=6;z+=6){
                Block("Abandoned table",new Vector3(side*4.8f,.65f,z+.8f),new Vector3(.8f,.16f,.65f),bark);
                Block("Table support",new Vector3(side*4.8f,.32f,z+.8f),new Vector3(.18f,.64f,.18f),bark);
                Block("Cabinet",new Vector3(side*5.3f,.65f,z+1.3f),new Vector3(.65f,1.3f,.45f),ochre);
            }
            for(int z=11;z<=13;z++)for(int side=-1;side<=1;side+=2){
                Block("Church pew",new Vector3(side*2,.45f,z),new Vector3(1.6f,.18f,.5f),bark,true);
                Block("Pew back",new Vector3(side*2,.75f,z+.22f),new Vector3(1.6f,.5f,.12f),bark);
            }
            Block("Church altar",new Vector3(0,.5f,14),new Vector3(1.5f,1,.6f),cream,true);
            Block("Ritual tablet",new Vector3(0,1.05f,14),new Vector3(.5f,.12f,.4f),ochre);
            villageKey=Block("Church key",new Vector3(-4,.2f,-5),new Vector3(.35f,.12f,.15f),yellow);
            for(int i=0;i<12;i++)Block("Street debris",new Vector3(Mathf.Sin(i*4)*2.6f,.15f,-13+i*1.8f),new Vector3(.4f,.3f,.5f),bark,true);
            var villageVisual=Resources.Load<GameObject>("QuintoSolEnvironment/Pueblo");
            if(villageVisual!=null){
                for(int i=villageStart;i<transform.childCount;i++){
                    var part=transform.GetChild(i);
                    if(part.gameObject==villageKey||part.gameObject==churchDoor||part.name.StartsWith("Workbench")||part.name=="Ritual tablet")continue;
                    foreach(var renderer in part.GetComponentsInChildren<Renderer>(true))renderer.enabled=false;
                }
                var visual=Instantiate(villageVisual,transform,false);
                visual.transform.localPosition=Vector3.zero;
                visual.transform.localRotation=Quaternion.Euler(0,180,0)*visual.transform.localRotation;
                foreach(var importedLight in visual.GetComponentsInChildren<Light>(true))importedLight.enabled=false;
                foreach(var importedCamera in visual.GetComponentsInChildren<Camera>(true))importedCamera.enabled=false;
                foreach(var importedCollider in visual.GetComponentsInChildren<Collider>(true))importedCollider.enabled=false;
            }
        }else if(!forest){
        var roadVisual=Resources.Load<GameObject>("QuintoSolEnvironment/Carretera");
        if(roadVisual!=null){
            var visual=Instantiate(roadVisual,transform,false);visual.transform.localPosition=Vector3.zero;visual.transform.localRotation=Quaternion.Euler(0,180,0)*visual.transform.localRotation;
            foreach(var l in visual.GetComponentsInChildren<Light>(true))l.enabled=false;
            foreach(var importedCamera in visual.GetComponentsInChildren<Camera>(true))importedCamera.enabled=false;
            foreach(var col in visual.GetComponentsInChildren<Collider>(true))col.enabled=false;
            Block("Van collision",new Vector3(-2,.8f,-8),new Vector3(2.6f,1.6f,4.8f),white,true).GetComponent<Renderer>().enabled=false;
            Block("Car collision",new Vector3(2.7f,.6f,6),new Vector3(2.5f,1.2f,4f),white,true).GetComponent<Renderer>().enabled=false;
        }else{
        Block("Ground",new Vector3(0,-.25f,0),new Vector3(34,.4f,40),earth);
        Block("Road",new Vector3(0,-.04f,0),new Vector3(8,.12f,36),asphalt);
        for(int i=-16;i<=16;i+=4)Block("Road marking",new Vector3(0,.035f,i),new Vector3(.12f,.025f,2.5f),yellow);
        for(int side=-1;side<=1;side+=2)
        {
            Block("Sidewalk",new Vector3(side*4.6f,.05f,0),new Vector3(1.2f,.2f,36),cream);
            for(int i=-16;i<=16;i+=4)
            {
                float x=side*(6.5f+Mathf.Abs(Mathf.Sin(i*1.7f))*3);
                var baseP=new Vector3(x,0,i);var top=baseP+new Vector3(side*.25f,4.4f,0);
                Branch(baseP,top,.23f,bark);
                Branch(baseP+Vector3.up*2.1f,top+new Vector3(side*1.1f,-.8f,.4f),.12f,bark);
                Branch(baseP+Vector3.up*2.8f,top+new Vector3(-side*.9f,.15f,-.6f),.09f,bark);
                for(int j=0;j<3;j++){var bush=Block("Dry scrub",baseP+new Vector3(j*.45f,.24f,.7f),new Vector3(.65f,.48f,.7f),ochre);bush.transform.rotation=Quaternion.Euler(15,j*43,20);}
            }
        }
        Vehicle(new Vector3(-2,1.05f,-8),true,white,glass,black,bark);
        Vehicle(new Vector3(3,0,5),false,ochre,glass,black,bark);
        Vehicle(new Vector3(-6.7f,0,10),false,cream,glass,black,bark);
        for(int i=0;i<22;i++)
        {
            float z=-15+i*1.35f;float x=Mathf.Sin(i*3.7f)*3.5f;
            var crack=Block("Asphalt crack",new Vector3(x,.028f,z),new Vector3(.045f,.012f,.8f),black);crack.transform.rotation=Quaternion.Euler(0,i*47,0);
            var rock=Block("Roadside rubble",new Vector3((i%2==0?1:-1)*(5.7f+Mathf.Abs(Mathf.Sin(i))*2),.2f,z),new Vector3(.5f,.4f,.65f),bark,true);rock.transform.rotation=Quaternion.Euler(12,i*29,19);
        }
        }
        Block("Exit marker",new Vector3(3,.9f,13),new Vector3(.3f,1.8f,.3f),bark);
        Block("Aire Libre sign",new Vector3(3,1.9f,13),new Vector3(1.6f,.55f,.15f),cream);
        }else{
            var forestVisual=Resources.Load<GameObject>("QuintoSolEnvironment/Bosque");
            if(forestVisual!=null){
                var visual=Instantiate(forestVisual,transform,false);
                visual.transform.localPosition=Vector3.zero;
                visual.transform.localRotation=Quaternion.Euler(0,180,0)*visual.transform.localRotation;
                foreach(var importedLight in visual.GetComponentsInChildren<Light>(true))importedLight.enabled=false;
                foreach(var importedCamera in visual.GetComponentsInChildren<Camera>(true))importedCamera.enabled=false;
                foreach(var importedCollider in visual.GetComponentsInChildren<Collider>(true))importedCollider.enabled=false;
                Block("Cabin wall collision",new Vector3(-5,1.35f,2),new Vector3(.18f,2.5f,4),bark,true).GetComponent<Renderer>().enabled=false;
                Block("Altar collision",new Vector3(3,.18f,9),new Vector3(1.7f,.36f,1.4f),cream,true).GetComponent<Renderer>().enabled=false;
            Block("Note",new Vector3(-3,.15f,2),new Vector3(.35f,.03f,.25f),cream);
            }else{
            var soil=Make(new Color(.22f,.20f,.12f));var path=Make(new Color(.39f,.29f,.17f));var leaves=Make(new Color(.16f,.22f,.12f));
            Block("Forest ground",new Vector3(0,-.25f,0),new Vector3(34,.4f,40),soil);
            for(int i=-15;i<=15;i+=2){float x=Mathf.Sin(i*.3f)*2;Block("Winding trail",new Vector3(x,.01f,i),new Vector3(2.5f,.03f,2.2f),path);}
            for(int side=-1;side<=1;side+=2)for(int i=-15;i<=15;i+=3)for(int j=0;j<3;j++){
                float x=side*(6.4f+j*2.5f+Mathf.Sin(i*2+j)*.7f);float z=i+j*.7f;
                Block("Pine trunk",new Vector3(x,1.8f,z),new Vector3(.35f,3.6f,.35f),bark);
                for(int k=0;k<3;k++)Block("Pine canopy",new Vector3(x,2.4f+k*.8f,z),new Vector3(2.5f-k*.6f,1.2f,2.5f-k*.6f),leaves,false,PrimitiveType.Sphere);
            }
            Block("Cabin rear",new Vector3(-4,1.2f,4),new Vector3(3,2.4f,.25f),bark,true);
            Block("Cabin side",new Vector3(-5.4f,1.2f,2.5f),new Vector3(.25f,2.4f,3),bark,true);
            Block("Cabin side",new Vector3(-2.6f,1.2f,2.5f),new Vector3(.25f,2.4f,3),bark,true);
            var roof=Block("Broken roof",new Vector3(-4,2.7f,2.5f),new Vector3(3.4f,.25f,3.5f),bark);roof.transform.rotation=Quaternion.Euler(0,0,12);
            Block("Note",new Vector3(-3,.15f,2),new Vector3(.35f,.03f,.25f),cream);
            Block("Altar base",new Vector3(3,.25f,9),new Vector3(1.7f,.5f,1.5f),cream,true);
            Block("Altar stone",new Vector3(3,.75f,9),new Vector3(.85f,.5f,.85f),ochre);
            Block("Altar symbol",new Vector3(3,1.05f,9),new Vector3(.35f,.15f,.35f),yellow);
            for(int i=0;i<5;i++)Block("Trail rubble",new Vector3(Mathf.Sin(i*2)*1.4f,.25f,-7+i*3),new Vector3(.7f,.5f,.7f),bark,true);
            }
        }
        BuildPlayer(new Vector3(2,0,-11),blue,green,denim,skin,black);
        supply=Block("Medicine kit",new Vector3(2,.25f,-5),new Vector3(.65f,.45f,.55f),white);
        var red=Make(new Color(.55f,.08f,.07f));
        Part(supply.transform,"Cross",new Vector3(0,.51f,0),new Vector3(.18f,.03f,.65f),red);
        Part(supply.transform,"Cross",new Vector3(0,.52f,0),new Vector3(.65f,.03f,.18f),red);
        creature=new GameObject(village?"El Vigía":forest?"El Errante":"El Desollado");creature.transform.SetParent(transform,false);creature.transform.position=new Vector3(-1,0,8);
        var hide=Make(new Color(.38f,.22f,.15f));var mask=Make(new Color(.67f,.53f,.35f));var cloth=Make(new Color(.29f,.12f,.08f));
        var torso=Part(creature.transform,"Hunched torso",new Vector3(0,1.12f,.08f),new Vector3(.62f,.85f,.40f),hide);
        torso.transform.localRotation=Quaternion.Euler(24,0,0);
        Part(creature.transform,"Pelvis",new Vector3(0,.65f,0),new Vector3(.46f,.35f,.32f),cloth);
        Part(creature.transform,"Head",new Vector3(0,1.59f,.29f),new Vector3(.43f,.47f,.38f),black);
        Part(creature.transform,"Ritual mask",new Vector3(0,1.59f,.49f),new Vector3(.40f,.44f,.12f),mask);
        var fissure=Part(creature.transform,"Mask fissure",new Vector3(.045f,1.65f,.555f),new Vector3(.025f,.26f,.015f),black);fissure.transform.localRotation=Quaternion.Euler(0,0,24);
        for(int side=-1;side<=1;side+=2)
        {
            var arm=Part(creature.transform,"Long upper arm",new Vector3(side*.39f,1.05f,.03f),new Vector3(.19f,.73f,.21f),hide);arm.transform.localRotation=Quaternion.Euler(-15,0,side*12);
            var forearm=Part(creature.transform,"Long forearm",new Vector3(side*.49f,.49f,.20f),new Vector3(.15f,.66f,.17f),hide);forearm.transform.localRotation=Quaternion.Euler(-22,0,-side*8);
            Part(creature.transform,"Hand",new Vector3(side*.48f,.15f,.31f),new Vector3(.19f,.23f,.19f),black);
            Part(creature.transform,"Bent leg",new Vector3(side*.17f,.32f,-.04f),new Vector3(.19f,.64f,.23f),hide);
            Part(creature.transform,"Foot",new Vector3(side*.17f,.08f,.10f),new Vector3(.22f,.16f,.36f),black);
            Part(creature.transform,"Eye socket",new Vector3(side*.105f,1.65f,.557f),new Vector3(.12f,.08f,.018f),black);
            Part(creature.transform,"Eye",new Vector3(side*.105f,1.65f,.569f),new Vector3(.035f,.035f,.015f),red);
            for(int j=0;j<3;j++){var rag=Part(creature.transform,"Torn cloth",new Vector3(side*(.08f+j*.065f),.55f-j*.04f,.18f),new Vector3(.09f,.30f+j*.05f,.035f),cloth);rag.transform.localRotation=Quaternion.Euler(0,0,side*(j*8+5));}
        }
        if(expansion>=5){creature.name=expansion==5?"Hospital shade":expansion==6?"Tunnel crawler":expansion==7?"Temple sentinel":"Last god";creature.transform.position=new Vector3(0,0,7);foreach(Transform limb in creature.transform)if(limb.name=="Ritual mask")limb.localScale*=expansion==8?1.8f:1.2f;}
        if(village){foreach(Transform limb in creature.transform){if(limb.name=="Ritual mask")limb.localScale*=1.3f;}creature.transform.position=new Vector3(1,0,6);}
        if(forest){creature.transform.localScale=new Vector3(1.25f,.72f,1.5f);foreach(Transform limb in creature.transform){if(limb.name=="Ritual mask")limb.localRotation=Quaternion.Euler(0,0,35);if(limb.name=="Long forearm")limb.localScale*=1.3f;}}
        CustomizeCreature();
        var lamp=new GameObject("Warm roadside light");lamp.transform.SetParent(transform,false);lamp.transform.position=new Vector3(-6,8,-5);var light=lamp.AddComponent<Light>();light.type=LightType.Spot;light.color=new Color(1,.68f,.35f);light.intensity=.18f;light.range=14;light.spotAngle=80;light.shadows=LightShadows.Soft;lamp.transform.rotation=Quaternion.LookRotation(new Vector3(5,-8,7));
        var c=new GameObject("Road camera");c.transform.SetParent(transform,false);cam=c.AddComponent<Camera>();
        cam.orthographic=true;cam.orthographicSize=9;cam.depth=10;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.24f,.18f,.15f);
        if(forest){var npc=new GameObject("Survivor - Mateo");npc.transform.SetParent(transform,false);npc.transform.localPosition=new Vector3(4,0,-4);var mateoCoat=Make(new Color(.26f,.32f,.24f));var mateoSkin=Make(new Color(.63f,.45f,.32f));var mateoPants=Make(new Color(.19f,.20f,.23f));Part(npc.transform,"Torso",new Vector3(0,1.05f,0),new Vector3(.48f,.65f,.28f),mateoCoat);Part(npc.transform,"Head",new Vector3(0,1.57f,0),new Vector3(.28f,.34f,.28f),mateoSkin);Part(npc.transform,"Hair",new Vector3(0,1.76f,0),new Vector3(.30f,.10f,.30f),mateoPants);for(int side=-1;side<=1;side+=2){Part(npc.transform,"Arm",new Vector3(side*.32f,1.05f,0),new Vector3(.15f,.60f,.18f),mateoCoat);Part(npc.transform,"Leg",new Vector3(side*.13f,.36f,0),new Vector3(.19f,.70f,.22f),mateoPants);}}
        if(village){SpawnLoot(15,new Vector3(-2,.15f,-7));SpawnLoot(16,new Vector3(2,.15f,-1));SpawnLoot(12,new Vector3(-2,.15f,-10));SpawnLoot(12,new Vector3(2,.15f,-3));SpawnLoot(13,new Vector3(-2,.15f,-5));SpawnLoot(14,new Vector3(2,.15f,-12));SpawnLoot(14,new Vector3(-2,.15f,3));SpawnLoot(7,new Vector3(-4,.15f,-11));SpawnLoot(8,new Vector3(4,.15f,-4));SpawnLoot(9,new Vector3(-4,.15f,1));SpawnLoot(11,new Vector3(1,.15f,12));SpawnLoot(0,new Vector3(4,.15f,-10));SpawnLoot(5,new Vector3(4,.15f,1));}else if(forest){SpawnLoot(15,new Vector3(3,.15f,-7));SpawnLoot(16,new Vector3(-2,.15f,1));SpawnLoot(13,new Vector3(2,.15f,-5));SpawnLoot(10,new Vector3(4,.15f,-8));SpawnLoot(5,new Vector3(-4,.15f,1.5f));SpawnLoot(6,new Vector3(4,.15f,5));SpawnLoot(0,new Vector3(-4,.15f,1));SpawnLoot(0,new Vector3(4,.15f,11));}else{SpawnLoot(16,new Vector3(1,.15f,-9));SpawnLoot(15,new Vector3(-3,.15f,-5));SpawnLoot(0,new Vector3(3,.15f,-9));SpawnLoot(2,new Vector3(-3,.15f,-2));SpawnLoot(3,new Vector3(-3,.15f,10));SpawnLoot(4,new Vector3(3,.15f,1));}
        var torch=new GameObject("Flashlight");torch.transform.SetParent(player,false);torch.transform.localPosition=new Vector3(0,1.2f,.3f);flashlight=torch.AddComponent<Light>();flashlight.type=LightType.Spot;flashlight.range=12;flashlight.spotAngle=55;flashlight.intensity=.35f;flashlight.enabled=false;
        var camp=CampSpot;var campWood=Make(new Color(.27f,.18f,.10f));var campStone=Make(new Color(.34f,.32f,.28f));var campFire=Make(new Color(1f,.35f,.06f));
        if(forest||village||expansion!=0||Resources.Load<GameObject>("QuintoSolEnvironment/Carretera")==null){
        for(int i=0;i<8;i++){float a=i*Mathf.PI/4;Block("Camp stone",camp+new Vector3(Mathf.Cos(a)*.48f,.12f,Mathf.Sin(a)*.48f),new Vector3(.26f,.24f,.26f),campStone);}
        Block("Camp log",camp+new Vector3(0,.13f,0),new Vector3(.65f,.18f,.19f),campWood);
        Block("Camp ember",camp+new Vector3(0,.28f,0),new Vector3(.22f,.30f,.22f),campFire);
        }
        var lantern=new GameObject("Camp light");lantern.transform.SetParent(transform,false);lantern.transform.position=camp+Vector3.up*.65f;var campLight=lantern.AddComponent<Light>();campLight.type=LightType.Point;campLight.color=new Color(1f,.48f,.18f);campLight.range=5;campLight.intensity=.035f;campLight.shadows=LightShadows.None;
        SetupAudio();
        if(IsAccidentRoad)BuildRoadAtmosphere(campLight,light);
        if(forest)BuildForestAtmosphere(campLight,light);
        if(village||expansion>=5)BuildZoneAtmosphere(campLight,light);
        BuildEnvironmentalDetails();
        ApplyEnvironmentalWear();
        BuildPsychologicalEvents();
        Follow();
    }
    readonly List<Transform> forestLeaves=new List<Transform>();
    readonly List<Transform> forestCanopies=new List<Transform>();
    Light forestFire;
    void BuildForestAtmosphere(Light fire,Light key){
        forestFire=fire;key.color=new Color(.48f,.65f,.78f);key.intensity=.32f;
        fire.intensity=.24f;
        foreach(Transform child in transform)if(child.name=="Pine canopy"&&child.gameObject.activeInHierarchy)forestCanopies.Add(child);
        var leaf=Make(new Color(.42f,.45f,.28f));var rng=new System.Random(831);
        for(int i=0;i<40;i++){
            var p=new Vector3((float)rng.NextDouble()*22-11,.5f+(float)rng.NextDouble()*4,(float)rng.NextDouble()*30-15);
            var o=Block("Drifting forest leaf",p,new Vector3(.075f,.018f,.045f),leaf);
            var c=o.GetComponent<Collider>();if(c!=null)Destroy(c);
            forestLeaves.Add(o.transform);
        }
        if(windAudio!=null){windAudio.pitch=.72f;windAudio.volume=.28f;}
        if(flashlight!=null){flashlight.color=new Color(1,.94f,.79f);flashlight.range=13;}
    }
    void TickForestAtmosphere(){
        if(forestFire==null)return;
        float t=Time.time,dt=Time.deltaTime;
        RenderSettings.fogColor=new Color(.20f,.25f,.23f);
        RenderSettings.fogDensity=combatView?.032f:.044f+.006f*Mathf.Sin(t*.23f);
        if(cam!=null)cam.backgroundColor=RenderSettings.fogColor;
        forestFire.intensity=.23f+.06f*Mathf.Sin(t*8)+.03f*Mathf.Sin(t*19);
        for(int i=0;i<forestCanopies.Count;i++){var c=forestCanopies[i];if(c!=null)c.localRotation=Quaternion.Euler(Mathf.Sin(t*.8f+i*.3f)*2,0,Mathf.Sin(t*.65f+i*.3f)*3);}
        for(int i=0;i<forestLeaves.Count;i++){var a=forestLeaves[i];if(a==null)continue;var p=a.localPosition;p.x+=dt*(.3f+.18f*Mathf.Sin(t+i));p.z+=dt*.18f;p.y-=dt*.16f;if(p.x>11)p.x=-11;if(p.z>15)p.z=-15;if(p.y<.2f)p.y=4.5f;a.localPosition=p;a.Rotate(35*dt,55*dt,20*dt);}
        if(windAudio!=null)windAudio.volume=.26f+.06f*Mathf.Sin(t*.37f);
    }
    readonly List<Light> zoneLights=new List<Light>();
    readonly List<Transform> zoneParticles=new List<Transform>();
    Light zoneFire;
    Color zoneFog;
    float zoneDensity,zoneNoise=12f;
    AudioSource zoneAccent;
    int zoneStyle;
    void BuildZoneAtmosphere(Light fire,Light key){
        zoneStyle=Expansion>=5?Expansion:4;
        zoneFire=fire;
        zoneFog=zoneStyle==4?new Color(.29f,.28f,.23f):zoneStyle==5?new Color(.22f,.30f,.32f):zoneStyle==6?new Color(.16f,.20f,.23f):zoneStyle==7?new Color(.33f,.25f,.15f):new Color(.32f,.13f,.14f);
        Color tint=zoneStyle==4?new Color(.85f,.73f,.48f):zoneStyle==5?new Color(.66f,.87f,1):zoneStyle==6?new Color(.48f,.69f,.85f):zoneStyle==7?new Color(1,.65f,.24f):new Color(1,.24f,.16f);
        zoneDensity=zoneStyle==6?.046f:.036f;
        key.color=tint;key.intensity=.36f;
        for(int i=0;i<4;i++){
            var o=new GameObject("Zone atmospheric light "+i);o.transform.SetParent(transform,false);
            o.transform.localPosition=new Vector3(i%2==0?-3:3,2.4f,-10+i*7);
            var l=o.AddComponent<Light>();l.type=LightType.Point;l.color=tint;l.range=6;l.intensity=.24f;l.shadows=LightShadows.None;zoneLights.Add(l);
        }
        var mat=Make(Color.Lerp(tint,Color.gray,.35f));var rng=new System.Random(1300+zoneStyle);
        for(int i=0;i<36;i++){
            var p=new Vector3((float)rng.NextDouble()*10-5,.3f+(float)rng.NextDouble()*3,(float)rng.NextDouble()*28-14);
            var o=Block("Zone airborne particle",p,Vector3.one*(zoneStyle>=7?.055f:.035f),mat);
            var c=o.GetComponent<Collider>();if(c!=null)Destroy(c);zoneParticles.Add(o.transform);
        }
        if(windAudio!=null){windAudio.pitch=zoneStyle==6?.55f:zoneStyle==8?.62f:.82f;windAudio.volume=.22f;}
        zoneAccent=Sound(gameObject,NoiseClip("Zone ambient accent "+zoneStyle,zoneStyle>=7?2.2f:.7f,zoneStyle>=7?1:2),.24f,false,0);
        zoneAccent.pitch=zoneStyle==5?1.35f:zoneStyle==6?.65f:zoneStyle==8?.55f:1f;
        if(flashlight!=null){flashlight.range=zoneStyle==6?14:12;flashlight.color=new Color(1,.94f,.82f);}
    }
    void TickZoneAtmosphere(){
        if(zoneFire==null)return;
        float t=Time.time,dt=Time.deltaTime;
        RenderSettings.fogColor=zoneFog;RenderSettings.fogDensity=combatView?.026f:zoneDensity+.004f*Mathf.Sin(t*.27f);
        if(cam!=null)cam.backgroundColor=zoneFog;
        zoneFire.intensity=.22f+.05f*Mathf.Sin(t*8);
        for(int i=0;i<zoneLights.Count;i++){
            float phase=t+i*1.7f;
            zoneLights[i].intensity=zoneStyle==5?.08f+.24f*Mathf.Pow(Mathf.Abs(Mathf.Sin(phase*3.1f)),.4f):zoneStyle==8?.22f+.14f*Mathf.Sin(phase*1.6f):.23f+.05f*Mathf.Sin(phase*2);
        }
        for(int i=0;i<zoneParticles.Count;i++){
            var a=zoneParticles[i];if(a==null)continue;var p=a.localPosition;
            p.x+=dt*.12f*Mathf.Sin(t+i);p.z+=dt*.13f;p.y+=dt*(zoneStyle>=7?.19f:zoneStyle==6?-.22f:.025f*Mathf.Sin(t+i));
            if(p.z>14)p.z=-14;if(p.y>3.5f)p.y=.25f;if(p.y<.2f)p.y=3.5f;a.localPosition=p;
        }
        if(!combatView){zoneNoise-=dt;if(zoneNoise<=0){zoneNoise=Random.Range(15f,32f);if(zoneAccent!=null)zoneAccent.Play();}}
    }
    readonly List<Transform> ritualFragments=new List<Transform>();
    GameObject Detail(string name,Vector3 p,Vector3 size,Material mat,float yaw=0,PrimitiveType shape=PrimitiveType.Cube){
        var o=Block(name,p,size,mat,false,shape);o.transform.localRotation=Quaternion.Euler(0,yaw,0);
        var c=o.GetComponent<Collider>();if(c!=null){c.enabled=false;Destroy(c);}return o;
    }
    void BuildEnvironmentalDetails(){
        var wood=Make(new Color(.25f,.18f,.12f));var metal=Make(new Color(.32f,.34f,.33f));
        var stone=Make(new Color(.39f,.36f,.30f));var cloth=Make(new Color(.57f,.53f,.42f));
        var rust=Make(new Color(.36f,.17f,.10f));var dark=Make(new Color(.10f,.12f,.12f));
        var gold=Make(new Color(.68f,.46f,.19f));var red=Make(new Color(.34f,.10f,.08f));
        var rng=new System.Random(245+Expansion+(Forest?20:Village?40:0));
        for(int i=0;i<12;i++){
            float side=i%2==0?-1:1,x=side*(4.6f+(float)rng.NextDouble()*.6f),z=-12+i*2.1f;
            var p=new Vector3(x,.12f,z);float yaw=(float)rng.NextDouble()*180;
            if(IsAccidentRoad){
                Detail("Abandoned luggage",p+Vector3.up*.12f,new Vector3(.48f,.38f,.28f),i%2==0?cloth:wood,yaw);
                Detail("Luggage handle",p+Vector3.up*.34f,new Vector3(.18f,.06f,.08f),metal,yaw);
                Detail("Scattered paper",p-Vector3.up*.09f+Vector3.right*side*.45f,new Vector3(.25f,.015f,.18f),cloth,yaw);
                if(i%3==0){var post=Detail("Bent road sign",p+Vector3.up*.55f,new Vector3(.07f,1.3f,.07f),metal);post.transform.Rotate(0,0,25);Detail("Damaged sign plate",p+Vector3.up*1.1f,new Vector3(.38f,.30f,.05f),gold,yaw);}
            }else if(Forest){
                var log=Detail("Fallen trunk",p+Vector3.up*.12f,new Vector3(.28f,1.1f,.28f),wood,yaw,PrimitiveType.Cylinder);log.transform.localRotation=Quaternion.Euler(90,yaw,0);
                Detail("Exposed root",p,new Vector3(.8f,.13f,.15f),wood,yaw);
                Detail("Forest stone",p,new Vector3(.45f,.3f,.38f),stone,yaw,PrimitiveType.Sphere);
                if(i%3==0){Detail("Ritual marker",p+Vector3.up*.42f,new Vector3(.3f,.85f,.25f),stone,yaw);Detail("Ochre inscription",p+new Vector3(0,.55f,-.14f),new Vector3(.13f,.22f,.025f),red);}
            }else if(Village){
                Detail("Discarded crate",p+Vector3.up*.14f,new Vector3(.55f,.5f,.45f),wood,yaw);
                for(int j=0;j<2;j++){var plank=Detail("Broken barricade plank",p+new Vector3(0,.18f+j*.25f,0),new Vector3(.85f,.12f,.09f),wood,yaw);plank.transform.Rotate(0,0,j==0?20:-20);}
                Detail("Broken glass",p-Vector3.up*.09f+Vector3.right*side*.35f,new Vector3(.18f,.02f,.12f),metal,yaw);
            }else if(Expansion==5){
                Detail("Medical trolley tray",p+Vector3.up*.55f,new Vector3(.65f,.08f,.4f),metal);
                for(int j=-1;j<=1;j+=2){Detail("Trolley leg",p+new Vector3(j*.24f,.25f,0),new Vector3(.05f,.65f,.05f),metal);Detail("Trolley wheel",p+new Vector3(j*.24f,-.04f,0),Vector3.one*.13f,dark,0,PrimitiveType.Sphere);}
                Detail("Discarded medical cloth",p-Vector3.up*.09f,new Vector3(.35f,.02f,.27f),cloth,yaw);
                Detail("Old floor stain",p-Vector3.up*.095f+Vector3.right*side*.4f,new Vector3(.5f,.012f,.35f),red,yaw);
            }else if(Expansion==6){
                var pipe=Detail("Rusty pipe",p+Vector3.up*.45f,new Vector3(.17f,1.05f,.17f),rust,0,PrimitiveType.Cylinder);pipe.transform.localRotation=Quaternion.Euler(90,0,0);
                Detail("Loose cable",p-Vector3.up*.07f,new Vector3(.05f,.05f,1.2f),dark,yaw);
                Detail("Damp patch",p-Vector3.up*.09f,new Vector3(.8f,.015f,.55f),dark,yaw);
            }else{
                Detail("Ritual pedestal",p+Vector3.up*.25f,new Vector3(.65f,.65f,.65f),stone);
                Detail("Carved stone head",p+Vector3.up*.78f,new Vector3(.36f,.45f,.32f),stone,yaw);
                Detail("Offering bowl",p+new Vector3(-side*.45f,.02f,0),new Vector3(.28f,.12f,.28f),gold,0,PrimitiveType.Cylinder);
                if(Expansion==8){var f=Detail("Floating ritual fragment",p+Vector3.up*1.6f,new Vector3(.18f,.32f,.18f),red,yaw);ritualFragments.Add(f.transform);}
            }
        }
        if(Expansion>=7)for(int i=0;i<24;i++){float a=i*Mathf.PI/12;Detail("Solar floor inlay",new Vector3(Mathf.Cos(a)*2.3f,.025f,10+Mathf.Sin(a)*2.3f),new Vector3(.22f,.025f,.12f),gold,-a*Mathf.Rad2Deg);}
    }
    void TickEnvironmentalDetails(){
        for(int i=0;i<ritualFragments.Count;i++){var f=ritualFragments[i];if(f==null)continue;var p=f.localPosition;p.y=1.72f+.22f*Mathf.Sin(Time.time*1.4f+i);f.localPosition=p;f.Rotate(12*Time.deltaTime,30*Time.deltaTime,0);}
    }
    readonly List<Texture2D> wearTextures=new List<Texture2D>();
    Texture2D MakeWearTexture(int kind){
        const int n=128;var tex=new Texture2D(n,n,TextureFormat.RGBA32,true);tex.name="Procedural weathering "+kind;tex.wrapMode=TextureWrapMode.Repeat;tex.filterMode=FilterMode.Bilinear;
        var pixels=new Color32[n*n];var rng=new System.Random(420+kind);
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            float u=x/(float)n,v=y/(float)n;
            float broad=Mathf.PerlinNoise(u*5+kind*13,v*5+7),fine=Mathf.PerlinNoise(u*28+3,v*28+kind);
            float grain=(float)rng.NextDouble();
            float value=Mathf.Clamp01(.83f+.16f*(grain-.5f)+.28f*(broad-.5f)+.14f*(fine-.5f));
            float line=Mathf.Abs(Mathf.Sin((u+Mathf.PerlinNoise(u*5,v*8)*.08f)*35));
            if(kind==0&&line<.045f)value*=.55f;
            if(kind==1)value*=.82f+.18f*Mathf.Abs(Mathf.Sin(u*95+fine*3));
            if(kind==2&&broad>.57f)value*=.65f;
            if(kind==3&&(Mathf.Abs(Mathf.Sin(u*12.56637f))<.045f||Mathf.Abs(Mathf.Sin(v*12.56637f))<.045f))value*=.65f;
            if(kind==4&&Mathf.Abs(Mathf.Sin((v+fine*.035f)*45))<.06f)value*=.63f;
            float rust=kind==2?Mathf.Clamp01((broad-.47f)*3):0;
            pixels[y*n+x]=new Color(value,value*(1-rust*.26f),value*(1-rust*.48f),1);
        }
        tex.SetPixels32(pixels);tex.Apply(true,true);wearTextures.Add(tex);return tex;
    }
    void ApplyEnvironmentalWear(){
        var variants=new Dictionary<Material,Dictionary<int,Material>>();
        var textures=new Texture2D[5];
        foreach(var renderer in GetComponentsInChildren<Renderer>(true)){
            if(!renderer.enabled)continue;
            string name=renderer.gameObject.name.ToLowerInvariant();
            int kind=-1;
            if(name.Contains("trunk")||name.Contains("root")||name.Contains("plank")||name.Contains("crate")||name.Contains("barricade")||name.Contains("cabin"))kind=1;
            else if(name.Contains("pipe")||name.Contains("trolley")||name.Contains("sign")||name.Contains("metal")||name.Contains("vehicle"))kind=2;
            else if(name.Contains("floor")||name.Contains("wall")||name.Contains("ground")||name.Contains("road")||name.Contains("street")||name.Contains("pillar")||name.Contains("stone")||name.Contains("pedestal")||name.Contains("partition"))kind=Expansion==5?3:Expansion>=7?4:0;
            else if(name.Contains("luggage")||name.Contains("cloth")||name.Contains("paper"))kind=1;
            if(kind<0)continue;
            var slots=renderer.sharedMaterials;bool changed=false;
            for(int i=0;i<slots.Length;i++){
                var original=slots[i];if(original==null||!materials.Contains(original))continue;
                if(!original.HasProperty("_BaseMap")&&!original.HasProperty("_MainTex"))continue;
                if(original.mainTexture!=null)continue;
                if(!variants.TryGetValue(original,out var byKind)){byKind=new Dictionary<int,Material>();variants.Add(original,byKind);}
                if(!byKind.TryGetValue(kind,out var worn)){
                    if(textures[kind]==null)textures[kind]=MakeWearTexture(kind);
                    worn=new Material(original);worn.name=original.name+" Weathered";worn.mainTexture=textures[kind];
                    if(worn.HasProperty("_Smoothness"))worn.SetFloat("_Smoothness",kind==2?.28f:.12f);
                    byKind.Add(kind,worn);materials.Add(worn);
                }
                slots[i]=worn;changed=true;
            }
            if(changed)renderer.sharedMaterials=slots;
        }
    }
    bool IsAccidentRoad=>!Forest&&!Village&&Expansion==0;
    readonly List<Transform> roadAsh=new List<Transform>();
    Light roadFire,roadKey,roadBeacon;
    AudioSource roadRumble,roadMetal;
    float nextRoadMetal=9;
    void BuildRoadAtmosphere(Light fire,Light key){
        roadFire=fire;roadKey=key;
        cam.backgroundColor=new Color(.27f,.235f,.20f);
        roadKey.color=new Color(1,.57f,.30f);roadKey.intensity=.42f;
        roadFire.intensity=.25f;
        var ash=Make(new Color(.64f,.56f,.43f));
        var rng=new System.Random(517);
        for(int i=0;i<48;i++){
            float x=(float)rng.NextDouble()*24-12,z=(float)rng.NextDouble()*32-16,y=.3f+(float)rng.NextDouble()*4;
            float size=.025f+(float)rng.NextDouble()*.045f;
            var piece=Block("Windborne ash",new Vector3(x,y,z),Vector3.one*size,ash);
            var collider=piece.GetComponent<Collider>();if(collider!=null)Destroy(collider);
            roadAsh.Add(piece.transform);
        }
        var beacon=new GameObject("Distant emergency glow");beacon.transform.SetParent(transform,false);beacon.transform.localPosition=new Vector3(-2,1.4f,-8);
        roadBeacon=beacon.AddComponent<Light>();roadBeacon.type=LightType.Point;roadBeacon.color=new Color(1,.17f,.07f);roadBeacon.range=4;roadBeacon.shadows=LightShadows.None;
        roadRumble=Sound(gameObject,NoiseClip("Distant earth rumble",8,0),.13f,true,0);roadRumble.pitch=.48f;roadRumble.Play();
        roadMetal=Sound(gameObject,NoiseClip("Distant debris creak",1.3f,1),.15f,false,0);roadMetal.pitch=.65f;
    }
    void TickRoadAtmosphere(){
        if(roadKey==null)return;
        float t=Time.time,dt=Time.deltaTime;
        RenderSettings.fogColor=new Color(.34f,.29f,.24f);
        RenderSettings.fogDensity=combatView?.030f:.040f+.006f*Mathf.Sin(t*.19f);
        if(cam!=null)cam.backgroundColor=RenderSettings.fogColor;
        roadFire.intensity=.20f+.08f*Mathf.Sin(t*9)+.04f*Mathf.Sin(t*17);
        roadBeacon.intensity=.10f+.25f*Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*2.8f)),8);
        for(int i=0;i<roadAsh.Count;i++){
            var a=roadAsh[i];if(a==null)continue;
            var p=a.localPosition;p.x+=dt*(.65f+.2f*Mathf.Sin(i+t));p.z+=dt*.15f;p.y+=dt*.12f*Mathf.Sin(t+i);
            if(p.x>12)p.x=-12;if(p.z>16)p.z=-16;
            a.localPosition=p;a.Rotate(25*dt,40*dt,0);
        }
        if(windAudio!=null)windAudio.volume=.23f+.07f*Mathf.Sin(t*.42f);
        if(!combatView){nextRoadMetal-=dt;if(nextRoadMetal<=0){nextRoadMetal=Random.Range(14f,29f);if(roadMetal!=null)roadMetal.Play();}}
    }
    void OnEnable(){if(zoneScore!=null)zoneScore.Play();if(roadRumble!=null)roadRumble.Play();if(windAudio!=null)windAudio.Play();if(breathAudio!=null&&!defeated)breathAudio.Play();oldFog=RenderSettings.fog;oldFogColor=RenderSettings.fogColor;oldFogMode=RenderSettings.fogMode;oldDensity=RenderSettings.fogDensity;RenderSettings.fog=true;RenderSettings.fogColor=new Color(.30f,.24f,.20f);RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.045f;fogApplied=true;}
    void OnDisable(){if(zoneScore!=null)zoneScore.Stop();if(fxSource!=null)fxSource.Stop();ClearPsychologicalEvents();if(zoneAccent!=null)zoneAccent.Stop();if(roadRumble!=null)roadRumble.Stop();if(roadMetal!=null)roadMetal.Stop();if(whisperAudio!=null)whisperAudio.Stop();if(branchAudio!=null)branchAudio.Stop();if(apparition!=null)apparition.SetActive(false);apparitionTime=0;if(combatAudio!=null)combatAudio.Stop();if(hitAudio!=null)hitAudio.Stop();if(windAudio!=null)windAudio.Stop();if(breathAudio!=null)breathAudio.Stop();if(stepAudio!=null)stepAudio.Stop();if(!fogApplied)return;RenderSettings.fog=oldFog;RenderSettings.fogColor=oldFogColor;RenderSettings.fogMode=oldFogMode;RenderSettings.fogDensity=oldDensity;fogApplied=false;}
    void OnDestroy(){foreach(var tex in wearTextures)if(tex!=null)Destroy(tex);foreach(var m in materials)if(m!=null)Destroy(m);foreach(var c in generatedAudio)if(c!=null)Destroy(c);}
    bool Free(Vector3 p){foreach(var b in obstacles)if(p.x>b.min.x&&p.x<b.max.x&&p.z>b.min.z&&p.z<b.max.z)return false;return true;}
    bool combatView;
    Vector3 combatPosition, cameraBase, explorationPlayerPosition;
    Quaternion explorationPlayerRotation;
    public void PlayerAction(string state){if(!combatView)return;PlayModel(playerAnimator,state,true);if(state=="Heal"){FXSound(2);Burst(player.position+Vector3.up,2);}else if(state=="Attack")FXSound(0);else if(state=="Hit"||state=="Death"){FXSound(3);Burst(player.position+Vector3.up,0);} }
    AudioSource fxSource;
    readonly AudioClip[] fxClips=new AudioClip[4];
    readonly Material[] fxMaterials=new Material[3];
    void FXSound(int kind){
        if(fxSource==null){fxSource=gameObject.AddComponent<AudioSource>();fxSource.playOnAwake=false;fxSource.spatialBlend=0;}
        if(fxClips[kind]==null){
            const int rate=22050;float duration=kind==2?.55f:.28f;int count=Mathf.RoundToInt(rate*duration);var data=new float[count];var rng=new System.Random(900+kind);
            for(int i=0;i<count;i++){float t=(float)i/rate;float env=Mathf.Sin(Mathf.PI*i/count)*Mathf.Exp(-t*5);float n=(float)(rng.NextDouble()*2-1);float f=kind==2?440+500*t:kind==1?720-900*t:kind==3?90:180-300*t;data[i]=env*(Mathf.Sin(2*Mathf.PI*f*t)*.55f+n*(kind==2?.04f:.35f));}
            var c=AudioClip.Create("Combat FX "+kind,count,1,rate,false);c.SetData(data,0);generatedAudio.Add(c);fxClips[kind]=c;
        }
        fxSource.PlayOneShot(fxClips[kind],.65f);
    }
    void Burst(Vector3 center,int kind){
        if(fxMaterials[kind]==null)fxMaterials[kind]=Make(kind==0?new Color(.65f,.12f,.08f):kind==1?new Color(1f,.7f,.22f):new Color(.45f,.85f,.4f));
        StartCoroutine(BurstRoutine(center,kind));
    }
    System.Collections.IEnumerator BurstRoutine(Vector3 center,int kind){
        int count=kind==1?18:9;var holder=new GameObject("Combat particles");holder.transform.SetParent(transform,false);var pieces=new GameObject[count];var velocities=new Vector3[count];
        for(int i=0;i<count;i++){pieces[i]=GameObject.CreatePrimitive(PrimitiveType.Cube);pieces[i].transform.SetParent(holder.transform,false);pieces[i].transform.position=center;pieces[i].transform.localScale=Vector3.one*(kind==1?.09f:.06f);pieces[i].GetComponent<Renderer>().sharedMaterial=fxMaterials[kind];var collider=pieces[i].GetComponent<Collider>();if(collider!=null)collider.enabled=false;float angle=i*2.399963f;velocities[i]=new Vector3(Mathf.Cos(angle),.7f+(i%3)*.35f,Mathf.Sin(angle))*(kind==1?2.4f:1.5f);}
        float elapsed=0;while(combatView&&elapsed<.45f){float dt=Time.unscaledDeltaTime;elapsed+=dt;for(int i=0;i<count;i++){pieces[i].transform.position+=velocities[i]*dt;velocities[i]+=Vector3.down*dt*3;pieces[i].transform.localScale=Vector3.one*(kind==1?.09f:.06f)*Mathf.Clamp01(1-elapsed/.45f);}yield return null;}Destroy(holder);
    }
    Quaternion combatRotation;
    float impactTime, impactStrength, attackTime, deathTime;
    bool combatDying, combatGuard;
    AudioSource combatAudio, hitAudio;
    GameObject regularCreature;
    public void PrepareGuardian(){
        if(regularCreature!=null)return;
        regularCreature=creature;regularCreature.SetActive(false);
        creature=new GameObject("Guardian of the Fifth Sun");creature.transform.SetParent(transform,false);creature.transform.position=new Vector3(0,0,13);
        var stone=Make(new Color(.32f,.30f,.24f));var gold=Make(new Color(.65f,.43f,.16f));var ember=Make(new Color(.85f,.22f,.08f));
        Part(creature.transform,"Torso",new Vector3(0,1.1f,0),new Vector3(.85f,1.1f,.5f),stone);
        Part(creature.transform,"Ritual mask",new Vector3(0,1.95f,.12f),new Vector3(.7f,.65f,.45f),gold);
        for(int side=-1;side<=1;side+=2){
            Part(creature.transform,"Eye",new Vector3(side*.16f,2,.37f),new Vector3(.12f,.10f,.06f),ember);
            Part(creature.transform,"Long upper arm",new Vector3(side*.63f,1.1f,0),new Vector3(.35f,1.2f,.4f),stone);
            Part(creature.transform,"Bent leg",new Vector3(side*.25f,.4f,0),new Vector3(.35f,.8f,.4f),stone);
        }
        Part(creature.transform,"Solar crest",new Vector3(0,2.4f,0),new Vector3(.9f,.25f,.25f),gold);
    }
    public void FinishGuardian(){SetCombatView(false);if(regularCreature==null)return;Destroy(creature);creature=regularCreature;regularCreature=null;creature.SetActive(true);}
    public void SetCombatView(bool active)
    {
        if(combatView==active||creature==null||cam==null)return;
        combatView=active;if(active)ClearPsychologicalEvents();attackTime=deathTime=0;combatDying=false;
        if(active){
            for(int i=0;i<4;i++){allyFallen[i]=false;allyMotion[i]=0;allyPose[i]=0;}
            combatPosition=creature.transform.position;combatRotation=creature.transform.rotation;
            creature.transform.rotation=Quaternion.identity;explorationPlayerPosition=player.position;explorationPlayerRotation=player.rotation;
            player.gameObject.SetActive(playerAnimator!=null);if(playerAnimator!=null){player.position=combatPosition+new Vector3(-.85f,0,2.1f);player.rotation=Quaternion.LookRotation(combatPosition-player.position);PlayModel(playerAnimator,"Idle",true);}
            cam.orthographic=false;cam.fieldOfView=50;
            cameraBase=combatPosition+new Vector3(0,regularCreature!=null?1.55f:1.15f,regularCreature!=null?6.5f:4.8f);
            cam.transform.position=cameraBase;cam.transform.LookAt(combatPosition+Vector3.up*.95f);
            if(combatAudio==null){combatAudio=Sound(gameObject,NoiseClip("Combat drone",5,0),.35f,true,0);hitAudio=Sound(gameObject,NoiseClip("Impact",.24f,2),.75f,false,0);}
            combatAudio.Play();
        }else{
            for(int i=0;i<4;i++)if(allies[i]!=null){allies[i].transform.position=explorationPlayerPosition;allies[i].transform.rotation=Quaternion.identity;foreach(Transform part in allies[i].transform)if(part.name=="Arm")part.localRotation=Quaternion.identity;}
            creature.transform.position=combatPosition;creature.transform.rotation=combatRotation;creature.transform.localScale=regularCreature!=null?Vector3.one:creatureShape;
            player.position=explorationPlayerPosition;player.rotation=explorationPlayerRotation;player.gameObject.SetActive(true);PlayModel(playerAnimator,"Idle",true);cam.orthographic=true;cam.orthographicSize=9;impactTime=0;
            if(combatAudio!=null)combatAudio.Stop();Follow();
        }
    }
    public void CombatImpact(bool strong){if(!combatView)return;impactTime=.32f;impactStrength=strong?.16f:.07f;if(hitAudio!=null)hitAudio.Play();if(creature!=null)Burst(creature.transform.position+Vector3.up*1.1f,strong?1:0);if(strong)FXSound(1);}
    public void CombatAttack(bool guard,bool special=false){if(!combatView)return;attackTime=.65f;combatGuard=guard;specialMotion=special;FXSound(special?1:guard?1:0);if(special&&creature!=null)Burst(creature.transform.position+Vector3.up,Expansion==5?2:1);}
    public void CombatDeath(){if(!combatView)return;combatDying=true;deathTime=0;if(creature!=null)Burst(creature.transform.position+Vector3.up*.8f,EnemyStyle>=7?1:0);}
    void LateUpdate()
    {
        if(zoneScore!=null){float target=combatView?.12f:NearShelter?.13f:.25f+(100-scoreSanity)*.0015f;zoneScore.volume=Mathf.MoveTowards(zoneScore.volume,target,Time.unscaledDeltaTime*.25f);}
        TickRoadAtmosphere();
        TickForestAtmosphere();
        TickZoneAtmosphere();
        TickEnvironmentalDetails();
        if(!combatView||creature==null)return;
        AnimateCreature(false);
        AnimateAllies();
        impactTime=Mathf.Max(0,impactTime-Time.unscaledDeltaTime);
        float pulse=impactTime/.32f;
        creature.transform.position=combatPosition+Vector3.back*Mathf.Sin(pulse*Mathf.PI)*impactStrength*2;
        cam.transform.position=cameraBase+Vector3.right*Mathf.Sin(impactTime*95)*pulse*impactStrength;
        if(attackTime>0){attackTime=Mathf.Max(0,attackTime-Time.unscaledDeltaTime);float lunge=Mathf.Sin(attackTime/.65f*Mathf.PI);creature.transform.position+=Vector3.forward*lunge*(specialMotion?2.1f:1.65f);if(specialMotion){creature.transform.position+=Vector3.up*lunge*(Forest||Expansion==6?.45f:.15f);}creature.transform.rotation=Quaternion.Euler(-lunge*(specialMotion?32:18),0,specialMotion?Mathf.Sin(lunge*Mathf.PI)*12:0);foreach(Transform part in creature.transform)if(part.name=="Long upper arm")part.localRotation=Quaternion.Euler(-15-lunge*85,0,0);cam.transform.position+=Vector3.right*Mathf.Sin(attackTime*90)*lunge*(combatGuard?.025f:.10f);if(attackTime==0)creature.transform.rotation=Quaternion.identity;}
        if(combatDying){deathTime=Mathf.Min(1,deathTime+Time.unscaledDeltaTime*1.6f);creature.transform.rotation=Quaternion.Euler(0,0,Mathf.SmoothStep(0,90,deathTime));creature.transform.position+=Vector3.down*Mathf.SmoothStep(0,.22f,deathTime);}
    }
    readonly GameObject[] allies=new GameObject[4];
    readonly float[] allyMotion=new float[4];
    readonly int[] allyPose=new int[4];
    readonly bool[] allyFallen=new bool[4];
    Vector3 CombatAllySpot(int i)=>combatPosition+new Vector3(i%2==0?-1.25f:1.25f,0,i<2?.85f:2.05f);
    public void AllyAction(int i,int pose){if(!combatView||i<0||i>=4||allies[i]==null)return;allyPose[i]=pose;allyMotion[i]=.55f;PlayModel(allyAnimators[i],pose==0?"Attack":pose==1?"Heal":pose==2?"Hit":pose==3?"Guard":"Death",true);if(pose==4)allyFallen[i]=true;}
    void AnimateAllies(){
        for(int i=0;i<4;i++){
            if(allies[i]==null||!allies[i].activeSelf)continue;
            var g=allies[i].transform;
            allyMotion[i]=Mathf.Max(0,allyMotion[i]-Time.unscaledDeltaTime);
            float wave=Mathf.Sin(allyMotion[i]/.55f*Mathf.PI);
            int pose=allyPose[i];var pos=CombatAllySpot(i);
            if(pose==0)pos=Vector3.Lerp(pos,combatPosition,.45f*wave);
            if(pose==2)pos+=Vector3.forward*.22f*wave;
            g.position=pos;
            var face=Quaternion.LookRotation(combatPosition-pos);
            if(allyAnimators[i]!=null){g.rotation=face;if(allyMotion[i]<=0&&!allyFallen[i]){var a=allyAnimators[i];if(a.GetCurrentAnimatorStateInfo(0).normalizedTime>=1)PlayModel(a,"Idle");}continue;}
            g.rotation=face*Quaternion.Euler(pose==2?-20*wave:pose==3?20*wave:0,0,allyFallen[i]?Mathf.Lerp(90,0,allyMotion[i]/.55f):0);
            foreach(Transform part in g)if(part.name=="Arm")part.localRotation=Quaternion.Euler((pose==0?-95:pose==1?-65:pose==3?-50:0)*wave,0,0);
        }
    }
    Vector3 AllySpot(int i)=>i==0?new Vector3(2,0,-6):i==1?new Vector3(-2,0,-7):i==2?new Vector3(2,0,-10):new Vector3(-2,0,-2);
    bool AllyLocal(int i)=>Expansion==0&&(i==0?!Forest&&!Village:i==1?Forest:Village);
    public int NearbyAlly(int mask){
        if(player==null)return -1;
        for(int i=0;i<4;i++)if((mask&(1<<i))==0&&AllyLocal(i)&&Vector3.Distance(player.position,AllySpot(i))<1.6f)return i;
        return -1;
    }
    public void SyncAllies(int mask,int[] health,bool combat){
        if(player==null)return;
        for(int i=0;i<4;i++){
            bool joined=(mask&(1<<i))!=0, visible=joined?(health[i]>0||(combat&&allyFallen[i])):AllyLocal(i)&&!combat;
            if(!visible){if(allies[i]!=null)allies[i].SetActive(false);continue;}
            if(allies[i]==null){
                var g=new GameObject("Survivor "+i);g.transform.SetParent(transform,false);allies[i]=g;
                allyAnimators[i]=AttachModel(g.transform,i==0?"Diego":i==1?"Valeria":i==2?"Alex":"Daniel");
                if(allyAnimators[i]==null){var shirt=Make(i==0?new Color(.27f,.52f,.12f):i==1?new Color(.42f,.09f,.55f):i==2?new Color(.15f,.17f,.20f):new Color(.56f,.45f,.45f));
                var face=Make(new Color(.78f,.56f,.40f));var hair=Make(new Color(.12f,.14f,.15f));var trousers=Make(i==3?new Color(.23f,.34f,.23f):new Color(.23f,.32f,.48f));
                Part(g.transform,"Torso",new Vector3(0,.95f,0),new Vector3(.48f,.55f,.28f),shirt);
                Part(g.transform,"Head",new Vector3(0,1.43f,0),new Vector3(.34f,.36f,.31f),face);
                Part(g.transform,"Hair",new Vector3(0,1.62f,0),new Vector3(.38f,.16f,.34f),hair);
                for(int side=-1;side<=1;side+=2){Part(g.transform,"Arm",new Vector3(side*.32f,.93f,0),new Vector3(.15f,.52f,.18f),shirt);Part(g.transform,"Leg",new Vector3(side*.13f,.36f,0),new Vector3(.21f,.65f,.22f),trousers);}
                }
                g.transform.position=joined?player.position:AllySpot(i);
            }
            allies[i].SetActive(true);
            if(combat){allies[i].transform.position=CombatAllySpot(i);continue;}
            allyMotion[i]=0;allyPose[i]=0;allyFallen[i]=false;allies[i].transform.rotation=Quaternion.identity;
            if(!joined){allies[i].transform.position=AllySpot(i);PlayModel(allyAnimators[i],"Idle");}
            else{
                var g=allies[i].transform;var goal=player.position+new Vector3(i%2==0?-.7f:.7f,0,-.8f-(i/2)*.8f);
                var p=g.position;var q=Vector3.MoveTowards(p,goal,5.6f*Time.deltaTime);
                if(Free(q))g.position=q;else if(Free(new Vector3(q.x,p.y,p.z)))g.position=new Vector3(q.x,p.y,p.z);else if(Free(new Vector3(p.x,p.y,q.z)))g.position=new Vector3(p.x,p.y,q.z);
                if((g.position-p).sqrMagnitude>.00001f)g.rotation=Quaternion.LookRotation(g.position-p);PlayModel(allyAnimators[i],(g.position-p).sqrMagnitude>.00001f?"Walk":"Idle");
            }
        }
    }
    void Follow(){if(cam==null||player==null)return;cam.transform.position=player.position+new Vector3(9,13,-9);cam.transform.LookAt(player.position);}
    public void Move(Keyboard k,float speedMultiplier=1f,bool stealth=false,bool sprinting=false)
    {
        if(player==null)return;
        var input=new Vector2((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0));
        var delta=(new Vector3(1,0,1)*input.x+new Vector3(-1,0,1)*input.y).normalized*Mathf.Min(1,input.magnitude)*3.5f*speedMultiplier*Time.deltaTime;
        var p=player.position;var q=p+new Vector3(delta.x,0,0);q.x=Mathf.Clamp(q.x,-5.5f,5.5f);if(Free(q))p=q;
        q=p+new Vector3(0,0,delta.z);q.z=Mathf.Clamp(q.z,-15,15);if(Free(q))p=q;if((p-player.position).sqrMagnitude>.000001f&&stepAudio!=null&&Time.time>=nextStep){stepAudio.Play();nextStep=Time.time+.38f;}sneaking=stealth;noiseRadius=(p-player.position).sqrMagnitude>.000001f?(stealth?1.2f:sprinting?9f:3.5f):0;bool moved=(p-player.position).sqrMagnitude>.000001f;player.position=p;if(playerAnimator!=null){if(delta.sqrMagnitude>.00001f)player.rotation=Quaternion.LookRotation(delta);PlayModel(playerAnimator,moved?(stealth?"Sneak":sprinting?"Run":"Walk"):"Idle");Follow();return;}if(delta.sqrMagnitude>.00001f){player.rotation=Quaternion.LookRotation(delta);float swing=Mathf.Sin(Time.time*12)*22;leftLeg.localRotation=Quaternion.Euler(swing,0,0);rightLeg.localRotation=Quaternion.Euler(-swing,0,0);}else{leftLeg.localRotation=Quaternion.identity;rightLeg.localRotation=Quaternion.identity;}Follow();
    }
}
