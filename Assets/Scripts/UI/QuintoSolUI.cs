using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using System;
using System.Collections.Generic;
using System.Collections;

// Standalone UI preview. Attach to an empty GameObject in a dedicated scene.
public class QuintoSolUI : MonoBehaviour
{
    enum ScreenId { Main, Hud, Pause, Equipment, Inventory, Notebook, Combat, Settings, Death, Story, Loot, Progress, Dialogue, Quests, Puzzle, Crafting, AllyDialogue, Party, AllyInventory, Camp, Decision, Ending, Victory }
    ScreenId screen, settingsReturn;
    Canvas canvas;
    RectTransform root;
    Font font;
    readonly List<Text> choices = new List<Text>();
    readonly List<Action> actions = new List<Action>();
    int selected, hp = 100, enemy = 60, medicine = 2;
    bool equipped, hard, hasCheckpoint, english, savedHard;
    float previousTimeScale = 1f;
    bool pausedByUI;
    const string SaveKey = "QuintoSol.Checkpoint.v1";
    [Serializable] class Checkpoint { public int hp, medicine, chapter, xp; public bool equipped, hard; public int[] bag, slots; public int weapon, skills; public bool forestNote,forestAltar; public int batteryVersion; public float battery; public int sanityVersion; public float sanity; public bool rested; public bool metMateo,helpedMateo,tradedMateo; public bool erranteDefeated,reportReward; public bool villageKeyFound,churchOpened; public bool drawerSearched,villageDocument,tabletSolved,guardianDefeated; public int gearVersion,armorMask,pipeWear,macheteWear; public int allyMask; public int[] allyHealth, allyTrust, allyWear, allyGear, allySupplies, allyWeaponType; public int departedMask,campRestMask,campTalkMask; public int[] decisions; public int personalMask, expansionWins, expansionPuzzles; public int survivalVersion; public float hunger,thirst,stamina; }
    string T(string es, string en) => english ? en : es;
    void Refresh(){int index=selected;Show(screen);selected=Mathf.Clamp(index,0,Mathf.Max(0,choices.Count-1));Highlight();}
    void ToggleLanguage(){english=!english;PlayerPrefs.SetInt("QS.Language",english?1:0);PlayerPrefs.Save();Refresh();}
    void ChangeVolume(){AudioListener.volume=AudioListener.volume>=.99f?0:Mathf.Min(1,AudioListener.volume+.1f);PlayerPrefs.SetFloat("QS.Volume",AudioListener.volume);PlayerPrefs.Save();Refresh();}
    void SetPaused(bool pause){if(pause&&!pausedByUI){previousTimeScale=Time.timeScale;Time.timeScale=0;pausedByUI=true;}else if(!pause&&pausedByUI){Time.timeScale=previousTimeScale;pausedByUI=false;}}
    void OnDisable(){StopPrologue();SetPaused(false);if(road!=null)road.gameObject.SetActive(false);}
    AccidentRoad road;
    void SyncRoad(ScreenId next){
        if(road!=null&&next!=ScreenId.Combat)road.SetCombatView(false);
        if(next==ScreenId.Main&&road!=null){road.gameObject.SetActive(false);Destroy(road.gameObject);road=null;}
        bool visible=next==ScreenId.Combat||next==ScreenId.Victory||(Exploring&&(next==ScreenId.Hud||next==ScreenId.Pause||next==ScreenId.Inventory||next==ScreenId.Equipment||next==ScreenId.Notebook||next==ScreenId.Loot||next==ScreenId.Progress||next==ScreenId.Crafting||next==ScreenId.Puzzle||next==ScreenId.Quests||next==ScreenId.Decision||next==ScreenId.Camp||next==ScreenId.AllyInventory||next==ScreenId.Party||next==ScreenId.AllyDialogue||next==ScreenId.Dialogue||next==ScreenId.Settings));
        if(visible&&road!=null&&(road.Forest!=(chapter==3)||road.Village!=(chapter==4)||road.Expansion!=(chapter>=5?chapter:0))){road.gameObject.SetActive(false);Destroy(road.gameObject);road=null;}
        if(visible&&road==null){road=new GameObject(chapter==3?"Aire Libre Forest":"Accident Road Prototype").AddComponent<AccidentRoad>();road.Build(chapter==3,chapter==4,chapter>=5?chapter:0);if(chapter==4){if(villageKeyFound)road.TakeVillageKey();if(churchOpened)road.OpenChurch();}road.SetFlashlight(torchOn);if((chapter==3&&erranteDefeated)||(chapter>=5&&ExpansionCleared))road.RestoreDefeatedEncounter();}
        if(road!=null){road.gameObject.SetActive(visible);if(next==ScreenId.Combat)road.SetCombatView(true);if(visible)road.SyncAllies(allyMask,VisibleAllyHealth(),next==ScreenId.Combat);}
    }
    void ReadCheckpoint(){if(!PlayerPrefs.HasKey(SaveKey))return;try{var c=JsonUtility.FromJson<Checkpoint>(PlayerPrefs.GetString(SaveKey));if(c==null||c.hp<=0||c.hp>100||c.medicine<0||c.hard)return;var validBag=new List<int>();if(c.bag!=null)foreach(int item in c.bag)if(item>=0&&item<=16&&item!=1&&validBag.Count<12)validBag.Add(item);savedBag=validBag.ToArray();savedSlots=c.slots!=null&&c.slots.Length==3?(int[])c.slots.Clone():new[]{1,-1,-1};for(int i=0;i<3;i++)savedSlots[i]=Mathf.Clamp(savedSlots[i],-1,16);savedHunger=c.survivalVersion==1?Mathf.Clamp(c.hunger,0,100):100;savedThirst=c.survivalVersion==1?Mathf.Clamp(c.thirst,0,100):100;savedStamina=c.survivalVersion==1?Mathf.Clamp(c.stamina,0,100):100;savedAllyGear=c.allyGear!=null&&c.allyGear.Length==4?c.allyGear:new int[4];savedAllySupplies=c.allySupplies!=null&&c.allySupplies.Length==8?c.allySupplies:new int[8];savedAllyWeaponType=c.allyWeaponType!=null&&c.allyWeaponType.Length==4?c.allyWeaponType:new[]{0,1,2,3};savedAllyWear=c.allyWear!=null&&c.allyWear.Length==4?(int[])c.allyWear.Clone():new[]{30,25,45,35};savedExpansionWins=c.expansionWins;savedExpansionPuzzles=c.expansionPuzzles|c.expansionWins;savedPersonalMask=c.personalMask&15;savedDecisions=c.decisions!=null&&c.decisions.Length==5?(int[])c.decisions.Clone():new int[5];savedCampRestMask=c.campRestMask;savedCampTalkMask=c.campTalkMask;savedDepartedMask=c.departedMask&15;savedAllyTrust=c.allyTrust!=null&&c.allyTrust.Length==4?(int[])c.allyTrust.Clone():new[]{60,60,60,60};savedAllyMask=c.allyMask&15;savedAllyHealth=c.allyHealth!=null&&c.allyHealth.Length==4?(int[])c.allyHealth.Clone():new int[4];for(int i=0;i<4;i++){savedAllyWeaponType[i]=Mathf.Clamp(savedAllyWeaponType[i],0,3);savedAllyWear[i]=Mathf.Clamp(savedAllyWear[i],0,allyWearMax[savedAllyWeaponType[i]]);savedAllyHealth[i]=Mathf.Clamp(savedAllyHealth[i],0,allyMax[i]);savedAllyTrust[i]=Mathf.Clamp(savedAllyTrust[i],0,100);savedAllyGear[i]=Mathf.Clamp(savedAllyGear[i],0,1);savedAllySupplies[i*2]=Mathf.Clamp(savedAllySupplies[i*2],0,4);savedAllySupplies[i*2+1]=Mathf.Clamp(savedAllySupplies[i*2+1],0,4-savedAllySupplies[i*2]);}for(int i=0;i<5;i++)savedDecisions[i]=Mathf.Clamp(savedDecisions[i],0,2);savedWeapon=c.weapon==2||c.weapon==3?c.weapon:-1;savedArmor=c.armorMask&31;savedPipe=c.gearVersion==1?Mathf.Clamp(c.pipeWear,0,30):30;savedMachete=c.gearVersion==1?Mathf.Clamp(c.macheteWear,0,45):45;savedSkills=c.skills&31;savedSanity=c.sanityVersion==1?Mathf.Clamp(c.sanity,0,100):100;savedRested=c.rested;savedDrawer=c.drawerSearched;savedDocument=c.villageDocument;savedTablet=c.tabletSolved;savedGuardian=c.guardianDefeated;savedVillageKey=c.villageKeyFound;savedChurchOpened=c.churchOpened;savedErranteDefeated=c.erranteDefeated;savedReportReward=c.reportReward;savedMetMateo=c.metMateo;savedHelpedMateo=c.helpedMateo;savedTradedMateo=c.tradedMateo;savedBattery=c.batteryVersion==1?Mathf.Clamp(c.battery,0,100):100;savedForestNote=c.forestNote;savedForestAltar=c.forestAltar;savedHp=c.hp;savedMedicine=Mathf.Clamp(c.medicine,0,12-savedBag.Length);savedEquipped=c.equipped&&savedWeapon>=0;savedHard=c.hard;savedChapter=Mathf.Clamp(c.chapter,0,8);savedXp=Mathf.Max(0,c.xp);hasCheckpoint=true;}catch(Exception){hasCheckpoint=false;}}
    void Craft(int recipe){
        if(road==null||!road.NearWorkbench)return;
        if(recipe==1&&!villageDocument){message=T("Encuentra el documento del pueblo para desbloquear la receta.","Find the village document to unlock the recipe.");Refresh();return;}
        if(recipe>=2&&(Quantity(recipe)==0||Durability(recipe)>=(recipe==2?30:45))){message=T("No tienes un arma que necesite reparación.","No weapon needs repair.");Refresh();return;}
        int scrap=recipe==0?0:recipe==1?2:1,cloth=recipe==0?1:0;
        if(Quantity(12)<scrap||Quantity(13)<cloth||Quantity(14)<1){message=T("Materiales insuficientes.","Not enough materials.");Refresh();return;}
        for(int i=0;i<scrap;i++)bag.Remove(12);for(int i=0;i<cloth;i++)bag.Remove(13);bag.Remove(14);
        if(recipe==0)bag.Add(0);
        else if(recipe==1){if(Quantity(2)==0)pipeWear=30;bag.Add(2);}
        else if(recipe==2)pipeWear=Mathf.Min(30,pipeWear+15);
        else macheteWear=Mathf.Min(45,macheteWear+20);
        message=T("Trabajo completado.","Work completed.");Refresh();
    }
    int armorMask,savedArmor,pipeWear=30,macheteWear=45,savedPipe=30,savedMachete=45;
    bool Armor(int id)=>Quantity(id)>0&&(armorMask&(1<<(id-7)))!=0;
    int Durability(int id)=>id==2?pipeWear:macheteWear;
    bool Armed=>equipped&&(weapon==2||weapon==3)&&Quantity(weapon)>0&&Durability(weapon)>0;
    void WearWeapon(){if(!Armed)return;int id=weapon;if(id==2)pipeWear--;else macheteWear--;if(Durability(id)<=0){bag.Remove(id);weapon=-1;equipped=false;message+=T(" | Arma rota"," | Weapon broken");if(Quantity(id)>0){if(id==2)pipeWear=30;else macheteWear=45;}}}
    int[] savedBag=new int[0],savedSlots={1,-1,-1};int savedWeapon=-1;
    int savedHp, savedMedicine, chapter, savedChapter, xp, savedXp;
    bool storyEncounter;
    [SerializeField] Font officialFont;
    [SerializeField] Sprite[] chapterArt;
    [SerializeField] Sprite[] prologueFrames;
    [SerializeField] AudioClip engineSound, crashSound;
    AudioSource prologueAudio;
    Coroutine prologueRoutine;
    int prologueStep;
    Text prologueText;
    string fullDialogue;
    bool typing, crashing;
    RectTransform prologueArt;
    void StopPrologue(){if(prologueRoutine!=null)StopCoroutine(prologueRoutine);prologueRoutine=null;typing=false;crashing=false;if(prologueAudio!=null)prologueAudio.Stop();}
    IEnumerator RevealDialogue(){typing=true;prologueText.text="";foreach(char c in fullDialogue){prologueText.text+=c;yield return new WaitForSecondsRealtime(.025f);}typing=false;prologueRoutine=null;}
    void NextPrologue(){if(crashing)return;if(typing){StopCoroutine(prologueRoutine);prologueRoutine=null;typing=false;prologueText.text=fullDialogue;return;}if(prologueStep<2){prologueStep++;Show(ScreenId.Story);}else if(prologueStep==2){prologueRoutine=StartCoroutine(Crash());}else if(prologueStep<4){prologueStep++;Show(ScreenId.Story);}else{chapter=1;Show(ScreenId.Story);}}
    IEnumerator Crash(){crashing=true;if(prologueAudio!=null){prologueAudio.Stop();if(crashSound!=null)prologueAudio.PlayOneShot(crashSound);}float elapsed=0;while(elapsed<1.1f){elapsed+=Time.unscaledDeltaTime;if(prologueArt!=null)prologueArt.anchoredPosition=UnityEngine.Random.insideUnitCircle*18;yield return null;}if(prologueArt!=null)prologueArt.anchoredPosition=Vector2.zero;var fade=Panel("Accident fade",Vector2.zero,Vector2.one,Color.clear).GetComponent<Image>();elapsed=0;while(elapsed<.7f){elapsed+=Time.unscaledDeltaTime;fade.color=new Color(0,0,0,Mathf.Clamp01(elapsed/.7f));yield return null;}yield return new WaitForSecondsRealtime(1.2f);prologueRoutine=null;crashing=false;prologueStep=3;Show(ScreenId.Story);}
    void BuildPrologue(){Panel("Prologue background",Vector2.zero,Vector2.one,new Color32(20,23,18,255));prologueArt=Panel("Combi art",new Vector2(.04f,.27f),new Vector2(.96f,.92f),Color.white);var img=prologueArt.GetComponent<Image>();Sprite frame=prologueFrames!=null&&prologueStep<prologueFrames.Length?prologueFrames[prologueStep]:null;if(frame==null&&chapterArt!=null&&chapterArt.Length>0)frame=chapterArt[0];if(frame!=null){img.sprite=frame;img.preserveAspect=true;}else img.color=Color.clear;Label(root,T("EL ÚLTIMO VIAJE","THE LAST RIDE"),new Vector2(.1f,.92f),new Vector2(.9f,.99f),38,bone);var dialogue=Panel("Dialogue",new Vector2(.05f,.025f),new Vector2(.95f,.26f),dark);string[] es={"Regresas de clases. El motor de la combi rompe el silencio.","Pasajero: ¿Sentiste eso? Está temblando...","Conductor: ¡Sujétense! ¡No puedo controlar la combi!","Todo queda en silencio. La niebla cubre la carretera.","...Mi cabeza... ¿Qué pasó?"};string[] en={"You ride home from school. The engine breaks the silence.","Passenger: Did you feel that? The ground is shaking...","Driver: Hold on! I cannot control the van!","Everything falls silent. Fog covers the road.","...My head... What happened?"};fullDialogue=(english?en:es)[prologueStep];prologueText=Label(dialogue,"",new Vector2(.04f,.25f),new Vector2(.96f,.95f),36,bone);Label(dialogue,T("ENTER — Continuar","ENTER — Continue"),new Vector2(.55f,.02f),new Vector2(.98f,.25f),24,bone);if(engineSound!=null&&prologueStep<3){prologueAudio.clip=engineSound;prologueAudio.loop=true;prologueAudio.Play();}prologueRoutine=StartCoroutine(RevealDialogue());}

    readonly string[] chaptersES = {"El último viaje", "El despertar", "Aire Libre", "La primera criatura", "El símbolo", "Fin de la demo"};
    readonly string[] chaptersEN = {"The last ride", "Awakening", "Aire Libre", "The first creature", "The symbol", "End of demo"};
    readonly string[] storyES = {"Regresas de clases en la combi. Un pasajero murmura: ¿Sentiste eso? La tierra tiembla. El conductor pierde el control. Todo queda en silencio.", "Despiertas junto a la carretera, entre polvo y niebla. No recuerdas tu nombre. Debes encontrar ayuda.", "Las calles de Aire Libre están vacías. Encuentras una nota: El temblor no fue natural. Algo se mueve cerca.", "Una figura deformada bloquea el camino. Puedes luchar o intentar escapar.", "Encuentras un símbolo antiguo. Algo rompió el equilibrio. ¿Quién lo hizo y por qué sigues con vida?", "Has sobrevivido al primer recorrido. El misterio de Aire Libre apenas comienza."};
    readonly string[] storyEN = {"You ride home from school. A passenger whispers: Did you feel that? The earth shakes. The driver loses control. Silence.", "You wake beside the road in dust and fog. You cannot remember your name. Find help.", "The streets of Aire Libre are empty. A note reads: The quake was not natural. Something moves nearby.", "A twisted figure blocks the road. Fight or try to escape.", "You find an ancient symbol. Something broke the balance. Who did it, and why are you alive?", "You survived the first journey. The mystery of Aire Libre has only begun."};
    bool savedEquipped;
    string message = "";
    readonly Color dark = new Color32(53,67,45,255);
    readonly Color bone = new Color32(227,216,196,255);
    readonly Color moss = new Color32(139,148,103,255);
    readonly Color brown = new Color32(75,56,34,255);

    CanvasGroup uiFade;
    AudioSource uiAudio;
    AudioClip uiMove,uiConfirm;
    bool uiShown;
    float uiFadeStart;
    AudioClip MakeUITone(string name,float hz,float duration)
    {
        int rate=22050,n=Mathf.RoundToInt(rate*duration);var samples=new float[n];
        for(int i=0;i<n;i++){float t=i/(float)rate;float envelope=Mathf.Min(1,t/.008f)*Mathf.Pow(1-i/(float)n,2);samples[i]=Mathf.Sin(2*Mathf.PI*hz*t)*envelope*.22f;}
        var clip=AudioClip.Create(name,n,1,rate,false);clip.SetData(samples,0);return clip;
    }
    void UISound(bool confirm){if(uiAudio!=null)uiAudio.PlayOneShot(confirm?uiConfirm:uiMove,.55f);}
    RectTransform healthFill,sanityFill;
    float shownHealth=1,shownSanity=1;
    readonly List<Image> injuryEdges=new List<Image>();
    string notice="";float noticeUntil;Text noticeText;Image noticeBack;
    void Notify(string value){notice=Time.unscaledTime<noticeUntil?notice+" | "+value:value;noticeUntil=Time.unscaledTime+3f;}
    void BuildFeedback(){
        for(int i=0;i<4;i++){Vector2 min=i==0?Vector2.zero:i==1?new Vector2(.98f,0):i==2?Vector2.zero:new Vector2(0,.98f);Vector2 max=i==0?new Vector2(.02f,1):i==1?Vector2.one:i==2?new Vector2(1,.02f):Vector2.one;var edge=Panel("Injury edge",min,max,Color.clear).GetComponent<Image>();edge.raycastTarget=false;injuryEdges.Add(edge);}
        noticeBack=Panel("Notification",new Vector2(.25f,.76f),new Vector2(.63f,.82f),Color.clear).GetComponent<Image>();noticeBack.raycastTarget=false;noticeText=Label(noticeBack.transform,"",Vector2.zero,Vector2.one,24,bone);noticeText.raycastTarget=false;
    }
    Image cinematicFade, damageOverlay;
    readonly List<Image> cinematicEdges=new List<Image>();
    AudioClip victoryTone, defeatTone;
    float cinematicStart=-100, cinematicDuration=.6f, damageUntil;
    int fxPreviousHP=100, fxChapter=-1;
    bool fxReady;
    Image FXImage(Transform parent,string name,Vector2 min,Vector2 max){
        var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);
        var rt=go.GetComponent<RectTransform>();rt.anchorMin=min;rt.anchorMax=max;rt.offsetMin=rt.offsetMax=Vector2.zero;
        var im=go.GetComponent<Image>();im.color=Color.clear;im.raycastTarget=false;return im;
    }
    void SetupCinematicFX(){
        var go=new GameObject("Cinematic overlay",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));go.transform.SetParent(transform,false);
        var c=go.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=100;
        var sc=go.GetComponent<CanvasScaler>();sc.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;sc.referenceResolution=new Vector2(1920,1080);
        for(int i=0;i<4;i++)for(int j=0;j<6;j++){
            float a=j*.012f,b=(j+1)*.012f;
            Vector2 min=i==0?new Vector2(a,0):i==1?new Vector2(1-b,0):i==2?new Vector2(0,a):new Vector2(0,1-b);
            Vector2 max=i==0?new Vector2(b,1):i==1?new Vector2(1-a,1):i==2?new Vector2(1,b):new Vector2(1,1-a);
            cinematicEdges.Add(FXImage(go.transform,"Vignette",min,max));
        }
        damageOverlay=FXImage(go.transform,"Damage flash",Vector2.zero,Vector2.one);
        cinematicFade=FXImage(go.transform,"Cinematic fade",Vector2.zero,Vector2.one);
        victoryTone=MakeResultTone(true);defeatTone=MakeResultTone(false);
    }
    AudioClip MakeResultTone(bool won){
        const int rate=22050;int count=rate*2;var samples=new float[count];float[] notes=won?new float[]{220,293.66f,349.23f,440}:new float[]{196,164.81f,130.81f,98};
        for(int i=0;i<count;i++){float t=(float)i/rate;int n=Mathf.Min(3,(int)(t/.4f));float local=t-n*.4f;float env=Mathf.Min(1,local*35)*Mathf.Exp(-local*4)*Mathf.Clamp01((2-t)*5);samples[i]=.25f*env*(Mathf.Sin(2*Mathf.PI*notes[n]*local)+.3f*Mathf.Sin(4*Mathf.PI*notes[n]*local));}
        var clip=AudioClip.Create(won?"Victory motif":"Defeat motif",count,1,rate,false);clip.SetData(samples,0);return clip;
    }
    void CinematicScreen(ScreenId next){
        if(cinematicFade==null)return;
        bool changed=!fxReady||screen!=next;
        if(next==ScreenId.Main){damageUntil=0;fxPreviousHP=hp;fxChapter=-1;}
        if(changed&&(next==ScreenId.Combat||next==ScreenId.Death||next==ScreenId.Victory||next==ScreenId.Ending)||next==ScreenId.Hud&&fxChapter!=chapter){
            cinematicStart=Time.unscaledTime;cinematicDuration=next==ScreenId.Death?1.5f:next==ScreenId.Combat?.65f:next==ScreenId.Ending?1.4f:.9f;
        }
        if(changed&&uiAudio!=null){if(next==ScreenId.Victory)uiAudio.PlayOneShot(victoryTone,.7f);else if(next==ScreenId.Death)uiAudio.PlayOneShot(defeatTone,.7f);}
        if(next==ScreenId.Hud)fxChapter=chapter;
        fxReady=true;
    }
    void TickCinematicFX(){
        if(cinematicFade==null)return;
        float now=Time.unscaledTime;bool active=screen==ScreenId.Hud||screen==ScreenId.Combat;
        if(active&&hp<fxPreviousHP)damageUntil=now+.32f;
        fxPreviousHP=hp;
        damageOverlay.color=new Color(.65f,.025f,.02f,active?.25f*Mathf.Clamp01((damageUntil-now)/.32f):0);
        float injury=active?Mathf.Clamp01((25-hp)/25f):0;
        float stress=active?Mathf.Clamp01((65-sanity)/65f):0;
        for(int i=0;i<cinematicEdges.Count;i++){float weight=1-(i%6)/6f;float alpha=weight*(injury*(.38f+.07f*Mathf.Sin(now*3))+stress*(.15f+.04f*Mathf.Sin(now*2)));cinematicEdges[i].color=new Color(.09f+injury*.15f,.015f,.025f+stress*.08f,alpha);}
        cinematicFade.color=new Color(0,0,0,1-Mathf.SmoothStep(0,1,Mathf.Clamp01((now-cinematicStart)/cinematicDuration)));
    }
    void LateUpdate(){
        TickCinematicFX();
        if(screen==ScreenId.Ending&&endingCaption!=null){int n=Mathf.Clamp(Mathf.FloorToInt((Time.unscaledTime-endingCaptionStart)*38),0,endingCaptionFull.Length);if(endingCaption.text.Length<n)endingCaption.text=endingCaptionFull.Substring(0,n);}
        if(uiFade!=null)uiFade.alpha=Mathf.Lerp(.35f,1,Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.unscaledTime-uiFadeStart)/.18f)));
        if(screen==ScreenId.Combat){for(int i=0;i<7;i++){combatShown[i]=Mathf.MoveTowards(combatShown[i],combatGoal[i],Time.unscaledDeltaTime*1.8f);if(combatFills[i]!=null)combatFills[i].anchorMax=new Vector2(combatShown[i],1);}if(combatFlash!=null){float intro=Mathf.Clamp01((combatIntro-Time.unscaledTime)/.55f);float flash=Mathf.Clamp01((criticalUntil-Time.unscaledTime)/.18f);combatFlash.color=intro>0?new Color(0,0,0,intro):new Color(1,.75f,.35f,flash*.22f);}}
        shownHealth=Mathf.MoveTowards(shownHealth,hp/100f,Time.unscaledDeltaTime*1.8f);shownSanity=Mathf.MoveTowards(shownSanity,sanity/100f,Time.unscaledDeltaTime*1.8f);
        if(healthFill!=null)healthFill.anchorMax=new Vector2(.04f+.215f*shownHealth,.108f);
        if(sanityFill!=null)sanityFill.anchorMax=new Vector2(.66f+.29f*shownSanity,.758f);
        float injury=hp<25?(1-hp/25f)*(.24f+.08f*Mathf.Sin(Time.unscaledTime*4)):0;
        foreach(var edge in injuryEdges)if(edge!=null)edge.color=new Color(.55f,.04f,.03f,injury);
        if(noticeText!=null&&noticeBack!=null){float alpha=Mathf.Clamp01((noticeUntil-Time.unscaledTime)*2);noticeText.text=alpha>0?notice:"";noticeText.color=new Color(bone.r,bone.g,bone.b,alpha);noticeBack.color=new Color(.08f,.10f,.07f,alpha*.9f);}
    }
    void Start()
    {
        english=PlayerPrefs.GetInt("QS.Language",0)==1;
        AudioListener.volume=Mathf.Clamp01(PlayerPrefs.GetFloat("QS.Volume",1));
        ApplyVideoSettings();
        ReadCheckpoint();
        prologueAudio=gameObject.AddComponent<AudioSource>();prologueAudio.playOnAwake=false;prologueAudio.spatialBlend=0;
        font = officialFont != null ? officialFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var go = new GameObject("Quinto Sol Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        go.transform.SetParent(transform, false);
        canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920,1080);
        root = go.GetComponent<RectTransform>();
        uiFade=go.AddComponent<CanvasGroup>();
        uiAudio=gameObject.AddComponent<AudioSource>();uiAudio.playOnAwake=false;uiAudio.spatialBlend=0;
        uiMove=MakeUITone("UI selection",220,.065f);uiConfirm=MakeUITone("UI confirm",330,.13f);
        SetupCinematicFX();
        Show(ScreenId.Main);
    }

    RectTransform Panel(string name, Vector2 min, Vector2 max, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(root,false);
        var r = go.GetComponent<RectTransform>();
        r.anchorMin=min; r.anchorMax=max; r.offsetMin=Vector2.zero; r.offsetMax=Vector2.zero;
        go.GetComponent<Image>().color=color;
        return r;
    }

    Text Label(Transform parent, string value, Vector2 min, Vector2 max, int size, Color color)
    {
        var go=new GameObject("Text",typeof(RectTransform),typeof(Text));
        go.transform.SetParent(parent,false);
        var r=go.GetComponent<RectTransform>();
        r.anchorMin=min; r.anchorMax=max; r.offsetMin=Vector2.zero; r.offsetMax=Vector2.zero;
        var t=go.GetComponent<Text>(); t.font=font; t.text=value; t.fontSize=size;
        t.color=color; t.alignment=TextAnchor.MiddleCenter; t.raycastTarget=false;
        return t;
    }

    void Option(string name, Action action)
    {
        int i=choices.Count;
        if(screen==ScreenId.Main)
        {
            float my=.56f-i*.095f;
            var button=Panel(name,new Vector2(.10f,my),new Vector2(.46f,my+.073f),dark);
            choices.Add(Label(button,name,new Vector2(.07f,0),new Vector2(.95f,1),32,bone));
            choices[i].alignment=TextAnchor.MiddleLeft;
            actions.Add(action);
            return;
        }
        float y=(screen==ScreenId.Story?.12f:.70f)-i*.085f;
        var p=Panel(name,new Vector2(.31f,y),new Vector2(.69f,y+.065f),bone);
        choices.Add(Label(p,name,Vector2.zero,Vector2.one,32,dark));
        actions.Add(action);
    }

    void Highlight()
    {
        for(int i=0;i<choices.Count;i++)
        {
            if(screen==ScreenId.Combat)
            {
                choices[i].transform.parent.GetComponent<Image>().color=i==selected?new Color32(88,94,64,255):new Color32(35,42,32,255);
                choices[i].color=i==selected?new Color32(230,207,155,255):bone;
                continue;
            }
            if(screen==ScreenId.Settings||screen==ScreenId.Notebook||screen==ScreenId.Progress||screen==ScreenId.Equipment||screen==ScreenId.Camp||screen==ScreenId.Main||screen==ScreenId.Pause||screen==ScreenId.Party||screen==ScreenId.Dialogue||screen==ScreenId.AllyDialogue)
            {
                choices[i].transform.parent.GetComponent<Image>().color=i==selected?new Color32(88,94,64,255):new Color32(35,42,32,255);
                choices[i].color=i==selected?bone:new Color32(178,178,153,255);
                continue;
            }
            choices[i].transform.parent.GetComponent<Image>().color=i==selected?moss:bone;
            choices[i].color=dark;
        }
    }

    Text dialogueText;
    string dialogueFull="";
    float dialogueStart;
    void DialogueOption(string name,Action action)
    {
        float y=.64f-choices.Count*.095f;
        var p=Panel(name,new Vector2(.49f,y),new Vector2(.94f,y+.078f),new Color32(35,42,32,255));
        var t=Label(p,name,new Vector2(.04f,0),new Vector2(.97f,1),26,bone);
        t.alignment=TextAnchor.MiddleLeft;choices.Add(t);actions.Add(action);
    }
    readonly Dictionary<string,Texture2D> portraitCache=new Dictionary<string,Texture2D>();
    void CharacterPortrait(Transform target,string name,int size)
    {
        var sprite=Resources.Load<Sprite>("QuintoSolPortraits/"+name);
        if(sprite!=null){var img=target.GetComponent<Image>();img.sprite=sprite;img.color=Color.white;img.preserveAspect=true;return;}
        if(!portraitCache.TryGetValue(name,out var texture))
        {
            var prefab=Resources.Load<GameObject>("QuintoSolCharacters/"+name);
            if(prefab==null&&name=="Axel")prefab=Resources.Load<GameObject>("QuintoSolCharacters/Alex");
            if(prefab!=null)
            {
                var stage=new GameObject("Portrait capture");
                stage.transform.position=new Vector3(0,-1000,0);
                var model=Instantiate(prefab,stage.transform);
                model.transform.localPosition=Vector3.zero;model.transform.localRotation=Quaternion.identity;
                foreach(var tr in model.GetComponentsInChildren<Transform>(true))tr.gameObject.layer=31;
                foreach(var b in model.GetComponentsInChildren<Behaviour>(true))b.enabled=false;
                var renderers=model.GetComponentsInChildren<Renderer>();
                if(renderers.Length>0)
                {
                    Bounds bounds=renderers[0].bounds;
                    foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
                    float h=Mathf.Max(.01f,bounds.size.y);
                    Vector3 focus=bounds.center+Vector3.up*h*.29f;
                    var cameraObject=new GameObject("Portrait camera",typeof(Camera));
                    cameraObject.transform.SetParent(stage.transform,false);
                    var cam=cameraObject.GetComponent<Camera>();cam.enabled=false;
                    cam.transform.position=focus+new Vector3(.12f,0,1)*h*2;
                    cam.transform.LookAt(focus);cam.orthographic=true;cam.orthographicSize=h*.29f;
                    cam.nearClipPlane=.01f;cam.farClipPlane=h*5+1;
                    cam.cullingMask=1<<31;cam.clearFlags=CameraClearFlags.SolidColor;
                    cam.backgroundColor=new Color32(48,57,43,255);
                    var lightObject=new GameObject("Portrait light",typeof(Light));
                    lightObject.transform.SetParent(stage.transform,false);
                    lightObject.transform.rotation=Quaternion.Euler(25,165,0);
                    var lamp=lightObject.GetComponent<Light>();lamp.type=LightType.Directional;lamp.intensity=1.5f;lamp.cullingMask=1<<31;lamp.shadows=LightShadows.None;
                    var rt=RenderTexture.GetTemporary(256,256,24,RenderTextureFormat.ARGB32);
                    var previous=RenderTexture.active;
                    try{
                        cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
                        texture=new Texture2D(256,256,TextureFormat.RGB24,false);
                        texture.ReadPixels(new Rect(0,0,256,256),0,0);texture.Apply();
                        portraitCache[name]=texture;
                    }catch(Exception ex){Debug.LogWarning("Portrait "+name+": "+ex.Message);}
                    finally{cam.targetTexture=null;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);}
                }
                stage.SetActive(false);Destroy(stage);
            }
        }
        if(texture!=null){
            var go=new GameObject("Character portrait",typeof(RectTransform),typeof(RawImage));
            go.transform.SetParent(target,false);
            var rect=go.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            var image=go.GetComponent<RawImage>();image.texture=texture;image.raycastTarget=false;
        }else Label(target,name.Substring(0,1),Vector2.zero,Vector2.one,size,bone);
    }
    void OnDestroy(){if(endingScore!=null)Destroy(endingScore);if(endingPixelSprite!=null)Destroy(endingPixelSprite);if(endingPixelTexture!=null)Destroy(endingPixelTexture);if(victoryTone!=null)Destroy(victoryTone);if(defeatTone!=null)Destroy(defeatTone);if(uiMove!=null)Destroy(uiMove);if(uiConfirm!=null)Destroy(uiConfirm);foreach(var texture in portraitCache.Values)if(texture!=null)Destroy(texture);}

    void BuildDialogue(bool mateo)
    {
        int i=talkingAlly;
        if(!mateo&&(i<0||i>=4)){Show(ScreenId.Hud);return;}
        bool joined=!mateo&&AllyAlive(i);
        string name=mateo?"Mateo":AllyName(i);
        Color gold=new Color32(174,145,91,255),panel=new Color32(22,23,21,235);
        Panel("Dialogue shade",Vector2.zero,Vector2.one,new Color32(12,14,12,155));
        Panel("Dialogue card",new Vector2(.05f,.08f),new Vector2(.46f,.92f),panel);
        Panel("Dialogue responses",new Vector2(.48f,.08f),new Vector2(.95f,.92f),panel);
        Label(root,name.ToUpperInvariant(),new Vector2(.07f,.80f),new Vector2(.44f,.90f),44,bone);
        Label(root,mateo?T("Superviviente","Survivor"):AllyRole(i),new Vector2(.07f,.74f),new Vector2(.44f,.80f),26,gold);
        var portrait=Panel("Portrait",new Vector2(.19f,.52f),new Vector2(.32f,.73f),new Color32(65,77,57,255));
        CharacterPortrait(portrait,name,76);
        dialogueFull=mateo?dialogueLine:joined?AllyMood(i):AllyStory(i);
        dialogueText=Label(root,"",new Vector2(.075f,.28f),new Vector2(.435f,.51f),29,bone);
        dialogueText.alignment=TextAnchor.MiddleLeft;dialogueStart=Time.unscaledTime;
        if(joined){
            CombatBar(new Vector2(.09f,.23f),new Vector2(.42f,.26f),allyTrust[i]/100f,gold,T("Confianza ","Trust ")+allyTrust[i]+"/100");
            Label(root,AllyWeapon(i)+" "+allyWear[i]+"/"+AllyCapacity(i)+"\n"+message,new Vector2(.075f,.10f),new Vector2(.435f,.22f),24,bone);
        }
        Label(root,T("R E S P U E S T A S","R E S P O N S E S"),new Vector2(.49f,.78f),new Vector2(.94f,.89f),32,gold);
        Panel("Dialogue rule",new Vector2(.49f,.755f),new Vector2(.94f,.759f),gold);
        if(mateo){DialogueOption(T("¿Qué pasó aquí?","What happened here?"),()=>MateoReply(T("Después del temblor aparecieron figuras entre la niebla. Busca el altar.","After the quake figures appeared in the fog. Find the altar.")));
DialogueOption(T("Entregar una venda","Give a bandage")+(helpedMateo?T(" (hecho)"," (done)"):Quantity(0)==0?T(" (sin vendas)"," (no bandages)"):""),HelpMateo);
DialogueOption(T("Cambiar botiquín por pilas","Trade medkit for batteries")+(!helpedMateo||tradedMateo||Quantity(1)==0?T(" (no disponible)"," (unavailable)"):""),TradeMateo);
DialogueOption(T("Informar sobre el altar","Report altar discovery")+(reportReward?T(" (hecho)"," (done)"):!forestAltar?T(" (pendiente)"," (pending)"):""),ReportAltar);
DialogueOption(T("Despedirse","Leave"),()=>Show(ScreenId.Hud));}
        else if(joined){DialogueOption(T("Compartir una venda (+10 confianza)","Share a bandage (+10 trust)"),()=>CareAlly(talkingAlly));
DialogueOption(T("Reparar arma (chatarra + cinta)","Repair weapon (scrap + tape)"),()=>RepairAlly(talkingAlly));
DialogueOption(T("Inventario individual","Individual inventory"),()=>Show(ScreenId.AllyInventory));
DialogueOption(PersonalTitle(talkingAlly),()=>PersonalQuest(talkingAlly));
DialogueOption(T("Volver","Back"),()=>Show(ScreenId.Party));}
        else{DialogueOption(T("Ven conmigo. Sobreviviremos juntos.","Come with me. We will survive together."),()=>Recruit(talkingAlly));
DialogueOption(T("Hablaremos después.","We will talk later."),()=>Show(ScreenId.Hud));}
        Label(root,T("W/S o flechas · ENTER confirmar · ESC volver","W/S or arrows · ENTER confirm · ESC back"),new Vector2(.49f,.10f),new Vector2(.94f,.18f),22,bone);
        Highlight();
    }

    void CampOption(string label,Action action)
    {
        float y=.755f-choices.Count*.071f;
        var p=Panel("Shelter option",new Vector2(.055f,y),new Vector2(.465f,y+.059f),new Color32(35,42,32,255));
        var t=Label(p,label,new Vector2(.04f,0),new Vector2(.98f,1),26,bone);
        t.alignment=TextAnchor.MiddleLeft;choices.Add(t);actions.Add(action);
    }
    void BuildShelter()
    {
        Color gold=new Color32(174,145,91,255),panel=new Color32(35,42,32,255);
        Panel("Shelter shade",Vector2.zero,Vector2.one,new Color32(18,19,17,235));
        Label(root,T("R E F U G I O","S H E L T E R"),new Vector2(.055f,.88f),new Vector2(.95f,.97f),46,bone).alignment=TextAnchor.MiddleLeft;
        Label(root,T("UN MOMENTO DE CALMA","A MOMENT OF CALM"),new Vector2(.055f,.82f),new Vector2(.95f,.88f),24,gold).alignment=TextAnchor.MiddleLeft;
        Panel("Shelter rule",new Vector2(.055f,.81f),new Vector2(.945f,.814f),gold);
        CampOption(T("Descansar (una vez por zona)","Rest (once per area)"),CampRest);
        CampOption(T("Compartir alimentos","Share food"),()=>CampMeal(15));
        CampOption(T("Compartir agua","Share water"),()=>CampMeal(16));
        CampOption(T("Conversar con el equipo","Talk with the party"),CampTalk);
        CampOption(T("Administrar equipo y reparar","Manage and repair party"),()=>Show(ScreenId.Party));
        CampOption(T("Guardar partida","Save game"),()=>{if(hard)message=T("No disponible en difícil.","Unavailable on hard.");else{Save();message=T("Partida guardada.","Game saved.");}Refresh();});
        CampOption(chapter>=5&&!ExpansionPuzzleDone?T("Resolver mecanismo","Solve mechanism"):T("Eventos del refugio","Shelter events"),()=>{if(chapter>=5&&!ExpansionPuzzleDone){message="";Show(ScreenId.Puzzle);}else OpenDecision();});
        CampOption(T("Salir del refugio","Leave shelter"),()=>Show(ScreenId.Hud));
        Panel("Shelter status",new Vector2(.49f,.19f),new Vector2(.945f,.795f),panel);
        // Stylized campfire, drawn with UI panels.
        var glow=Panel("Fire glow",new Vector2(.68f,.66f),new Vector2(.755f,.775f),new Color32(72,48,29,255));
        var log=Panel("Fire log",new Vector2(.685f,.667f),new Vector2(.75f,.678f),brown);
        log.localRotation=Quaternion.Euler(0,0,12);
        var flame=Panel("Fire flame",new Vector2(.703f,.685f),new Vector2(.733f,.748f),new Color32(193,91,37,255));
        flame.localRotation=Quaternion.Euler(0,0,45);
        var core=Panel("Fire core",new Vector2(.711f,.691f),new Vector2(.727f,.724f),gold);
        core.localRotation=Quaternion.Euler(0,0,45);
        Label(root,T("RECURSOS","RESOURCES"),new Vector2(.51f,.605f),new Vector2(.925f,.655f),25,gold);
        Label(root,T("Alimentos ","Food ")+Quantity(15)+"   |   "+T("Agua ","Water ")+Quantity(16)+"   |   "+T("Vendas ","Bandages ")+Quantity(0)+"   |   "+T("Botiquines ","Medkits ")+Quantity(1),new Vector2(.50f,.55f),new Vector2(.935f,.605f),23,bone);
        Label(root,T("COMPAÑEROS","COMPANIONS"),new Vector2(.51f,.50f),new Vector2(.925f,.55f),25,gold);
        for(int i=0;i<4;i++){
            float x=.505f+i*.108f;bool alive=AllyAlive(i);
            var portrait=Panel("Shelter portrait",new Vector2(x+.022f,.395f),new Vector2(x+.082f,.49f),new Color32(48,57,43,255));
            if(alive)CharacterPortrait(portrait,AllyName(i),40);
            else Label(portrait,"—",Vector2.zero,Vector2.one,32,gold);
            Label(root,AllyName(i),new Vector2(x,.35f),new Vector2(x+.105f,.395f),23,bone);
            CombatBar(new Vector2(x+.005f,.315f),new Vector2(x+.10f,.345f),alive?allyHealth[i]/(float)allyMax[i]:0,new Color32(145,52,42,255),alive?allyHealth[i]+"/"+allyMax[i]:"—");
            CombatBar(new Vector2(x+.005f,.275f),new Vector2(x+.10f,.305f),alive?allyTrust[i]/100f:0,gold,alive?allyTrust[i]+"/100":"—");
        }
        Label(root,T("Vida / Confianza","Health / Trust"),new Vector2(.51f,.205f),new Vector2(.925f,.265f),22,gold);
        Label(root,message,new Vector2(.055f,.075f),new Vector2(.945f,.18f),24,bone);
        Label(root,T("W/S o flechas: seleccionar  ·  ENTER: confirmar  ·  ESC: salir","W/S or arrows: select  ·  ENTER: confirm  ·  ESC: leave"),new Vector2(.05f,.02f),new Vector2(.95f,.065f),22,bone);
        Highlight();
    }

    void BuildParty()
    {
        Color gold=new Color32(174,145,91,255),panel=new Color32(35,42,32,255);
        Panel("Party background",Vector2.zero,Vector2.one,new Color32(22,23,21,255));
        Label(root,T("C O M P A Ñ E R O S","C O M P A N I O N S"),new Vector2(.05f,.88f),new Vector2(.95f,.97f),46,bone).alignment=TextAnchor.MiddleLeft;
        int living=0;for(int i=0;i<4;i++)if(AllyAlive(i))living++;
        Label(root,T("GRUPO ACTIVO  ","ACTIVE PARTY  ")+living+"/4",new Vector2(.05f,.82f),new Vector2(.95f,.88f),24,gold).alignment=TextAnchor.MiddleLeft;
        Panel("Party rule",new Vector2(.05f,.81f),new Vector2(.95f,.814f),gold);
        string[] skills={T("Protege al protagonista","Protects the protagonist"),T("Cura a los heridos","Heals injured allies"),T("Ataque potente","Powerful attack"),T("Debilita el ataque enemigo","Weakens enemy attacks")};
        Color[] accents={new Color32(89,115,76,255),new Color32(112,80,123,255),new Color32(80,85,86,255),new Color32(135,107,99,255)};
        for(int i=0;i<4;i++)
        {
            int j=i;float x=.05f+i*.23f,w=.21f;bool joined=(allyMask&(1<<i))!=0,alive=AllyAlive(i);
            Panel("Companion card",new Vector2(x,.19f),new Vector2(x+w,.78f),panel);
            var portrait=Panel("Companion monogram",new Vector2(x+.065f,.65f),new Vector2(x+.145f,.76f),accents[i]);
            CharacterPortrait(portrait,AllyName(i),58);
            Label(root,AllyName(i),new Vector2(x,.59f),new Vector2(x+w,.65f),34,bone);
            Label(root,AllyRole(i),new Vector2(x,.55f),new Vector2(x+w,.59f),23,gold);
            string state=!joined?T("No reclutado","Not recruited"):(departedMask&(1<<i))!=0?T("Se marchó","Departed"):alive?T("Activo","Active"):T("Fallecido","Dead");
            Label(root,state,new Vector2(x,.51f),new Vector2(x+w,.55f),23,alive?moss:gold);
            Label(root,T("VIDA","HEALTH"),new Vector2(x,.465f),new Vector2(x+w,.505f),20,bone);
            CombatBar(new Vector2(x+.015f,.43f),new Vector2(x+w-.015f,.465f),joined?allyHealth[i]/(float)allyMax[i]:0,new Color32(145,52,42,255),joined?allyHealth[i]+"/"+allyMax[i]:"—");
            Label(root,T("CONFIANZA","TRUST"),new Vector2(x,.385f),new Vector2(x+w,.425f),20,bone);
            CombatBar(new Vector2(x+.015f,.35f),new Vector2(x+w-.015f,.385f),joined?allyTrust[i]/100f:0,gold,joined?allyTrust[i]+"/100":"—");
            Label(root,joined?AllyWeapon(i)+"  "+allyWear[i]+"/"+AllyCapacity(i):"—",new Vector2(x,.30f),new Vector2(x+w,.345f),23,bone);
            Label(root,skills[i],new Vector2(x+.005f,.255f),new Vector2(x+w-.005f,.30f),20,gold);
            var p=Panel("Companion action",new Vector2(x+.012f,.20f),new Vector2(x+w-.012f,.25f),panel);
            choices.Add(Label(p,alive?T("Gestionar","Manage"):T("No disponible","Unavailable"),Vector2.zero,Vector2.one,24,bone));
            actions.Add(()=>{if(AllyAlive(j)){talkingAlly=j;message="";Show(ScreenId.AllyDialogue);}});
        }
        var back=Panel("Party back",new Vector2(.38f,.105f),new Vector2(.62f,.16f),panel);
        choices.Add(Label(back,T("Volver","Back"),Vector2.zero,Vector2.one,26,bone));actions.Add(()=>Show(ScreenId.Hud));
        Label(root,T("W/S o flechas: seleccionar  ·  ENTER: confirmar  ·  ESC: cerrar","W/S or arrows: select  ·  ENTER: confirm  ·  ESC: close"),new Vector2(.05f,.025f),new Vector2(.95f,.085f),22,bone);
        Highlight();
    }

    void BuildEquipment()
    {
        Color gold=new Color32(174,145,91,255),panel=new Color32(35,42,32,255);
        Panel("Equipment background",Vector2.zero,Vector2.one,new Color32(22,23,21,255));
        Label(root,T("E Q U I P O","E Q U I P M E N T"),new Vector2(.06f,.86f),new Vector2(.94f,.96f),48,bone).alignment=TextAnchor.MiddleLeft;
        Label(root,T("PROTECCIÓN Y ARMAMENTO","PROTECTION AND WEAPONS"),new Vector2(.06f,.81f),new Vector2(.94f,.86f),23,gold).alignment=TextAnchor.MiddleLeft;
        Panel("Equipment rule",new Vector2(.06f,.80f),new Vector2(.94f,.804f),gold);
        for(int i=0;i<5;i++){
            int id=i+7;float y=.69f-i*.105f;
            var p=Panel("Armor slot",new Vector2(.06f,y),new Vector2(.46f,y+.092f),panel);
            var t=Label(p,ItemName(id)+"  |  "+(Armor(id)?T("Equipado","Equipped"):Quantity(id)>0?T("Disponible","Available"):T("Vacío","Empty")),new Vector2(.04f,.48f),new Vector2(.98f,.98f),27,bone);
            t.alignment=TextAnchor.MiddleLeft;choices.Add(t);
            Label(p,ItemDescription(id),new Vector2(.04f,.04f),new Vector2(.98f,.48f),22,gold).alignment=TextAnchor.MiddleLeft;
            actions.Add(()=>{if(Quantity(id)>0){UseItem(id);message=ItemName(id)+" | "+(Armor(id)?T("Equipado","Equipped"):T("Desequipado","Unequipped"));}else message=T("No tienes este objeto.","You do not own this item.");Refresh();});
        }
        Panel("Survivor stats",new Vector2(.49f,.27f),new Vector2(.94f,.78f),panel);
        var portrait=Panel("Player portrait",new Vector2(.52f,.54f),new Vector2(.66f,.75f),new Color32(48,57,43,255));
        CharacterPortrait(portrait,"Protagonista",64);
        Label(root,T("SUPERVIVIENTE","SURVIVOR"),new Vector2(.68f,.68f),new Vector2(.92f,.75f),30,gold);
        Label(root,T("Nivel ","Level ")+Level+" | XP "+xp,new Vector2(.68f,.62f),new Vector2(.92f,.68f),25,bone);
        Label(root,T("Fuerza ","Strength ")+Strength+T("   Resistencia ","   Resistance ")+Resistance,new Vector2(.51f,.48f),new Vector2(.92f,.54f),27,bone);
        Label(root,T("Agilidad ","Agility ")+Agility+T("   Suerte ","   Luck ")+Luck,new Vector2(.51f,.42f),new Vector2(.92f,.48f),27,bone);
        Label(root,T("Ataque base: ","Base attack: ")+((Armed?(weapon==2?25:35):15)+Strength-10),new Vector2(.51f,.36f),new Vector2(.92f,.42f),27,gold);
        CombatBar(new Vector2(.53f,.30f),new Vector2(.90f,.34f),hp/100f,new Color32(145,52,42,255),hp+" / 100 HP");
        var w=Panel("Weapon option",new Vector2(.49f,.17f),new Vector2(.94f,.25f),panel);
        choices.Add(Label(w,Armed?ItemName(weapon)+T(" | Desequipar"," | Unequip"):T("Puños | Abrir mochila","Fists | Open backpack"),new Vector2(.03f,.42f),new Vector2(.97f,1),27,bone));
        actions.Add(()=>{if(Armed){weapon=-1;equipped=false;Refresh();}else Show(ScreenId.Inventory);});
        if(Armed)CombatBar(new Vector2(.52f,.18f),new Vector2(.91f,.20f),Durability(weapon)/(weapon==2?30f:45f),gold,Durability(weapon)+" / "+(weapon==2?30:45));
        string[] names={T("Mochila","Backpack"),T("Libreta","Notebook"),T("Volver","Back")};
        ScreenId[] destinations={ScreenId.Inventory,ScreenId.Notebook,ScreenId.Hud};
        for(int i=0;i<3;i++){int index=i;float x=.06f+i*.30f;var p=Panel("Equipment navigation",new Vector2(x,.09f),new Vector2(x+.28f,.15f),panel);choices.Add(Label(p,names[i],Vector2.zero,Vector2.one,27,bone));actions.Add(()=>Show(destinations[index]));}
        Label(root,message,new Vector2(.06f,.205f),new Vector2(.46f,.265f),22,gold);
        Label(root,T("W/S o flechas: seleccionar   |   ENTER: confirmar   |   ESC: cerrar","W/S or arrows: select   |   ENTER: confirm   |   ESC: close"),new Vector2(.06f,.025f),new Vector2(.94f,.075f),22,bone);
        Highlight();
    }

    void BuildPauseMenu()
    {
        Color gold=new Color32(174,145,91,255),night=new Color32(22,23,21,255),panelColor=new Color32(35,42,32,255);
        Panel("Pause background",Vector2.zero,Vector2.one,night);
        Label(root,T("P A U S A","P A U S E"),new Vector2(.06f,.84f),new Vector2(.47f,.95f),52,bone).alignment=TextAnchor.MiddleLeft;
        Label(root,T("QUINTO SOL  /  PARTIDA EN CURSO","QUINTO SOL  /  GAME IN PROGRESS"),new Vector2(.06f,.79f),new Vector2(.47f,.84f),23,gold).alignment=TextAnchor.MiddleLeft;
        Panel("Pause rule",new Vector2(.06f,.78f),new Vector2(.94f,.784f),gold);
        string[] names={T("Reanudar","Resume"),hard?T("Guardar (no disponible)","Save (unavailable)"):T("Guardar partida","Save game"),T("Equipo","Equipment"),T("Misiones","Quests"),T("Idioma: Español","Language: English"),T("Volumen: ","Volume: ")+Mathf.RoundToInt(AudioListener.volume*100)+"%",T("Ajustes","Settings"),T("Menú principal","Main menu")};
        Action[] callbacks={ ()=>Show(ScreenId.Hud),()=>{if(!hard){Save();message=T("Partida guardada.","Game saved.");Refresh();}},()=>Show(ScreenId.Equipment),()=>Show(ScreenId.Quests),ToggleLanguage,ChangeVolume,()=>OpenSettings(ScreenId.Pause),()=>Show(ScreenId.Main)};
        for(int i=0;i<names.Length;i++){float y=.705f-i*.075f;var p=Panel("Pause option",new Vector2(.06f,y),new Vector2(.46f,y+.062f),panelColor);choices.Add(Label(p,names[i],new Vector2(.045f,0),Vector2.one,29,bone));choices[i].alignment=TextAnchor.MiddleLeft;actions.Add(callbacks[i]);}
        Panel("Player overview",new Vector2(.51f,.18f),new Vector2(.94f,.75f),panelColor);
        Label(root,T("SUPERVIVIENTE","SURVIVOR"),new Vector2(.54f,.68f),new Vector2(.91f,.74f),34,gold);
        Label(root,T("Nivel ","Level ")+Level+"   |   XP "+xp,new Vector2(.54f,.62f),new Vector2(.91f,.68f),30,bone);
        float progress=Level>=levelThresholds.Length?1f:Mathf.Clamp01((xp-levelThresholds[Level-1])/(float)(levelThresholds[Level]-levelThresholds[Level-1]));
        CombatBar(new Vector2(.55f,.59f),new Vector2(.90f,.61f),progress,gold,"");
        Label(root,T("VIDA","HEALTH"),new Vector2(.55f,.53f),new Vector2(.90f,.58f),23,gold);
        CombatBar(new Vector2(.55f,.49f),new Vector2(.90f,.53f),hp/100f,new Color32(145,52,42,255),hp+" / 100");
        Label(root,T("Cordura: ","Sanity: ")+Mathf.CeilToInt(sanity)+"%   |   "+SanityState(),new Vector2(.54f,.43f),new Vector2(.91f,.48f),25,bone);
        Label(root,T("Fuerza ","Strength ")+Strength+T("   |   Resistencia ","   |   Resistance ")+Resistance,new Vector2(.54f,.37f),new Vector2(.91f,.42f),25,bone);
        Label(root,T("CAPÍTULO ","CHAPTER ")+chapter,new Vector2(.54f,.31f),new Vector2(.91f,.36f),23,gold);
        Label(root,chapter>=5?ExpansionTitle():english?chaptersEN[chapter]:chaptersES[chapter],new Vector2(.54f,.22f),new Vector2(.91f,.31f),30,bone);
        Label(root,message,new Vector2(.06f,.095f),new Vector2(.94f,.16f),24,gold);
        Label(root,T("W/S o flechas: seleccionar   ·   ENTER: confirmar   ·   ESC: reanudar","W/S or arrows: select   ·   ENTER: confirm   ·   ESC: resume"),new Vector2(.06f,.035f),new Vector2(.94f,.09f),22,bone);
        Highlight();
    }

    void BuildMainMenu()
    {
        Color gold=new Color32(174,145,91,255);
        Panel("Night",Vector2.zero,Vector2.one,new Color32(19,24,20,255));
        for(int i=0;i<18;i++)
        {
            float y=i/18f;
            Panel("Mist",new Vector2(0,y),new Vector2(1,y+1f/18f),new Color(.32f,.35f,.26f,.035f+.11f*(1-y)));
        }
        Panel("Divider",new Vector2(.52f,.16f),new Vector2(.521f,.84f),new Color32(105,99,69,255));
        for(int i=0;i<32;i++)
        {
            float a=i*Mathf.PI*2/32;
            float x=.76f+Mathf.Cos(a)*.145f,y=.54f+Mathf.Sin(a)*.258f;
            var ray=Panel("Solar motif",new Vector2(x-.006f,y-.014f),new Vector2(x+.006f,y+.014f),new Color32(115,96,57,180));
            ray.localEulerAngles=new Vector3(0,0,a*Mathf.Rad2Deg-90);
        }
        Label(root,"V",new Vector2(.60f,.34f),new Vector2(.92f,.74f),220,new Color32(136,112,65,170));
        Label(root,"Q U I N T O   S O L",new Vector2(.065f,.76f),new Vector2(.49f,.89f),65,bone);
        Label(root,T("EL FIN DE UNA ERA","THE END OF AN ERA"),new Vector2(.07f,.70f),new Vector2(.49f,.76f),25,gold);
        Panel("Title rule",new Vector2(.10f,.685f),new Vector2(.46f,.688f),gold);
        Option(T("Nueva partida","New game"),NewGame);
        Option(T("Continuar","Continue")+(hasCheckpoint?"":T(" (sin partida)"," (no save)")),()=>{if(hasCheckpoint)Restore();});
        Option(T("Ajustes","Settings"),()=>OpenSettings(ScreenId.Main));
        Option(T("Salir","Quit"),Quit);
#if UNITY_EDITOR
        Option(T("Modo desarrollador","Developer tools"),()=>{developerPanel=true;});
#endif
        Label(root,T("W/S o flechas  ·  ENTER confirmar","W/S or arrows  ·  ENTER confirm"),new Vector2(.06f,.07f),new Vector2(.50f,.13f),22,bone);
        Label(root,"QUINTO SOL  /  1.1",new Vector2(.60f,.07f),new Vector2(.92f,.13f),22,gold);
        Highlight();
    }
    Text lootPrompt;
    void Show(ScreenId next)
    {
        if(next==ScreenId.Ending&&screen!=ScreenId.Ending)endingStep=0;
        if(next!=ScreenId.Ending&&endingMusic!=null)endingMusic.Stop();
        CinematicScreen(next);
        if(uiFade!=null&&(!uiShown||screen!=next)){uiShown=true;uiFadeStart=Time.unscaledTime;uiFade.alpha=.35f;}
        Array.Clear(combatFills,0,combatFills.Length);combatFlash=null;healthFill=null;sanityFill=null;injuryEdges.Clear();noticeText=null;noticeBack=null;
        if(next==ScreenId.Main){notice="";noticeUntil=0;shownHealth=hp/100f;shownSanity=sanity/100f;}
        survivalLabel=null;lootPrompt=null;batteryLabel=null;sanityLabel=null;sanityShade=null;
        StopPrologue();
        SetPaused(next==ScreenId.Pause||(next==ScreenId.Settings&&settingsReturn==ScreenId.Pause));
        SyncRoad(next);
        screen=next; selected=0; choices.Clear(); actions.Clear();
        for(int i=root.childCount-1;i>=0;i--){var child=root.GetChild(i);child.gameObject.SetActive(false);Destroy(child.gameObject);}
        if(next==ScreenId.Story&&chapter==0){BuildPrologue();return;}
        if(next==ScreenId.Hud)
        {
            if(Exploring){sanityShade=Panel("Sanity distortion",Vector2.zero,Vector2.one,Color.clear).GetComponent<Image>();sanityShade.raycastTarget=false;}
            BuildGameplayHud();
            if(Exploring)survivalLabel=Label(root,"",new Vector2(.65f,.695f),new Vector2(.965f,.755f),21,bone);
            if(Exploring)sanityLabel=Label(root,"",new Vector2(.65f,.755f),new Vector2(.965f,.815f),23,bone);
            if(Exploring)batteryLabel=Label(root,"",new Vector2(.65f,.815f),new Vector2(.965f,.88f),23,bone);
            if(Exploring)lootPrompt=Label(root,"",new Vector2(.30f,.22f),new Vector2(.80f,.30f),30,bone);
            if(Exploring)Label(root,CurrentObjective()+" | J",new Vector2(.21f,.915f),new Vector2(.79f,.975f),25,bone);
            BuildFeedback();return;
        }
        if(next==ScreenId.Combat){BuildCombatView();BuildFeedback();combatFlash=Panel("Combat transition",Vector2.zero,Vector2.one,Color.clear).GetComponent<Image>();combatFlash.raycastTarget=false;return;}
        if(next==ScreenId.Ending){BuildEndingCinematic();return;}
        if(next==ScreenId.Victory){BuildVictory();return;}
        if(next==ScreenId.Main){BuildMainMenu();return;}
        if(next==ScreenId.Pause){BuildPauseMenu();return;}
        if(next==ScreenId.Equipment){BuildEquipment();return;}
        if(next==ScreenId.Quests){BuildQuests();return;}
        if(next==ScreenId.Party){BuildParty();return;}
        dialogueText=null;
        if(next==ScreenId.Camp){BuildShelter();return;}
        if(next==ScreenId.Dialogue||next==ScreenId.AllyDialogue){BuildDialogue(next==ScreenId.Dialogue);return;}
        Panel("Fondo",Vector2.zero,Vector2.one,brown);
        Panel("Marco",new Vector2(.12f,.06f),new Vector2(.88f,.94f),moss);
        Panel("Interior",new Vector2(.126f,.07f),new Vector2(.874f,.93f),dark);
        string title="";
        switch(next)
        {
            case ScreenId.Story:
                title=chapter>=5?ExpansionTitle():english?chaptersEN[chapter]:chaptersES[chapter];
                if(chapterArt!=null && chapter<chapterArt.Length && chapterArt[chapter]!=null){var art=Panel("Story art",new Vector2(.19f,.35f),new Vector2(.81f,.76f),Color.white);var img=art.GetComponent<Image>();img.sprite=chapterArt[chapter];img.preserveAspect=true;}
                Label(root,chapter>=5?CurrentObjective():english?storyEN[chapter]:storyES[chapter],new Vector2(.19f,.19f),new Vector2(.81f,.35f),30,bone);
                Option(T("Continuar","Continue"),AdvanceStory);
                break;
            case ScreenId.Main:
                title="QUINTO SOL";
                Option(T("Nueva partida","New game"),NewGame);
                Option(T("Continuar","Continue")+(hasCheckpoint?"":T(" (sin partida)"," (no save)")),()=>{if(hasCheckpoint)Restore();});
                Option(T("Ajustes","Settings"),()=>OpenSettings(ScreenId.Main));
                Option(T("Salir","Quit"),Quit); break;
            case ScreenId.Pause:
                title=T("PAUSA","PAUSED");
                Option(T("Reanudar","Resume"),()=>Show(ScreenId.Hud));
                Option(hard?T("Guardar (no disponible)","Save (unavailable)"):T("Guardar partida","Save game"),()=>{if(!hard){Save();message=T("Partida guardada.","Game saved.");Refresh();}});
                Option(T("Idioma: Español","Language: English"),ToggleLanguage);
                Option(T("Volumen: ","Volume: ")+Mathf.RoundToInt(AudioListener.volume*100)+"%",ChangeVolume);
                Option(T("Equipo","Equipment"),()=>Show(ScreenId.Equipment));Option(T("Ajustes","Settings"),()=>OpenSettings(ScreenId.Pause));
                Option(T("Menú principal","Main menu"),()=>Show(ScreenId.Main));
                Label(root,message,new Vector2(.15f,.15f),new Vector2(.85f,.24f),24,bone);break;
            case ScreenId.Equipment:
                title=T("EQUIPO","EQUIPMENT")+" | XP "+xp;
                Option(Armed?ItemName(weapon)+" "+Durability(weapon)+T(" usos | Desequipar"," uses | Unequip"):T("Puños | Equipa armas en mochila","Fists | Equip weapons in backpack"),()=>{weapon=-1;equipped=false;Show(ScreenId.Equipment);});
                Label(root,T("Protección: ","Protection: ")+(Armor(7)?ItemName(7)+" ":"")+(Armor(8)?ItemName(8)+" ":"")+(Armor(9)?ItemName(9)+" ":"")+(Armor(10)?ItemName(10)+" ":"")+(Armor(11)?ItemName(11):""),new Vector2(.15f,.17f),new Vector2(.85f,.24f),24,bone);
                Option(T("Inventario","Inventory"),()=>Show(ScreenId.Inventory));
                Option(T("Libreta","Notebook"),()=>Show(ScreenId.Notebook));
                Option(T("Volver","Back"),()=>Show(ScreenId.Hud)); break;
            case ScreenId.Loot:
                title=T("SAQUEO — ","LOOT — ")+EnemyName;
                if(road!=null){for(int i=0;i<road.CorpseCount;i++){int index=i;Option(ItemName(road.CorpseItem(i)),()=>{if(CountItems()>=12){message=T("Mochila llena.","Backpack full.");Refresh();return;}int item=road.TakeCorpseItem(index);if(item==1)medicine++;else if(item>=0)bag.Add(item);message=T("Objeto recogido.","Item collected.");Refresh();});}if(road.CorpseCount==0)Label(root,T("No quedan objetos.","No items remain."),new Vector2(.2f,.42f),new Vector2(.8f,.52f),32,bone);}
                Option(T("Cerrar","Close"),()=>Show(ScreenId.Hud));
                Label(root,T("Mochila: ","Backpack: ")+CountItems()+"/12 | "+message,new Vector2(.15f,.15f),new Vector2(.85f,.24f),26,bone);break;
            case ScreenId.Progress:BuildProgress();return;
            case ScreenId.Inventory:
                BuildInventory();return;
            case ScreenId.Crafting:
                title=T("MESA DE TRABAJO","WORKBENCH");
                Option(T("Venda: 1 tela + 1 cinta","Bandage: 1 cloth + 1 tape"),()=>Craft(0));
                Option(T("Tubo: 2 chatarra + 1 cinta","Pipe: 2 scrap + 1 tape")+(villageDocument?"":T(" [bloqueado]"," [locked]")),()=>Craft(1));
                Option(T("Reparar tubo: 1 chatarra + 1 cinta","Repair pipe: 1 scrap + 1 tape"),()=>Craft(2));
                Option(T("Reparar machete: 1 chatarra + 1 cinta","Repair machete: 1 scrap + 1 tape"),()=>Craft(3));
                Option(T("Volver","Back"),()=>Show(ScreenId.Hud));
                Label(root,T("Chatarra: ","Scrap: ")+Quantity(12)+T(" | Tela: "," | Cloth: ")+Quantity(13)+T(" | Cinta: "," | Tape: ")+Quantity(14),new Vector2(.15f,.19f),new Vector2(.85f,.25f),24,bone);
                Label(root,message,new Vector2(.15f,.12f),new Vector2(.85f,.18f),22,bone);break;
            case ScreenId.Puzzle:
                if(chapter>=5){title=ExpansionTitle();Label(root,ExpansionQuestion()+"\n"+message,new Vector2(.15f,.27f),new Vector2(.85f,.51f),28,bone);for(int q=0;q<3;q++){int choice=q;Option(ExpansionAnswer(q),()=>SolveExpansion(choice));}Option(T("Volver","Back"),()=>Show(ScreenId.Hud));break;}
                title=T("LA PIEDRA DE LOS SOLES","STONE OF THE SUNS");
                Label(root,T("Cuatro mundos perecieron. ¿Cuál habitamos ahora?","Four worlds perished. Which do we inhabit now?")+"\n"+message,new Vector2(.16f,.76f),new Vector2(.84f,.80f),22,bone);
                Option(T("Tercer sol","Third sun"),()=>SolveTablet(false));
                Option(T("Cuarto sol","Fourth sun"),()=>SolveTablet(false));
                Option(T("Quinto sol","Fifth sun"),()=>SolveTablet(true));
                Option(T("Retirarse","Leave"),()=>Show(ScreenId.Hud));break;
            case ScreenId.Quests:BuildQuests();return;
            case ScreenId.Decision:
                title=T("DECISIÓN","DECISION");
                Label(root,DecisionText(decisionIndex)+"\n"+message,new Vector2(.15f,.27f),new Vector2(.85f,.53f),28,bone);
                Option(DecisionChoice(decisionIndex,true),()=>ResolveDecision(true));
                Option(DecisionChoice(decisionIndex,false),()=>ResolveDecision(false));
                Option(T("Decidir después","Decide later"),()=>Show(ScreenId.Camp));break;
            case ScreenId.Ending:
                title=EndingTitle();
                Label(root,EndingText(),new Vector2(.15f,.28f),new Vector2(.85f,.62f),30,bone);
                Option(T("Menú principal","Main menu"),()=>Show(ScreenId.Main));break;
            case ScreenId.Camp:
                title=T("REFUGIO","SHELTER");
                Label(root,message,new Vector2(.15f,.13f),new Vector2(.85f,.21f),24,bone);
                Option(T("Descansar (una vez por zona)","Rest (once per area)"),CampRest);
                Option(T("Compartir alimentos","Share food"),()=>CampMeal(15));
                Option(T("Compartir agua","Share water"),()=>CampMeal(16));
                Option(T("Conversar con el equipo","Talk with the party"),CampTalk);
                Option(T("Administrar equipo y reparar","Manage and repair party"),()=>Show(ScreenId.Party));
                Option(T("Guardar partida","Save game"),()=>{if(hard)message=T("No disponible en difícil.","Unavailable on hard.");else{Save();message=T("Partida guardada.","Game saved.");}Refresh();});
                Option(chapter>=5&&!ExpansionPuzzleDone?T("Resolver mecanismo","Solve mechanism"):T("Eventos del refugio","Shelter events"),()=>{if(chapter>=5&&!ExpansionPuzzleDone){message="";Show(ScreenId.Puzzle);}else OpenDecision();});
                Option(T("Salir del refugio","Leave shelter"),()=>Show(ScreenId.Hud));break;
            case ScreenId.AllyInventory:
                title=AllyName(talkingAlly)+" | "+T("INVENTARIO","INVENTORY");
                Label(root,AllyWeapon(talkingAlly)+" "+allyWear[talkingAlly]+"/"+AllyCapacity(talkingAlly)+" | "+T("Vendas ","Bandages ")+allySupplies[talkingAlly*2]+" | "+T("Botiquines ","Medkits ")+allySupplies[talkingAlly*2+1]+" | "+T("Chaleco ","Vest ")+(allyGear[talkingAlly]!=0?T("Sí","Yes"):T("No","No")),new Vector2(.15f,.73f),new Vector2(.85f,.78f),23,bone);
                Option(T("Entregar venda","Give bandage"),()=>TransferSupply(talkingAlly,0,true));
                Option(T("Recuperar venda","Take bandage"),()=>TransferSupply(talkingAlly,0,false));
                Option(T("Entregar botiquín","Give medkit"),()=>TransferSupply(talkingAlly,1,true));
                Option(T("Recuperar botiquín","Take medkit"),()=>TransferSupply(talkingAlly,1,false));
                Option(T("Entregar / recuperar chaleco","Give / take vest"),()=>TransferVest(talkingAlly));
                Option(T("Intercambiar arma con siguiente compañero","Swap weapon with next companion"),()=>SwapAllyWeapon(talkingAlly));
                Option(T("Volver","Back"),()=>Show(ScreenId.AllyDialogue));break;
            case ScreenId.Party:
                title=T("COMPAÑEROS","COMPANIONS");
                for(int i=0;i<4;i++){int j=i;string state=(allyMask&(1<<i))==0?T("No reclutado","Not recruited"):(departedMask&(1<<i))!=0?T("Se marchó","Departed"):allyHealth[i]==0?T("Fallecido","Dead"):T("Confianza ","Trust ")+allyTrust[i]+"/100 | HP "+allyHealth[i]+"/"+allyMax[i];Option(AllyName(i)+" — "+state,()=>{if(AllyAlive(j)){talkingAlly=j;message="";Show(ScreenId.AllyDialogue);}});}
                Option(T("Volver","Back"),()=>Show(ScreenId.Hud));break;
            case ScreenId.Notebook:BuildNotebook();return;
            case ScreenId.Settings:BuildSettings();return;
            case ScreenId.Death:
                title=T("HAS MUERTO","YOU DIED");
                Option(T("Cargar partida","Load game")+(!hard&&hasCheckpoint?"":T(" (no disponible)"," (unavailable)")),()=>{if(!hard&&hasCheckpoint)Restore();});
                Option(T("Menu principal","Main menu"),()=>Show(ScreenId.Main));break;
        }
        Label(root,title,new Vector2(.14f,.79f),new Vector2(.86f,.90f),54,bone);
        Label(root,T("W/S o flechas: seleccionar   ENTER: confirmar   ESC: volver","W/S or arrows: select   ENTER: confirm   ESC: back"),new Vector2(.14f,.07f),new Vector2(.86f,.11f),23,bone);
        Highlight();
    }
    int skills,savedSkills;
    bool forestNote,forestAltar,savedForestNote,savedForestAltar;
    bool Exploring=>chapter>=2&&chapter<=8;
    bool villageKeyFound,churchOpened,savedVillageKey,savedChurchOpened;
    bool drawerSearched,villageDocument,tabletSolved,savedDrawer,savedDocument,savedTablet;
    bool guardianFight,guardianDefeated,savedGuardian; int guardianTurn;
    int[] allyGear=new int[4],savedAllyGear=new int[4],allySupplies=new int[8],savedAllySupplies=new int[8],allyWeaponType={0,1,2,3},savedAllyWeaponType={0,1,2,3}; int[] allyWear={30,25,45,35},savedAllyWear={30,25,45,35}; readonly int[] allyWearMax={30,25,45,35}; int[] allyCooldown=new int[4]; bool allyStagger; int[] decisions=new int[5],savedDecisions=new int[5]; int decisionIndex; int personalMask,savedPersonalMask,expansionWins,savedExpansionWins,expansionPuzzles,savedExpansionPuzzles; int finalTurn; int campRestMask,savedCampRestMask,campTalkMask,savedCampTalkMask; int departedMask,savedDepartedMask; int[] allyTrust={60,60,60,60},savedAllyTrust={60,60,60,60}; int allyMask,savedAllyMask; int[] allyHealth=new int[4],savedAllyHealth=new int[4]; readonly int[] allyMax={120,80,90,100};
    string AllyName(int i)=>i==0?"Diego":i==1?"Valeria":i==2?"Axel":"Daniel";
    int AllyCapacity(int i)=>allyWearMax[allyWeaponType[i]];
    string AllyWeapon(int i)=>allyWeaponType[i]==0?T("Tubo","Pipe"):allyWeaponType[i]==1?T("Cuchillo","Knife"):allyWeaponType[i]==2?T("Machete","Machete"):T("Bate","Bat");
    void CampRest(){int bit=1<<chapter;if((campRestMask&bit)!=0||(chapter==3&&rested)){message=T("Ya descansaste aquí.","Already rested here.");Refresh();return;}campRestMask|=bit;if(chapter==3)rested=true;stamina=100;exhausted=false;hp=Mathf.Min(100,hp+10);ChangeSanity(35);hunger=Mathf.Max(0,hunger-10);thirst=Mathf.Max(0,thirst-10);for(int i=0;i<4;i++)if(AllyAlive(i)){allyHealth[i]=Mathf.Min(allyMax[i],allyHealth[i]+10);ChangeTrust(i,5);}message=T("El equipo ha descansado.","The party has rested.");Refresh();}
    void CampMeal(int id){if(Quantity(id)==0){message=T("No hay suficientes suministros.","Not enough supplies.");Refresh();return;}bag.Remove(id);if(id==15)hunger=Mathf.Min(100,hunger+25);else thirst=Mathf.Min(100,thirst+35);for(int i=0;i<4;i++)if(AllyAlive(i))ChangeTrust(i,3);message=T("Compartieron los suministros.","Supplies shared.");Refresh();}
    string PersonalTitle(int i)=>i==0?T("Una promesa pendiente","An unfinished promise"):i==1?T("No dejar a nadie atrás","Leave no one behind"):i==2?T("Bajo la máscara","Behind the mask"):T("El origen del símbolo","Origin of the symbol");
    bool PersonalDone(int i)=>(personalMask&(1<<i))!=0;
    void PersonalQuest(int i){
        if(!AllyAlive(i))return;
        if(PersonalDone(i)){message=T("Misión completada. Gracias por estar conmigo.","Quest completed. Thank you for staying with me.");Refresh();return;}
        if(allyTrust[i]<65){message=T("Necesitas 65 de confianza.","Requires 65 trust.");Refresh();return;}
        bool ready=i==0?decisions[0]==1:i==1?Quantity(0)>=2&&Quantity(1)>=1:i==2?erranteDefeated:villageDocument&&tabletSolved;
        if(!ready){message=i==0?T("Diego: Ayuda al pasajero herido de la carretera.","Diego: Help the injured passenger on the road."):i==1?T("Valeria: Necesito dos vendas y un botiquín.","Valeria: I need two bandages and a medkit."):i==2?T("Axel: Derrotemos al Errante del bosque.","Axel: Let us defeat the forest wanderer."):T("Daniel: Investiga el documento y descifra la piedra.","Daniel: Investigate the document and decipher the stone.");Refresh();return;}
        if(i==1){bag.Remove(0);bag.Remove(0);medicine--;}
        personalMask|=1<<i;GainXP(60);ChangeTrust(i,20);
        message=i==0?T("Diego: Cumplimos nuestra promesa. No volveré a abandonar a nadie.","Diego: We kept our promise. I will never leave anyone behind again."):i==1?T("Valeria: Ahora puedo ayudar a más personas.","Valeria: Now I can help more people."):i==2?T("Axel: Tenía miedo, pero ya no voy a esconderme.","Axel: I was afraid, but I will not hide anymore."):T("Daniel: El símbolo es la clave. Gracias por creerme.","Daniel: The symbol is the key. Thank you for believing me.");Refresh();
    }
    int NextDecision(){if(chapter==2)return decisions[0]==0?0:-1;if(chapter==3){if(decisions[1]==0)return 1;}if(chapter==4){if(decisions[2]==0&&AllyAlive(0)&&AllyAlive(2))return 2;if(decisions[3]==0&&tabletSolved)return 3;if(decisions[4]==0&&guardianDefeated)return 4;}return -1;}
    void OpenDecision(){decisionIndex=NextDecision();if(decisionIndex<0){message=T("No hay eventos pendientes.","No pending events.");Refresh();return;}message="";Show(ScreenId.Decision);}
    string DecisionText(int i){switch(i){case 0:return T("Un pasajero herido pide ayuda cerca del refugio. Una venda podría salvarlo.","An injured passenger asks for help near the shelter. A bandage could save him.");case 1:return T("Otros supervivientes tienen hambre. Piden parte de tus provisiones.","Other survivors are hungry. They ask for some of your food.");case 2:return T("Diego y Axel discuten sobre el camino. La tensión amenaza con dividir al grupo.","Diego and Axel argue about the route. Tension threatens to divide the party.");case 3:return T("La piedra revela un sello secundario. Puedes conservar su inscripción o destruirla.","The stone reveals a secondary seal. Preserve its inscription or destroy it.");default:return T("Un superviviente está atrapado entre los escombros. Liberarlo exige esfuerzo y tiempo.","A survivor is trapped under rubble. Freeing them requires effort and time.");}}
    string DecisionChoice(int i,bool yes){switch(i){case 0:return yes?T("Ayudar (1 venda)","Help (1 bandage)"):T("Abandonarlo","Leave him");case 1:return yes?T("Compartir (1 alimento)","Share (1 food)"):T("Conservar provisiones","Keep supplies");case 2:return yes?T("Mediar en el conflicto","Mediate"):T("Ignorar la discusión","Ignore argument");case 3:return yes?T("Conservar el sello","Preserve seal"):T("Destruir el sello","Destroy seal");default:return yes?T("Rescatar (20 resistencia)","Rescue (20 stamina)"):T("Marcharse","Leave");}}
    void ResolveDecision(bool yes){int i=decisionIndex;if(i<0||i>=5||decisions[i]!=0||NextDecision()!=i)return;if(yes&&i==0&&Quantity(0)==0||yes&&i==1&&Quantity(15)==0||yes&&i==4&&stamina<20){message=T("No tienes los recursos necesarios.","Not enough resources.");Refresh();return;}if(yes&&i==0)bag.Remove(0);if(yes&&i==1)bag.Remove(15);if(yes&&i==4)stamina-=20;decisions[i]=yes?1:2;for(int j=0;j<4;j++)if(AllyAlive(j))ChangeTrust(j,yes?8:-8);ChangeSanity(yes?5:-5);if(yes)GainXP(15);message=T("Decisión registrada. No se puede cambiar.","Decision recorded. It cannot be changed.");Show(ScreenId.Camp);}
    int LivingParty(){int n=0;for(int i=0;i<4;i++)if(AllyAlive(i))n++;return n;}
    int PersonalCount(){int n=0;for(int i=0;i<4;i++)if(PersonalDone(i))n++;return n;}
    int HelpfulDecisions(){int n=0;foreach(int d in decisions)if(d==1)n++;return n;}
    int HarmfulDecisions(){int n=0;foreach(int d in decisions)if(d==2)n++;return n;}
    enum EndingKind { Hope, Neutral, Ruin, Alone, SixthSun }
    EndingKind ResolveEnding(){
#if UNITY_EDITOR
        if(developerEnding.HasValue)return developerEnding.Value;
#endif
        int living=LivingParty(),help=HelpfulDecisions();
        if(living==4&&help==5&&PersonalCount()==4&&sanity>=70&&forestNote&&forestAltar&&villageDocument&&tabletSolved&&(expansionPuzzles&480)==480)return EndingKind.SixthSun;
        if(living==0)return EndingKind.Alone;
        if(sanity<25||HarmfulDecisions()>=3)return EndingKind.Ruin;
        if(living>=2&&help>=3&&sanity>=50)return EndingKind.Hope;
        return EndingKind.Neutral;
    }
    int endingStep;
    AudioSource endingMusic;
    AudioClip endingScore;
    Texture2D endingPixelTexture;
    Sprite endingPixelSprite;
    Text endingCaption;
    string endingCaptionFull;
    float endingCaptionStart;
    void BuildEndingCinematic(){
        endingCaption=null;
        var kind=ResolveEnding();
        Color sky=kind==EndingKind.Ruin?new Color(.36f,.09f,.08f):kind==EndingKind.SixthSun?new Color(.25f,.17f,.38f):kind==EndingKind.Hope?new Color(.46f,.30f,.15f):new Color(.19f,.24f,.24f);
        Color sun=kind==EndingKind.Ruin?new Color(.72f,.15f,.09f):new Color(.94f,.68f,.32f);
        Panel("Ending background",Vector2.zero,Vector2.one,new Color32(15,18,17,255));
        if(endingPixelSprite!=null)Destroy(endingPixelSprite);if(endingPixelTexture!=null)Destroy(endingPixelTexture);
        const int w=160,h=90;endingPixelTexture=new Texture2D(w,h,TextureFormat.RGBA32,false);endingPixelTexture.filterMode=FilterMode.Point;
        var pixels=new Color32[w*h];int figures=kind==EndingKind.Alone?1:kind==EndingKind.SixthSun?5:LivingParty()+1;
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            float horizon=32+Mathf.Sin(x*.075f)*7+Mathf.Sin(x*.19f)*3;
            Color c=Color.Lerp(sky*.55f,sky, y/(float)h);c.a=1;
            int sx=endingStep==0?80:112,sy=endingStep==0?55:62;
            if((x-sx)*(x-sx)+(y-sy)*(y-sy)<(kind==EndingKind.SixthSun?225:121))c=sun;
            if(y<horizon)c=new Color(.12f,.15f,.13f);
            if(y<18+Mathf.Sin(x*.11f)*3)c=new Color(.065f,.08f,.075f);
            if(endingStep==0&&x>48&&x<112&&y<43&&y>22&&Mathf.Abs(x-80)<(44-y)*1.6f)c=new Color(.19f,.18f,.15f);
            if(endingStep==1)for(int j=0;j<figures;j++){int fx=Mathf.RoundToInt(80+(j-(figures-1)*.5f)*9);if((Mathf.Abs(x-fx)<=2&&y>=15&&y<=25)||(Mathf.Abs(x-fx)<=1&&y>=26&&y<=29))c=new Color(.035f,.045f,.04f);}
            pixels[y*w+x]=c;
        }
        endingPixelTexture.SetPixels32(pixels);endingPixelTexture.Apply();
        endingPixelSprite=Sprite.Create(endingPixelTexture,new Rect(0,0,w,h),new Vector2(.5f,.5f));
        if(endingStep<2){
            var art=Panel("Pixel epilogue",new Vector2(.08f,.31f),new Vector2(.92f,.90f),Color.white).GetComponent<Image>();art.sprite=endingPixelSprite;art.preserveAspect=true;
            Label(root,EndingTitle(),new Vector2(.06f,.90f),new Vector2(.94f,.99f),36,bone);
            string line=endingStep==0?T("El último dios ha caído. El destino del mundo está decidido.","The last god has fallen. The fate of the world is sealed."):EndingText().Split('\n')[0];
            endingCaptionFull=line;endingCaptionStart=Time.unscaledTime+.45f;
            endingCaption=Label(root,"",new Vector2(.10f,.12f),new Vector2(.90f,.29f),29,bone);
        }else{
            Label(root,EndingTitle(),new Vector2(.08f,.82f),new Vector2(.92f,.95f),40,bone);
            Label(root,EndingText(),new Vector2(.12f,.39f),new Vector2(.88f,.79f),28,bone);
            Label(root,T("QUINTO SOL — CRÉDITOS","QUINTO SOL — CREDITS")+"\n"+T("Desarrollo, arte y narrativa: equipo Quinto Sol","Development, art and narrative: Quinto Sol team"),new Vector2(.12f,.14f),new Vector2(.88f,.36f),26,bone);
        }
        Label(root,endingStep<2?T("ENTER — Continuar","ENTER — Continue"):T("ENTER — Menú principal","ENTER — Main menu"),new Vector2(.1f,.025f),new Vector2(.9f,.10f),24,bone);
        if(endingStep==0){
            if(endingMusic==null){endingMusic=gameObject.AddComponent<AudioSource>();endingMusic.playOnAwake=false;endingMusic.loop=true;endingMusic.volume=.22f;}
            if(endingScore!=null)Destroy(endingScore);
            const int rate=22050;var samples=new float[rate*8];float baseHz=kind==EndingKind.Ruin?110:kind==EndingKind.SixthSun?196:kind==EndingKind.Hope?146.83f:130.81f;
            for(int i=0;i<samples.Length;i++){float t=i/(float)rate;float envelope=Mathf.Pow(Mathf.Sin(Mathf.PI*t/8),2);samples[i]=envelope*(Mathf.Sin(2*Mathf.PI*baseHz*t)*.22f+Mathf.Sin(2*Mathf.PI*baseHz*(kind==EndingKind.Ruin?1.4142f:1.5f)*t)*.12f);}
            endingScore=AudioClip.Create("Ending original ambient score",samples.Length,1,rate,false);endingScore.SetData(samples,0);endingMusic.clip=endingScore;endingMusic.Play();
        }
    }
    string EndingTitle(){
        switch(ResolveEnding()){
            case EndingKind.SixthSun:return T("EL NACIMIENTO DEL SEXTO SOL","BIRTH OF THE SIXTH SUN");
            case EndingKind.Alone:return T("EL ÚLTIMO SUPERVIVIENTE","THE LAST SURVIVOR");
            case EndingKind.Ruin:return T("EL FIN DE LA HUMANIDAD","THE END OF HUMANITY");
            case EndingKind.Hope:return T("LA ESPERANZA DEL QUINTO SOL","HOPE OF THE FIFTH SUN");
            default:return T("UNA SUPERVIVENCIA INCIERTA","AN UNCERTAIN SURVIVAL");
        }
    }
    string EndingText(){
        string epilogue;
        switch(ResolveEnding()){
            case EndingKind.SixthSun:epilogue=T("Los símbolos revelan un nuevo ciclo. Unidos, los cinco cruzan el umbral hacia un amanecer desconocido.","The symbols reveal a new cycle. Together, the five cross into an unknown dawn.");break;
            case EndingKind.Alone:epilogue=T("La niebla se abre. Regresas sin nadie a tu lado. Solo tú recuerdas lo ocurrido.","The fog parts. You return with no one beside you. Only you remember what happened.");break;
            case EndingKind.Ruin:epilogue=T("El último dios cae, pero el sello se desmorona. La oscuridad alcanza el horizonte.","The last god falls, but the seal crumbles. Darkness reaches the horizon.");break;
            case EndingKind.Hope:epilogue=T("El sello resiste. Tus compañeros te acompañan fuera de la niebla. Todavía hay un mañana.","The seal holds. Your companions walk out of the fog with you. There is still a tomorrow.");break;
            default:epilogue=T("Escapan del santuario, pero los temblores continúan. Nadie sabe cuánto durará la calma.","You escape the sanctuary, but the tremors continue. No one knows how long the calm will last.");break;
        }
        return epilogue+"\n\n"+T("Compañeros supervivientes: ","Surviving companions: ")+LivingParty()+"/4\n"+T("Decisiones solidarias: ","Helpful decisions: ")+HelpfulDecisions()+"/5\n"+T("Misiones personales: ","Personal quests: ")+PersonalCount()+"/4\n"+T("Cordura final: ","Final sanity: ")+Mathf.CeilToInt(sanity)+"%";
    }
    void CampTalk(){int bit=1<<chapter;if((campTalkMask&bit)!=0){message=T("Ya conversaron aquí.","Already talked here.");Refresh();return;}string line="";for(int i=0;i<4;i++)if(AllyAlive(i)){ChangeTrust(i,5);line+=AllyName(i)+": "+AllyMood(i)+" ";}if(line.Length==0){message=T("Estás solo.","You are alone.");}else{campTalkMask|=bit;message=line;}Refresh();}
    void RepairAlly(int i){if(!AllyAlive(i)||allyWear[i]>=AllyCapacity(i))return;if(Quantity(12)<1||Quantity(14)<1){message=T("Necesitas chatarra y cinta.","Need scrap and tape.");Refresh();return;}bag.Remove(12);bag.Remove(14);allyWear[i]=Mathf.Min(AllyCapacity(i),allyWear[i]+15);message=T("Arma reparada.","Weapon repaired.");Refresh();}
    void TransferSupply(int i,int id,bool give){if(!AllyAlive(i))return;int k=i*2+id;if(give){if(Quantity(id)==0||allySupplies[i*2]+allySupplies[i*2+1]>=4)return;if(id==1)medicine--;else bag.Remove(id);allySupplies[k]++;}else{if(allySupplies[k]==0||CountItems()>=12)return;allySupplies[k]--;if(id==1)medicine++;else bag.Add(id);}Refresh();}
    void TransferVest(int i){if(!AllyAlive(i))return;if(allyGear[i]!=0){if(CountItems()>=12)return;allyGear[i]=0;bag.Add(8);}else{if(Quantity(8)==0)return;bag.Remove(8);if(Quantity(8)==0)armorMask&=~(1<<1);allyGear[i]=1;}Refresh();}
    void SwapAllyWeapon(int i){if(!AllyAlive(i))return;for(int n=1;n<4;n++){int j=(i+n)%4;if(!AllyAlive(j))continue;int t=allyWeaponType[i];allyWeaponType[i]=allyWeaponType[j];allyWeaponType[j]=t;t=allyWear[i];allyWear[i]=allyWear[j];allyWear[j]=t;break;}Refresh();}
    int talkingAlly=-1;
    readonly int[] visibleHealthBuffer=new int[4];
    int[] VisibleAllyHealth(){for(int i=0;i<4;i++)visibleHealthBuffer[i]=(departedMask&(1<<i))!=0?0:allyHealth[i];return visibleHealthBuffer;}
    void ChangeTrust(int i,int amount){if(!AllyAlive(i))return;allyTrust[i]=Mathf.Clamp(allyTrust[i]+amount,0,100);if(allyTrust[i]==0){departedMask|=1<<i;message+=" | "+AllyName(i)+T(" abandona el grupo."," leaves the party.");}}
    string AllyMood(int i)=>allyTrust[i]<30?T("No sé si puedo seguir confiando en ti.","I do not know if I can trust you anymore."):allyTrust[i]>=80?T("Cuenta conmigo. Llegaremos hasta el final.","Count on me. We will make it to the end."):i==0?T("Mantengámonos juntos.","Stay together."):i==1?T("Tenemos que cuidar nuestras heridas.","We must tend our wounds."):i==2?T("No pienso morir aquí.","I will not die here."):T("Revisemos nuestros recursos.","Let us check our supplies.");
    void CareAlly(int i){if(!AllyAlive(i))return;if(Quantity(0)==0){message=T("No tienes vendas.","No bandages.");Refresh();return;}if(allyHealth[i]>=allyMax[i]&&allyTrust[i]>=100)return;bag.Remove(0);allyHealth[i]=Mathf.Min(allyMax[i],allyHealth[i]+15);ChangeTrust(i,10);message=T("Gracias por ayudarme.","Thanks for helping me.");Refresh();}

    string AllyRole(int i)=>i==0?T("Protector","Protector"):i==1?T("Apoyo médico","Medic"):i==2?T("Atacante","Striker"):T("Superviviente","Survivor");
    string AllyStory(int i)=>i==0?T("Desperté junto a la carretera. Intenté ayudar a los pasajeros, pero la niebla nos separó. No pienso dejar a nadie atrás otra vez.","I woke beside the road. I tried to help the passengers, but the fog separated us. I will not leave anyone behind again."):i==1?T("Salí de la combi y corrí al bosque. Tengo conocimientos de primeros auxilios. Todavía podemos encontrar a más sobrevivientes.","I escaped the van and ran into the forest. I know first aid. We can still find more survivors."):i==2?T("Me refugié en una casa después del choque. Esas cosas rondan las calles. Si quieren acabar conmigo, tendrán que esforzarse más.","I hid in a house after the crash. Those things roam the streets. They will have to try harder to kill me."):T("Llegué al pueblo buscando ayuda. Encontré símbolos extraños. Estas cosas no aparecieron por casualidad.","I reached the village looking for help. I found strange symbols. These things did not appear by chance.");
    void TalkAlly(int i){if(i<0||i>=4||(allyMask&(1<<i))!=0)return;talkingAlly=i;Show(ScreenId.AllyDialogue);}
    bool AllyAlive(int i)=>(allyMask&(1<<i))!=0&&allyHealth[i]>0&&(departedMask&(1<<i))==0;
    void Recruit(int i){if(i<0||i>=4||(allyMask&(1<<i))!=0)return;allyMask|=1<<i;allyHealth[i]=allyMax[i];GainXP(10);message=AllyName(i)+T(" se une al grupo."," joins the party.");Show(ScreenId.Hud);}
    IEnumerator AllyTurns(){allyStagger=false;for(int j=0;j<4;j++)allyCooldown[j]=Mathf.Max(0,allyCooldown[j]-1);for(int i=0;i<4;i++){if(!AllyAlive(i))continue;if(enemy==0&&companionHP==0)break;if(allyHealth[i]<allyMax[i]*.4f&&(allySupplies[i*2+1]>0||allySupplies[i*2]>0)){int id=allySupplies[i*2+1]>0?1:0;allySupplies[i*2+id]--;allyHealth[i]=Mathf.Min(allyMax[i],allyHealth[i]+(id==1?25:15));message+=" | "+AllyName(i)+T(" se cura"," heals");if(road!=null)road.AllyAction(i,1);Show(ScreenId.Combat);yield return new WaitForSecondsRealtime(.55f);continue;}if(i==1&&allyCooldown[i]==0&&Quantity(0)>0){int weakest=-1;float ratio=hp/100f;for(int j=0;j<4;j++)if(AllyAlive(j)&&allyHealth[j]/(float)allyMax[j]<ratio){weakest=j;ratio=allyHealth[j]/(float)allyMax[j];}if(ratio<.55f){allyCooldown[i]=3;bag.Remove(0);if(weakest<0)hp=Mathf.Min(100,hp+(PersonalDone(1)?25:15));else allyHealth[weakest]=Mathf.Min(allyMax[weakest],allyHealth[weakest]+(PersonalDone(1)?25:15));message+=T(" | Valeria cura"," | Valeria heals");if(road!=null)road.AllyAction(i,1);Show(ScreenId.Combat);yield return new WaitForSecondsRealtime(.55f);continue;}}bool armed=allyWear[i]>0;int type=allyWeaponType[i];int hit=armed?(type==0?12:type==1?7:type==2?16:10):5;if(armed)allyWear[i]--;bool special=armed&&allyCooldown[i]==0&&(i==2||i==3);if(special){allyCooldown[i]=3;if(i==2){hit+=PersonalDone(2)?16:10;message+=T(" | Golpe brutal"," | Brutal strike");}}if(allyTrust[i]>=80)hit+=2;if(road!=null)road.AllyAction(i,0);yield return new WaitForSecondsRealtime(.25f);if(UnityEngine.Random.value>(allyTrust[i]<30?.6f:allyTrust[i]>=80?.9f:.8f)){message+=" | "+AllyName(i)+T(" falla"," misses");Show(ScreenId.Combat);yield return new WaitForSecondsRealtime(.3f);continue;}if(special&&i==3&&UnityEngine.Random.value<(PersonalDone(3)?.65f:.45f)){allyStagger=true;message+=T(" | Golpe táctico"," | Tactical strike");}if(companionHP>0&&(enemy==0||companionHP<enemy))companionHP=Mathf.Max(0,companionHP-hit);else enemy=Mathf.Max(0,enemy-hit);message+=" | "+AllyName(i)+" -"+hit;if(road!=null)road.CombatImpact(false);Show(ScreenId.Combat);yield return new WaitForSecondsRealtime(.3f);}if(enemy==0&&companionHP>0)targetIndex=1;else if(companionHP==0)targetIndex=0;}
    int companionHP, targetIndex; bool groupFight;
    int EnemyMax=>guardianFight?120:chapter>=5?90+(chapter-5)*25:chapter==4?85:chapter==3?65:55;
    int enemyRound;
    bool SpecialAttack=>!guardianFight&&chapter>=2&&chapter<=7&&enemyRound%3==2;
    string SpecialName=>chapter==2?T("Desgarro","Rend"):chapter==3?T("Aullido","Howl"):chapter==4?T("Embestida","Charge"):chapter==5?T("Toque infeccioso","Infectious touch"):chapter==6?T("Acecho feroz","Fierce ambush"):T("Golpe de piedra","Stone strike");
    bool GuardianHeavy=>guardianFight&&guardianTurn%3==2;
    void BeginGuardian(){guardianFight=true;guardianTurn=0;road.PrepareGuardian();BeginCombat();}
    void SolveTablet(bool correct){if(!correct){ChangeSanity(-3);message=T("La piedra permanece inmóvil.","The stone remains still.");Show(ScreenId.Puzzle);return;}if(!tabletSolved){tabletSolved=true;GainXP(50);}Show(ScreenId.Notebook);}
    string EnemyName=>guardianFight?T("EL GUARDIÁN DEL QUINTO SOL","GUARDIAN OF THE FIFTH SUN"):chapter>=5?ExpansionEnemy():road!=null&&road.Village?"EL VIGÍA":road!=null&&road.Forest?"EL ERRANTE":"EL DESOLLADO";
    readonly int[] levelThresholds={0,100,250,450,700,1000};
    int Level{get{int level=1;for(int i=1;i<levelThresholds.Length;i++)if(xp>=levelThresholds[i])level=i+1;return level;}}
    int Strength=>10+Level-1;
    int Resistance=>5+Level-1;
    int Agility=>10+Level-1;
    int BaseLuck=>50+(Level-1)*2+(Armor(11)?5:0);
    bool Skill(int id)=>(skills&(1<<id))!=0;
    int SkillPoints{get{int spent=0;for(int i=0;i<5;i++)if(Skill(i))spent++;return Mathf.Max(0,Level-1-spent);}}
    void GainXP(int amount){int old=Level;xp+=amount;Notify("+"+amount+" XP");if(Level>old){Notify(T("NIVEL ","LEVEL ")+Level);UISound(true);}}
    void UnlockSkill(int id){if(!Skill(id)&&SkillPoints>0){skills|=1<<id;message=T("Habilidad desbloqueada.","Skill unlocked.");}else message=T("Sin puntos o ya desbloqueada.","No points or already unlocked.");Refresh();}
    void BuildProgress()
    {
        Color gold=new Color32(174,145,91,255),panel=new Color32(35,42,32,255);
        Panel("Progress background",Vector2.zero,Vector2.one,new Color32(22,23,21,255));
        Label(root,T("H A B I L I D A D E S","S K I L L S"),new Vector2(.06f,.86f),new Vector2(.94f,.96f),48,bone).alignment=TextAnchor.MiddleLeft;
        Label(root,T("PROGRESIÓN DEL SUPERVIVIENTE","SURVIVOR PROGRESSION"),new Vector2(.06f,.80f),new Vector2(.94f,.86f),23,gold).alignment=TextAnchor.MiddleLeft;
        Panel("Rule",new Vector2(.06f,.79f),new Vector2(.94f,.794f),gold);
        Panel("Stats",new Vector2(.06f,.19f),new Vector2(.30f,.75f),panel);
        var portrait=Panel("Portrait",new Vector2(.13f,.55f),new Vector2(.23f,.73f),new Color32(48,57,43,255));
        CharacterPortrait(portrait,"Protagonista",64);
        Label(root,T("Nivel ","Level ")+Level,new Vector2(.07f,.48f),new Vector2(.29f,.55f),34,bone);
        float progress=Level<6?Mathf.Clamp01((xp-levelThresholds[Level-1])/(float)(levelThresholds[Level]-levelThresholds[Level-1])):1f;
        CombatBar(new Vector2(.08f,.43f),new Vector2(.28f,.46f),progress,gold,"");
        Label(root,"XP "+xp+(Level<6?" / "+levelThresholds[Level]:" MAX"),new Vector2(.07f,.37f),new Vector2(.29f,.43f),23,bone);
        Label(root,T("Puntos disponibles: ","Available points: ")+SkillPoints,new Vector2(.07f,.31f),new Vector2(.29f,.37f),26,gold);
        Label(root,T("Fuerza ","Strength ")+Strength+T(" | Resistencia "," | Resistance ")+Resistance+"\n"+T("Agilidad ","Agility ")+Agility+T(" | Suerte base "," | Base luck ")+BaseLuck,new Vector2(.07f,.20f),new Vector2(.29f,.30f),22,bone);
        string[] names={T("Golpe preciso","Precise strike"),T("Instinto de supervivencia","Survival instinct"),T("Primeros auxilios","First aid"),T("Escape rápido","Quick escape"),T("Fortuna","Fortune")};
        string[] effects={T("Precisión +8 puntos","Accuracy +8 points"),T("Daño al cubrirse -2 HP","Guard damage -2 HP"),T("Curación +5 HP","Healing +5 HP"),T("Probabilidad de huida +10 puntos","Escape chance +10 points"),T("Crítico +5 puntos","Critical chance +5 points")};
        string[] icons={"+","O","+"," >", "*"};
        Panel("Skill trunk",new Vector2(.35f,.25f),new Vector2(.353f,.71f),gold);
        for(int k=0;k<5;k++){
            int id=k;float y=.65f-k*.105f;
            Panel("Branch",new Vector2(.35f,y+.045f),new Vector2(.39f,y+.049f),gold);
            var node=Panel("Skill node",new Vector2(.39f,y),new Vector2(.94f,y+.09f),panel);
            var emblem=Panel("Skill icon",new Vector2(.40f,y+.012f),new Vector2(.445f,y+.078f),Skill(k)?gold:new Color32(48,57,43,255));
            Label(emblem,icons[k],Vector2.zero,Vector2.one,34,Skill(k)?dark:bone);
            var title=Label(node,names[k],new Vector2(.12f,.48f),new Vector2(.70f,.98f),27,bone);
            title.alignment=TextAnchor.MiddleLeft;choices.Add(title);actions.Add(()=>UnlockSkill(id));
            Label(node,effects[k],new Vector2(.12f,.02f),new Vector2(.72f,.48f),22,gold).alignment=TextAnchor.MiddleLeft;
            Label(node,Skill(k)?T("ACTIVA","ACTIVE"):SkillPoints>0?T("1 PUNTO","1 POINT"):T("BLOQUEADA","LOCKED"),new Vector2(.72f,.05f),new Vector2(.99f,.95f),21,Skill(k)?bone:gold);
        }
        Label(root,message,new Vector2(.06f,.12f),new Vector2(.94f,.19f),24,gold);
        Label(root,T("W/S o flechas: elegir  |  ENTER: desbloquear  |  ESC: volver","W/S or arrows: select  |  ENTER: unlock  |  ESC: back"),new Vector2(.06f,.03f),new Vector2(.94f,.09f),22,bone);
        Highlight();
    }
    int inventoryCursor;
    int InventoryItem(int index){for(int id=0;id<17;id++){int n=Quantity(id);if(index<n)return id;index-=n;}return -1;}
    string ItemDescription(int id)=>id==0?T("Venda limpia. Recupera 15 HP.","Clean bandage. Restores 15 HP."):id==1?T("Material médico. Recupera 25 HP.","Medical supplies. Restores 25 HP."):id==2?T("Arma improvisada. Daño: 25.","Improvised weapon. Damage: 25."):id==3?T("Arma de filo. Daño: 35.","Bladed weapon. Damage: 35."):id==4?T("Ilumina el camino. ENTER para alternar.","Lights the road. ENTER to toggle."):id==5?T("Recarga 50% de batería.","Restores 50% battery."):id==6?T("Recupera 25 de cordura.","Restores 25 sanity."):id==7?T("Reduce riesgo de aturdimiento.","Reduces stun risk."):id==8?T("Reduce daño físico en 3.","Reduces physical damage by 3."):id==9?T("Precisión +5 puntos.","Accuracy +5 points."):id==10?T("Huida +8 puntos.","Escape +8 points."):id==11?T("Suerte +5.","Luck +5."):id>=12&&id<=14?T("Material de fabricación. Usa una mesa de trabajo.","Crafting material. Use a workbench."):id==15?T("Recupera 35 de saciedad.","Restores 35 satiety."):id==16?T("Recupera 45 de hidratación.","Restores 45 hydration."):T("Espacio disponible.","Empty space.");
    void IconShape(Transform parent,Vector2 center,Vector2 size,float angle,Color color)
    {
        var g=new GameObject("Icon shape",typeof(RectTransform),typeof(Image));g.transform.SetParent(parent,false);var rt=g.GetComponent<RectTransform>();rt.anchorMin=center-size*.5f;rt.anchorMax=center+size*.5f;rt.offsetMin=rt.offsetMax=Vector2.zero;rt.localRotation=Quaternion.Euler(0,0,angle);g.GetComponent<Image>().color=color;
    }
    void ItemIcon(Transform parent,int id)
    {
        if(id<0)return;
        if(id==0){IconShape(parent,new Vector2(.5f,.58f),new Vector2(.54f,.23f),25,bone);IconShape(parent,new Vector2(.5f,.58f),new Vector2(.18f,.23f),25,moss);}
        if(id==1){IconShape(parent,new Vector2(.5f,.58f),new Vector2(.55f,.38f),0,bone);var red=new Color32(145,52,42,255);IconShape(parent,new Vector2(.5f,.58f),new Vector2(.12f,.27f),0,red);IconShape(parent,new Vector2(.5f,.58f),new Vector2(.29f,.10f),0,red);}
        if(id==2||id==3){IconShape(parent,new Vector2(.5f,.60f),new Vector2(id==2?.12f:.21f,.53f),-35,new Color32(167,170,157,255));IconShape(parent,new Vector2(.32f,.39f),new Vector2(.13f,.19f),-35,brown);}
        if(id==15||id==16){IconShape(parent,new Vector2(.5f,.58f),new Vector2(.30f,.42f),0,id==15?brown:new Color32(90,145,170,255));IconShape(parent,new Vector2(.5f,.77f),new Vector2(.18f,.08f),0,bone);}
        if(id>=12&&id<=14){IconShape(parent,new Vector2(.5f,.58f),new Vector2(.48f,.32f),id==12?25:0,id==12?new Color32(150,155,148,255):id==13?bone:moss);}
        if(id==5){IconShape(parent,new Vector2(.5f,.58f),new Vector2(.25f,.40f),0,moss);IconShape(parent,new Vector2(.5f,.80f),new Vector2(.12f,.06f),0,bone);}
        if(id==6){IconShape(parent,new Vector2(.5f,.60f),new Vector2(.30f,.30f),45,new Color32(174,145,91,255));}
        if(id>=7&&id<=11){IconShape(parent,new Vector2(.5f,.58f),new Vector2(.40f,.35f),0,moss);Label(parent,id==7?"H":id==8?"V":id==9?"G":id==10?"B":"T",new Vector2(.30f,.40f),new Vector2(.70f,.76f),28,bone);}
        if(id==4){IconShape(parent,new Vector2(.5f,.54f),new Vector2(.20f,.35f),0,moss);IconShape(parent,new Vector2(.5f,.73f),new Vector2(.35f,.14f),0,bone);}
    }
    void BuildInventory()
    {
        Color gold=new Color32(174,145,91,255), night=new Color32(19,24,20,255), tile=new Color32(35,42,32,255);
        Panel("Inventory background",Vector2.zero,Vector2.one,night);
        Label(root,T("M O C H I L A","B A C K P A C K"),new Vector2(.06f,.85f),new Vector2(.58f,.96f),52,bone).alignment=TextAnchor.MiddleLeft;
        Label(root,T("CAPACIDAD","CAPACITY")+"  "+CountItems()+" / 12",new Vector2(.66f,.89f),new Vector2(.94f,.95f),26,gold);
        Panel("Capacity track",new Vector2(.68f,.86f),new Vector2(.94f,.875f),tile);
        Panel("Capacity fill",new Vector2(.68f,.86f),new Vector2(.68f+.26f*Mathf.Clamp01(CountItems()/12f),.875f),gold);
        Panel("Header rule",new Vector2(.06f,.83f),new Vector2(.94f,.833f),gold);
        for(int i=0;i<12;i++){
            float x=.06f+(i%4)*.132f,y=.61f-(i/4)*.19f;int id=InventoryItem(i);
            Panel("Inventory border "+i,new Vector2(x,y),new Vector2(x+.122f,y+.175f),i==inventoryCursor?gold:new Color32(65,72,55,255));
            var cell=Panel("Inventory cell "+i,new Vector2(x+.002f,y+.003f),new Vector2(x+.120f,y+.172f),i==inventoryCursor?new Color32(77,83,58,255):tile);
            ItemIcon(cell,id);
            Label(cell,id<0?"—":ItemName(id),new Vector2(.02f,.02f),new Vector2(.98f,.25f),23,bone);
        }
        int current=InventoryItem(inventoryCursor);
        var detail=Panel("Item detail",new Vector2(.61f,.23f),new Vector2(.94f,.785f),tile);
        Label(detail,T("OBJETO SELECCIONADO","SELECTED ITEM"),new Vector2(.04f,.88f),new Vector2(.96f,.98f),23,gold);
        var preview=Panel("Item preview",new Vector2(.705f,.49f),new Vector2(.845f,.70f),night);
        ItemIcon(preview,current);
        Label(root,current<0?T("Espacio vacío","Empty slot"):ItemName(current),new Vector2(.625f,.425f),new Vector2(.925f,.49f),36,bone);
        Label(root,ItemDescription(current)+(current==2||current==3?"\n"+T("Durabilidad: ","Durability: ")+Durability(current):current>=7&&current<=11?"\n"+(Armor(current)?T("Equipado","Equipped"):T("ENTER: equipar","ENTER: equip")):""),new Vector2(.625f,.285f),new Vector2(.925f,.425f),25,bone);
        Label(root,"HP "+hp+" / 100",new Vector2(.625f,.235f),new Vector2(.925f,.28f),22,gold);
        Label(root,T("ACCESO RÁPIDO","QUICK ACCESS"),new Vector2(.06f,.17f),new Vector2(.58f,.22f),23,gold).alignment=TextAnchor.MiddleLeft;
        for(int i=0;i<3;i++){float x=.06f+i*.177f;var cell=Panel("Assigned slot",new Vector2(x,.075f),new Vector2(x+.166f,.165f),tile);Label(cell,(i+1)+"  "+(Quantity(slots[i])>0?ItemName(slots[i]):"—"),Vector2.zero,Vector2.one,24,bone);}
        Label(root,T("L: Libreta  |  P: Progreso  |  J: Misiones","L: Notebook  |  P: Progress  |  J: Quests"),new Vector2(.61f,.13f),new Vector2(.94f,.20f),22,gold);
        Label(root,T("WASD / Flechas: mover   ENTER: usar   1-3: asignar   ESC/TAB: cerrar","WASD / Arrows: move   ENTER: use   1-3: assign   ESC/TAB: close"),new Vector2(.06f,.015f),new Vector2(.94f,.065f),22,bone);
    }
    void InventoryInput(Keyboard k)
    {
        if(k.escapeKey.wasPressedThisFrame||k.tabKey.wasPressedThisFrame){Show(ScreenId.Hud);return;}
        if(k.jKey.wasPressedThisFrame){Show(ScreenId.Quests);return;}
        if(k.pKey.wasPressedThisFrame){Show(ScreenId.Progress);return;}
        if(k.lKey.wasPressedThisFrame){Show(ScreenId.Notebook);return;}
        int next=inventoryCursor;
        if(k.aKey.wasPressedThisFrame||k.leftArrowKey.wasPressedThisFrame)next=(next+11)%12;
        else if(k.dKey.wasPressedThisFrame||k.rightArrowKey.wasPressedThisFrame)next=(next+1)%12;
        else if(k.wKey.wasPressedThisFrame||k.upArrowKey.wasPressedThisFrame)next=(next+8)%12;
        else if(k.sKey.wasPressedThisFrame||k.downArrowKey.wasPressedThisFrame)next=(next+4)%12;
        else if(k.enterKey.wasPressedThisFrame||k.numpadEnterKey.wasPressedThisFrame){int id=InventoryItem(next);if(id>=0)UseItem(id);}
        else if(k.digit1Key.wasPressedThisFrame||k.digit2Key.wasPressedThisFrame||k.digit3Key.wasPressedThisFrame)slots[k.digit1Key.wasPressedThisFrame?0:k.digit2Key.wasPressedThisFrame?1:2]=InventoryItem(next);
        else return;
        inventoryCursor=next;Show(ScreenId.Inventory);
    }
    int quickSlot, weapon=-1;
    bool torchOn;
    float battery=100,savedBattery=100;
    Text survivalLabel;
    float hunger=100,thirst=100,stamina=100,savedHunger=100,savedThirst=100,savedStamina=100,deprivationTimer;
    bool exhausted;
    float TickSurvival(Keyboard k){
        float dt=Time.deltaTime;bool moving=k.wKey.isPressed||k.aKey.isPressed||k.sKey.isPressed||k.dKey.isPressed;
        bool sprint=moving&&!k.leftCtrlKey.isPressed&&k.leftShiftKey.isPressed&&!exhausted&&stamina>0;
        float scale=hard?1.5f:.85f;
        hunger=Mathf.Max(0,hunger-dt*.035f*scale*(sprint?1.5f:1));
        thirst=Mathf.Max(0,thirst-dt*.06f*scale*(sprint?2:1));
        stamina=Mathf.Clamp(stamina+dt*(sprint?(hard?-18:-15):((hunger<25||thirst<25)?5:12)),0,100);
        if(stamina<=0)exhausted=true;else if(stamina>=30)exhausted=false;
        if(hunger<=0||thirst<=0){deprivationTimer+=dt;if(deprivationTimer>=10){deprivationTimer=0;hp=Mathf.Max(0,hp-2);Show(hp==0?ScreenId.Death:ScreenId.Hud);}}else deprivationTimer=0;
        if(survivalLabel!=null)survivalLabel.text=T("Saciedad ","Food ")+Mathf.CeilToInt(hunger)+"% | "+T("Agua ","Water ")+Mathf.CeilToInt(thirst)+"% | "+T("Energía ","Energy ")+Mathf.CeilToInt(stamina)+"%";if(survivalLabel!=null&&road!=null){string alert=road.AlertState;survivalLabel.text+=alert=="Chase"?T(" | PERSECUCIÓN"," | CHASE"):alert=="Investigate"||alert=="Search"?T(" | ALERTA"," | ALERT"):"";}
        return (sprint?1.55f:1f)*(hunger<25||thirst<25?.8f:1f)*(exhausted?.85f:1f);
    }
    Text batteryLabel,sanityLabel;
    Image sanityShade;
    float sanity=100,savedSanity=100;
    bool erranteDefeated,savedErranteDefeated,reportReward,savedReportReward;
    string ExpansionTitle()=>chapter==5?T("EL HOSPITAL ABANDONADO","THE ABANDONED HOSPITAL"):chapter==6?T("LOS TÚNELES","THE TUNNELS"):chapter==7?T("EL TEMPLO DEL QUINTO SOL","THE FIFTH SUN TEMPLE"):T("EL DESPERTAR DEL ÚLTIMO DIOS","THE LAST GOD AWAKENS");
    string ExpansionEnemy()=>chapter==5?T("LA SOMBRA","THE SHADE"):chapter==6?T("EL RASTREADOR","THE CRAWLER"):chapter==7?T("EL CENTINELA","THE SENTINEL"):T("EL ÚLTIMO DIOS","THE LAST GOD");
    bool ExpansionPuzzleDone=>(expansionPuzzles&(1<<chapter))!=0;
    string ExpansionQuestion()=>chapter==5?T("El registro dice: sala 2, cama 4, turno 1. Introduce el código en ese orden.","The record says: room 2, bed 4, shift 1. Enter the code in that order."):chapter==6?T("La nota indica: primero abre el conducto, después activa la bomba.","The note says: open the duct first, then activate the pump."):chapter==7?T("La inscripción dice: el mundo actual es el quinto. ¿Qué símbolo corresponde?","The inscription says: the current world is the fifth. Which symbol matches?"):T("El sello exige recordar el orden: tierra, agua, fuego.","The seal requires the order: earth, water, fire.");
    string ExpansionAnswer(int q){string[] a=chapter==5?new[]{"214","241","421"}:chapter==6?new[]{T("Conducto, bomba","Duct, pump"),T("Bomba, conducto","Pump, duct"),T("Solo bomba","Pump only")}:chapter==7?new[]{T("Tercer sol","Third sun"),T("Cuarto sol","Fourth sun"),T("Quinto sol","Fifth sun")}:new[]{T("Fuego, tierra, agua","Fire, earth, water"),T("Tierra, agua, fuego","Earth, water, fire"),T("Agua, fuego, tierra","Water, fire, earth")};return a[q];}
    void SolveExpansion(int q){if(ExpansionPuzzleDone)return;if(q!=(chapter==6?0:chapter==7?2:1)){ChangeSanity(-3);message=T("Respuesta incorrecta.","Incorrect answer.");Refresh();return;}expansionPuzzles|=1<<chapter;GainXP(40);message=T("Mecanismo desbloqueado.","Mechanism unlocked.");Show(ScreenId.Hud);}
    int FinalPhase=>enemy>110?1:enemy>55?2:3;
    bool FinalHeavy=>chapter==8&&finalTurn%3==2;
    bool ExpansionCleared=>(expansionWins&(1<<chapter))!=0;
    string CurrentObjective(){if(chapter>=5)return ExpansionTitle()+" | "+(!ExpansionPuzzleDone?T("Resuelve el mecanismo del refugio","Solve the shelter mechanism"):ExpansionCleared?T("Alcanza la salida","Reach the exit"):T("Derrota a ","Defeat ")+ExpansionEnemy());if(chapter<2)return T("Sobrevive al accidente","Survive the crash");if(chapter==2)return T("Encuentra la salida de la carretera","Find the road exit");if(chapter==3)return forestAltar?T("Encuentra la salida del bosque","Find the forest exit"):T("Investiga el altar del bosque","Investigate the forest altar");return chapter==4?(churchOpened?(tabletSolved?(guardianDefeated?T("Alcanza la salida del pueblo","Reach the village exit"):T("Enfrenta al guardián en el altar","Face the guardian at the altar")):T("Descifra la piedra de los soles","Decipher the stone of the suns")):villageKeyFound?T("Abre la iglesia","Open the church"):T("Busca la llave de la iglesia","Find the church key")):T("Fin de la demo","End of demo");}
    void ReportAltar(){if(!forestAltar||reportReward)return;reportReward=true;GainXP(30);ChangeSanity(10);MateoReply(T("Ese símbolo... no es la primera vez que lo veo. Ten cuidado.","That symbol... I have seen it before. Be careful."));}
    void JournalRow(string name,string detail,bool done,float x,float y,float width,float height)
    {
        Color gold=new Color32(174,145,91,255);
        var p=Panel("Journal entry",new Vector2(x,y),new Vector2(x+width,y+height),new Color32(35,42,32,255));
        Label(p,name,new Vector2(.035f,.48f),new Vector2(.72f,.98f),23,bone).alignment=TextAnchor.MiddleLeft;
        Label(p,done?T("HECHO","DONE"):T("PENDIENTE","PENDING"),new Vector2(.72f,.48f),new Vector2(.98f,.98f),17,done?moss:gold);
        Label(p,detail,new Vector2(.035f,0),new Vector2(.98f,.48f),19,bone).alignment=TextAnchor.MiddleLeft;
    }
    void BuildQuests()
    {
        Color gold=new Color32(174,145,91,255);
        Panel("Journal background",Vector2.zero,Vector2.one,new Color32(22,23,21,255));
        Label(root,T("D I A R I O   D E   M I S I O N E S","Q U E S T   J O U R N A L"),new Vector2(.045f,.88f),new Vector2(.95f,.97f),44,bone).alignment=TextAnchor.MiddleLeft;
        Label(root,CurrentObjective(),new Vector2(.045f,.82f),new Vector2(.95f,.88f),24,gold).alignment=TextAnchor.MiddleLeft;
        Panel("Journal rule",new Vector2(.045f,.81f),new Vector2(.955f,.814f),gold);
        Label(root,T("PRINCIPALES","MAIN QUESTS"),new Vector2(.045f,.75f),new Vector2(.49f,.81f),27,gold);
        Label(root,T("SECUNDARIAS","SIDE QUESTS"),new Vector2(.51f,.75f),new Vector2(.955f,.81f),27,gold);
        JournalRow(T("Escapar de la carretera","Escape the road"),T("Alcanza la salida | 20 XP","Reach the exit | 20 XP"),chapter>=3,.045f,.67f,.445f,.075f);
        JournalRow(T("El símbolo del bosque","The forest symbol"),T("Investiga el altar | 40 XP","Investigate the altar | 40 XP"),forestAltar,.045f,.59f,.445f,.075f);
        JournalRow(T("La piedra de los soles","Stone of the suns"),T("Descifra la piedra | 50 XP","Decipher the stone | 50 XP"),tabletSolved,.045f,.51f,.445f,.075f);
        JournalRow(T("El guardián","The guardian"),T("Derrota al guardián | 150 XP","Defeat the guardian | 150 XP"),guardianDefeated,.045f,.43f,.445f,.075f);
        string[] zones={T("Hospital","Hospital"),T("Túneles","Tunnels"),T("Templo","Temple"),T("Santuario final","Final sanctuary")};
        for(int i=0;i<4;i++){
            int bit=1<<(i+5);bool puzzle=(expansionPuzzles&bit)!=0,win=(expansionWins&bit)!=0;
            JournalRow(zones[i],(puzzle?T("Mecanismo listo","Mechanism solved"):T("Mecanismo","Mechanism"))+" 40 XP | "+(win?T("Jefe vencido","Boss defeated"):T("Jefe","Boss"))+" 70 XP",puzzle&&win,.045f,.35f-i*.08f,.445f,.075f);
        }
        JournalRow(T("Una voz amiga","A friendly voice"),T("Ayuda a Mateo con una venda | 15 XP","Give Mateo a bandage | 15 XP"),helpedMateo,.51f,.67f,.445f,.075f);
        JournalRow(T("Secretos de la cabaña","Cabin secrets"),T("Lee la nota | 20 XP","Read the note | 20 XP"),forestNote,.51f,.59f,.445f,.075f);
        JournalRow(T("El Errante","The Wanderer"),T("Derrota a la criatura | 20 XP","Defeat the creature | 20 XP"),erranteDefeated,.51f,.51f,.445f,.075f);
        JournalRow(T("El informe de Mateo","Mateo's report"),T("Informa sobre el altar | 30 XP","Report the altar | 30 XP"),reportReward,.51f,.43f,.445f,.075f);
        Label(root,T("PERSONALES  /  65 DE CONFIANZA","PERSONAL  /  65 TRUST"),new Vector2(.51f,.375f),new Vector2(.955f,.425f),24,gold);
        string[] requirements={T("Ayuda al pasajero herido","Help the injured passenger"),T("2 vendas y 1 botiquín","2 bandages and 1 medkit"),T("Derrota al Errante","Defeat the Wanderer"),T("Documento y piedra resuelta","Document and solved stone")};
        for(int i=0;i<4;i++)JournalRow(AllyName(i)+" | "+PersonalTitle(i),requirements[i]+" | 60 XP",PersonalDone(i),.51f,.30f-i*.075f,.445f,.07f);
        Label(root,T("ESC: cerrar diario","ESC: close journal"),new Vector2(.045f,.005f),new Vector2(.49f,.055f),21,gold);
    }
    bool rested,savedRested;
    bool metMateo,helpedMateo,tradedMateo,savedMetMateo,savedHelpedMateo,savedTradedMateo;
    string dialogueLine="";
    void TalkMateo(){if(!metMateo){metMateo=true;GainXP(15);dialogueLine=T("¿También venías en la combi? Vi algo junto al altar. No era humano.","Were you on the van too? I saw something by the altar. It was not human.");}else dialogueLine=T("No te quedes demasiado tiempo entre los árboles.","Do not stay among the trees too long.");Show(ScreenId.Dialogue);}
    void MateoReply(string line){dialogueLine=line;Show(ScreenId.Dialogue);}
    void HelpMateo(){if(helpedMateo||Quantity(0)==0)return;bag.Remove(0);helpedMateo=true;ChangeSanity(10);GainXP(15);MateoReply(T("Gracias. Escuché voces cerca del altar. No respondas si te llaman por tu nombre.","Thank you. I heard voices near the altar. Do not answer if they call your name."));}
    void TradeMateo(){if(tradedMateo||!helpedMateo||Quantity(1)==0)return;medicine--;bag.Add(5);tradedMateo=true;MateoReply(T("Toma estas pilas. Las necesitarás más que yo.","Take these batteries. You need them more than I do."));}

    string SanityState()=>sanity>75?T("Estable","Stable"):sanity>50?T("Inquietud","Unease"):sanity>25?T("Ansiedad","Anxiety"):sanity>0?T("Pánico","Panic"):T("Colapso","Collapse");
    void ChangeSanity(float amount){sanity=Mathf.Clamp(sanity+amount,0,100);}
    void TickSanity(){int before=road.ScareCount;road.TickAtmosphere(battery,sanity);if(chapter==3&&!road.NearShelter)ChangeSanity(-Time.deltaTime*(torchOn?.035f:.15f)*(hard?1.5f:1));if(!road.NearShelter&&road.ScareCount!=before)ChangeSanity(hard?-7:-3);if(sanityLabel!=null)sanityLabel.text=T("Cordura: ","Sanity: ")+Mathf.CeilToInt(sanity)+"% | "+SanityState();if(sanityShade!=null){float alpha=Mathf.Clamp01((65-sanity)/65f)*(.12f+.035f*Mathf.Sin(Time.time*3));sanityShade.color=new Color(.22f,.06f,.12f,alpha);}}
    void TickBattery(){if(torchOn){battery=Mathf.Max(0,battery-Time.deltaTime*(hard?.8f:.45f));if(battery<=0){torchOn=false;road.SetFlashlight(false);}}TickSanity();if(batteryLabel!=null)batteryLabel.text=Quantity(4)>0?T("Linterna: ","Flashlight: ")+Mathf.CeilToInt(battery)+"% "+(torchOn?T("ENCENDIDA","ON"):T("APAGADA","OFF")):"";}
    List<int> bag=new List<int>();
    int[] slots={1,-1,-1};
    int CountItems()=>bag.Count+medicine;
    string ItemName(int id)=>id==0?T("Venda","Bandage"):id==1?T("Botiquín","Medkit"):id==2?T("Tubo","Pipe"):id==3?T("Machete","Machete"):id==4?T("Linterna","Flashlight"):id==5?T("Pilas","Batteries"):id==6?T("Amuleto","Charm"):id==7?T("Casco","Helmet"):id==8?T("Chaleco","Vest"):id==9?T("Guantes","Gloves"):id==10?T("Botas","Boots"):id==11?T("Talismán","Talisman"):id==12?T("Chatarra","Scrap"):id==13?T("Tela","Cloth"):id==14?T("Cinta","Tape"):id==15?T("Alimento","Food"):id==16?T("Agua","Water"):"—";
    int Quantity(int id){if(id==1)return medicine;int count=0;foreach(int item in bag)if(item==id)count++;return count;}
    void UseItem(int id){if(Quantity(id)==0)return;if(id==15){if(hunger>=100)return;hunger=Mathf.Min(100,hunger+35);bag.Remove(id);return;}if(id==16){if(thirst>=100)return;thirst=Mathf.Min(100,thirst+45);bag.Remove(id);return;}if(id==0||id==1){if(hp==100)return;hp=Mathf.Min(100,hp+(id==0?15:25)+(Skill(2)?5:0));if(id==1)medicine--;else bag.Remove(id);}else if(id==5){if(battery>=100||Quantity(4)==0)return;battery=Mathf.Min(100,battery+50);bag.Remove(id);}else if(id==6){if(sanity>=100)return;ChangeSanity(25);bag.Remove(id);}else if(id==4){if(battery<=0)return;torchOn=!torchOn;if(road!=null)road.SetFlashlight(torchOn);}else if(id>=7&&id<=11){armorMask^=1<<(id-7);}else if(id==2||id==3){if(Durability(id)<=0){if(id==2)pipeWear=30;else macheteWear=45;}weapon=id;equipped=true;}}
    void DropSelected(){int id=slots[quickSlot];if(road==null||Quantity(id)==0)return;road.DropItem(id);if(id==1)medicine--;else bag.Remove(id);if(Quantity(id)==0){if(id>=7&&id<=11)armorMask&=~(1<<(id-7));if(weapon==id){weapon=-1;equipped=false;}if(id==4){torchOn=false;road.SetFlashlight(false);}}}

    RectTransform HudBox(string name, float x, float y, float w, float h, string value, int size, bool active=false)
    {
        var p=Panel(name,new Vector2(x,y),new Vector2(x+w,y+h),new Color32(25,24,20,235));
        var outline=p.gameObject.AddComponent<Outline>();
        outline.effectColor=active?bone:new Color32(142,130,114,255);
        outline.effectDistance=new Vector2(2,-2);
        Label(p,value,Vector2.zero,Vector2.one,size,bone);
        return p;
    }
    void HudKey(string key,string description,float y)
    {
        HudBox(key,.025f,y,.052f,.052f,key,23);
        var t=Label(root,description,new Vector2(.09f,y),new Vector2(.29f,y+.052f),25,bone);
        t.alignment=TextAnchor.MiddleLeft;
    }
    void BuildGameplayHud()
    {
        Color gold=new Color32(174,145,91,255);
        Color panel=new Color32(20,26,22,225);
        Panel("Vitals",new Vector2(.025f,.035f),new Vector2(.27f,.18f),panel);
        Label(root,T("VIDA","HEALTH")+"   "+hp+"/100",new Vector2(.04f,.115f),new Vector2(.255f,.165f),28,bone).alignment=TextAnchor.MiddleLeft;
        Panel("Health track",new Vector2(.04f,.085f),new Vector2(.255f,.108f),new Color32(62,43,39,255));
        healthFill=Panel("Health fill",new Vector2(.04f,.085f),new Vector2(.04f+.215f*shownHealth,.108f),new Color32(163,65,58,255));
        Label(root,T("ESC  Pausa   |   TAB  Mochila","ESC  Pause   |   TAB  Backpack"),new Vector2(.04f,.04f),new Vector2(.255f,.08f),19,bone);
        for(int i=0;i<3;i++)
        {
            float x=.36f+i*.095f;
            var slot=HudBox("Quick slot "+(i+1),x,.035f,.085f,.105f,ItemName(slots[i])+" x"+Quantity(slots[i]),22,i==quickSlot);
            Label(slot,(i+1).ToString(),new Vector2(.02f,.02f),new Vector2(.25f,.30f),20,gold);
        }
        Panel("Controls",new Vector2(.72f,.035f),new Vector2(.975f,.12f),panel);
        Label(root,T("E Interactuar  |  F Usar  |  Q Soltar","E Interact  |  F Use  |  Q Drop"),new Vector2(.725f,.04f),new Vector2(.97f,.115f),21,bone);
        if(Exploring)
        {
            Panel("Objective strip",new Vector2(.20f,.91f),new Vector2(.80f,.98f),panel);
            Panel("Objective accent",new Vector2(.20f,.91f),new Vector2(.80f,.913f),gold);
            Panel("Survival strip",new Vector2(.64f,.69f),new Vector2(.975f,.89f),panel);
            Panel("Sanity track",new Vector2(.66f,.75f),new Vector2(.95f,.758f),brown);
            sanityFill=Panel("Sanity fill",new Vector2(.66f,.75f),new Vector2(.66f+.29f*shownSanity,.758f),gold);
        }
    }
    int videoPreset=>Mathf.Clamp(PlayerPrefs.GetInt("QS.RenderQuality",2),0,2);
    int fpsIndex=>Mathf.Clamp(PlayerPrefs.GetInt("QS.FPS",1),0,3);
    int shadowIndex=>Mathf.Clamp(PlayerPrefs.GetInt("QS.Shadows",1),0,2);
    readonly int[] fpsOptions={30,60,120,-1};
    void ApplyVideoSettings()
    {
        QualitySettings.vSyncCount=0;
        Application.targetFrameRate=fpsOptions[fpsIndex];
        var urp=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
        if(urp!=null){urp.renderScale=new[]{.65f,.8f,1f}[videoPreset];urp.shadowDistance=new[]{0f,25f,50f}[shadowIndex];}
    }
    void VideoOption(string key,int value){PlayerPrefs.SetInt(key,value);PlayerPrefs.Save();ApplyVideoSettings();Refresh();}
    void CycleResolution()
    {
        int[] widths={1280,1600,1920,2560},heights={720,900,1080,1440};
        int index=PlayerPrefs.GetInt("QS.Resolution",2);
        index=(Mathf.Clamp(index,0,3)+1)%4;
        PlayerPrefs.SetInt("QS.Resolution",index);PlayerPrefs.Save();
        Screen.SetResolution(widths[index],heights[index],Screen.fullScreenMode);
        Refresh();
    }
    void BuildSettings()
    {
        Color gold=new Color32(174,145,91,255),panel=new Color32(35,42,32,255);
        Panel("Settings background",Vector2.zero,Vector2.one,new Color32(22,23,21,255));
        Label(root,T("A J U S T E S","S E T T I N G S"),new Vector2(.06f,.86f),new Vector2(.94f,.96f),48,bone).alignment=TextAnchor.MiddleLeft;
        Label(root,T("CONFIGURACIÓN DEL JUEGO","GAME CONFIGURATION"),new Vector2(.06f,.80f),new Vector2(.94f,.86f),23,gold).alignment=TextAnchor.MiddleLeft;
        Panel("Rule",new Vector2(.06f,.79f),new Vector2(.94f,.794f),gold);
        Label(root,T("GRÁFICOS Y PANTALLA","GRAPHICS AND DISPLAY"),new Vector2(.06f,.72f),new Vector2(.49f,.78f),26,gold);
        Label(root,T("AUDIO Y JUGABILIDAD","AUDIO AND GAMEPLAY"),new Vector2(.52f,.72f),new Vector2(.94f,.78f),26,gold);
        string[] resolutions={"1280 x 720","1600 x 900","1920 x 1080","2560 x 1440"};
        string resolution=PlayerPrefs.HasKey("QS.Resolution")?resolutions[Mathf.Clamp(PlayerPrefs.GetInt("QS.Resolution"),0,3)]:Screen.width+" x "+Screen.height;
        string[] qualities={T("Baja","Low"),T("Media","Medium"),T("Alta","High")};
        string[] shadows={T("Desactivadas","Off"),T("Medias","Medium"),T("Altas","High")};
        string[] names={T("Resolución: ","Resolution: ")+resolution,T("Pantalla: ","Display: ")+(Screen.fullScreen?T("Completa","Fullscreen"):T("Ventana","Window")),T("Calidad de render: ","Render quality: ")+qualities[videoPreset],T("Sombras: ","Shadows: ")+shadows[shadowIndex],T("Límite FPS: ","FPS limit: ")+(fpsIndex==3?T("Sin límite","Unlimited"):fpsOptions[fpsIndex].ToString()),T("Volumen general: ","Master volume: ")+Mathf.RoundToInt(AudioListener.volume*100)+"%",T("Idioma: Español","Language: English"),T("Dificultad: ","Difficulty: ")+(hard?T("Alta","Hard"):T("Normal","Normal"))+(settingsReturn==ScreenId.Main?"":T(" (bloqueada)"," (locked)"))};
        Action[] callbacks={CycleResolution,()=>{Screen.fullScreen=!Screen.fullScreen;Refresh();},()=>VideoOption("QS.RenderQuality",(videoPreset+1)%3),()=>VideoOption("QS.Shadows",(shadowIndex+1)%3),()=>VideoOption("QS.FPS",(fpsIndex+1)%4),ChangeVolume,ToggleLanguage,()=>{if(settingsReturn==ScreenId.Main)hard=!hard;Refresh();}};
        for(int i=0;i<names.Length;i++){
            float x=i<5?.06f:.52f,y=.64f-(i<5?i:i-5)*.085f;
            var row=Panel("Setting",new Vector2(x,y),new Vector2(x+.42f,y+.073f),panel);
            var t=Label(row,names[i],new Vector2(.04f,0),new Vector2(.97f,1),27,bone);t.alignment=TextAnchor.MiddleLeft;
            choices.Add(t);actions.Add(callbacks[i]);
        }
        Panel("Controls",new Vector2(.52f,.17f),new Vector2(.94f,.43f),panel);
        Label(root,T("CONTROLES","CONTROLS"),new Vector2(.53f,.37f),new Vector2(.93f,.42f),24,gold);
        Label(root,T("WASD  Mover  |  SHIFT  Correr\nCTRL  Sigilo  |  E  Interactuar\nTAB  Mochila  |  F  Usar  |  Q  Soltar\nJ  Misiones  |  G  Compañeros  |  P  Habilidades","WASD  Move  |  SHIFT  Sprint\nCTRL  Stealth  |  E  Interact\nTAB  Backpack  |  F  Use  |  Q  Drop\nJ  Quests  |  G  Party  |  P  Skills"),new Vector2(.53f,.18f),new Vector2(.93f,.37f),22,bone);
        var back=Panel("Back",new Vector2(.06f,.12f),new Vector2(.48f,.19f),panel);
        choices.Add(Label(back,T("Volver","Back"),Vector2.zero,Vector2.one,27,bone));actions.Add(()=>Show(settingsReturn));
        Label(root,T("W/S o flechas: seleccionar  |  ENTER: cambiar  |  ESC: volver","W/S or arrows: select  |  ENTER: change  |  ESC: back"),new Vector2(.06f,.03f),new Vector2(.94f,.09f),22,bone);
        Highlight();
    }
    void OpenSettings(ScreenId from){settingsReturn=from;Show(ScreenId.Settings);}
    int notebookPage;
    void BuildNotebook()
    {
        Color gold=new Color32(174,145,91,255),paper=new Color32(211,193,155,255),ink=new Color32(63,48,34,255),panel=new Color32(35,42,32,255);
        Panel("Notebook background",Vector2.zero,Vector2.one,new Color32(22,23,21,255));
        Label(root,T("L I B R E T A","N O T E B O O K"),new Vector2(.06f,.86f),new Vector2(.94f,.96f),48,bone).alignment=TextAnchor.MiddleLeft;
        Label(root,T("REGISTRO DE INVESTIGACIÓN","INVESTIGATION RECORD"),new Vector2(.06f,.80f),new Vector2(.94f,.86f),23,gold).alignment=TextAnchor.MiddleLeft;
        Panel("Rule",new Vector2(.06f,.79f),new Vector2(.94f,.794f),gold);
        string[] tabs={T("Notas encontradas","Collected notes"),T("Los cinco soles","The five suns"),T("Bestiario","Bestiary"),T("Mecanismos","Mechanisms"),T("Acontecimientos","Events"),T("Registro de misiones","Quest journal"),T("Volver a mochila","Back to backpack")};
        for(int i=0;i<tabs.Length;i++){
            int id=i;float y=.69f-i*.083f;
            var p=Panel("Notebook tab",new Vector2(.06f,y),new Vector2(.30f,y+.073f),panel);
            var t=Label(p,(i==notebookPage?">  ":"")+tabs[i],new Vector2(.05f,0),new Vector2(.98f,1),25,bone);
            t.alignment=TextAnchor.MiddleLeft;choices.Add(t);
            actions.Add(()=>{if(id==5)Show(ScreenId.Quests);else if(id==6)Show(ScreenId.Inventory);else{notebookPage=id;Refresh();}});
        }
        Panel("Book cover",new Vector2(.325f,.12f),new Vector2(.95f,.765f),new Color32(87,62,38,255));
        Panel("Left page",new Vector2(.34f,.14f),new Vector2(.635f,.745f),paper);
        Panel("Right page",new Vector2(.64f,.14f),new Vector2(.935f,.745f),paper);
        Panel("Binding",new Vector2(.633f,.14f),new Vector2(.642f,.745f),new Color32(151,123,83,255));
        string left="",right="";
        string unknown=T("Sin registros todavía. Sigue explorando.","No records yet. Keep exploring.");
        if(notebookPage==0){
            string[] lines=NotebookText().Split('\n');
            int half=(lines.Length+1)/2;
            for(int i=0;i<lines.Length;i++){if(i<half)left+=lines[i]+"\n\n";else right+=lines[i]+"\n\n";}
        }else if(notebookPage==1){
            left=forestAltar?T("El altar presenta un sol quebrado. Su origen sigue siendo desconocido.","The altar bears a broken sun. Its origin remains unknown."):unknown;
            right=villageDocument||tabletSolved?T("Cuatro soles desaparecieron. Habitamos el quinto mundo.","Four suns vanished. We inhabit the fifth world.")+(tabletSolved?T("\n\nLa piedra confirma el vínculo con el Quinto Sol.","\n\nThe stone confirms the link to the Fifth Sun."):""):unknown;
        }else if(notebookPage==2){
            left=chapter>=2?T("EL DESOLLADO\n\nCriatura de aspecto humanoide con máscara ritual. Evita acercarte sin preparación.","THE FLAYED\n\nHumanoid creature with a ritual mask. Avoid approaching unprepared."):unknown;
            if(chapter>=3)left+=T("\n\nEL ERRANTE\n","\n\nTHE WANDERER\n")+(erranteDefeated?T("Derrotado.","Defeated."):T("Presencia en el bosque.","Presence in the forest."));
            right=chapter>=4?T("EL VIGÍA\n\nPresencia en el pueblo.","THE WATCHER\n\nPresence in the village.")+(guardianDefeated?T("\n\nEL GUARDIÁN\nDerrotado.","\n\nTHE GUARDIAN\nDefeated."):""):unknown;
            if(chapter>=5)right+="\n\n"+ExpansionEnemy()+"\n"+(ExpansionCleared?T("Derrotado.","Defeated."):T("Amenaza de la zona actual.","Threat in the current zone."));
        }else if(notebookPage==3){
            left=churchOpened?T("PIEDRA DE LOS SOLES\n\n","STONE OF THE SUNS\n\n")+(tabletSolved?T("Resuelta.","Solved."):T("Investiga el documento del pueblo.","Investigate the village document.")):unknown;
            right=chapter>=5?ExpansionTitle()+"\n\n"+(ExpansionPuzzleDone?T("Mecanismo resuelto.","Mechanism solved."):T("Examina el mecanismo del refugio para encontrar su inscripción.","Examine the shelter mechanism to find its inscription.")):unknown;
        }else{
            left=chapter>=2?T("Sobreviví al accidente de la combi.","I survived the van crash."):unknown;
            if(metMateo)left+=T("\n\nEncontré a Mateo.","\n\nI found Mateo.");
            if(forestAltar)left+=T("\n\nInvestigué el altar del bosque.","\n\nI investigated the forest altar.");
            if(guardianDefeated)left+=T("\n\nEl guardián cayó.","\n\nThe guardian fell.");
            for(int i=0;i<4;i++)if((allyMask&(1<<i))!=0)right+=AllyName(i)+T(" se unió al grupo.\n"," joined the group.\n");
            if(right=="")right=unknown;
        }
        if(right=="")right=unknown;
        Label(root,tabs[notebookPage],new Vector2(.355f,.66f),new Vector2(.62f,.735f),28,ink);
        Label(root,T("Continuación","Continued"),new Vector2(.655f,.66f),new Vector2(.92f,.735f),26,ink);
        Panel("Ink rule",new Vector2(.36f,.65f),new Vector2(.615f,.653f),ink);
        Panel("Ink rule",new Vector2(.66f,.65f),new Vector2(.915f,.653f),ink);
        Label(root,left,new Vector2(.36f,.19f),new Vector2(.615f,.64f),24,ink).alignment=TextAnchor.UpperLeft;
        Label(root,right,new Vector2(.66f,.19f),new Vector2(.915f,.64f),24,ink).alignment=TextAnchor.UpperLeft;
        Label(root,(notebookPage*2+1).ToString("00"),new Vector2(.36f,.145f),new Vector2(.615f,.18f),20,ink);
        Label(root,(notebookPage*2+2).ToString("00"),new Vector2(.66f,.145f),new Vector2(.915f,.18f),20,ink);
        Label(root,T("W/S o flechas: elegir  |  ENTER: abrir  |  ESC: cerrar","W/S or arrows: select  |  ENTER: open  |  ESC: close"),new Vector2(.06f,.03f),new Vector2(.94f,.09f),22,bone);
        Highlight();
    }
    string NotebookText(){string notes=T("No recuerdo mi nombre.","I cannot remember my name.");if(chapter>=2)notes+="\n"+T("El temblor no fue natural.","The quake was not natural.");if(chapter>=4)notes+="\n"+T("Un símbolo antiguo está relacionado con el desastre.","An ancient symbol is linked to the disaster.");if(forestNote)notes+="\n"+T("Nota de la cabaña: No sigas las voces entre los árboles.","Cabin note: Do not follow the voices among the trees.");if(forestAltar)notes+="\n"+T("El altar tiene una marca semejante a un sol quebrado.","The altar bears a mark resembling a broken sun.");if(metMateo)notes+="\n"+T("Mateo vio figuras cerca del altar.","Mateo saw figures near the altar.");if(helpedMateo)notes+="\n"+T("Mateo advierte: no respondas a las voces.","Mateo warns: do not answer the voices.");if(churchOpened)notes+="\n"+T("En la iglesia hay señales del mismo símbolo del bosque.","The church bears signs of the same forest symbol.");if(villageDocument)notes+="\n"+T("Documento: cuatro soles desaparecieron; vivimos bajo el quinto.","Document: four suns vanished; we live under the fifth.");if(tabletSolved)notes+="\n"+T("La piedra confirma el vínculo con el Quinto Sol.","The stone confirms the link to the Fifth Sun.");return notes;}
    void AdvanceStory(){if(chapter>=5&&(!ExpansionCleared||!ExpansionPuzzleDone)){Show(ScreenId.Hud);return;}if(chapter==8){Show(ScreenId.Ending);return;}if((chapter==3&&!forestAltar)||(chapter==4&&(!churchOpened||!tabletSolved||!guardianDefeated))){Show(ScreenId.Hud);return;}chapter++;GainXP(chapter==2?40:20);if(chapter==2&&CountItems()<12){medicine++;}Show(ScreenId.Hud);if(!hard)Save();}
    void BuildVictory(){Panel("Victory background",Vector2.zero,Vector2.one,new Color32(22,23,21,255));Label(root,T("V I C T O R I A","V I C T O R Y"),new Vector2(.15f,.75f),new Vector2(.85f,.9f),56,bone);Label(root,victoryEnemy,new Vector2(.15f,.63f),new Vector2(.85f,.74f),32,bone);Label(root,"+"+victoryXP+" XP",new Vector2(.2f,.46f),new Vector2(.8f,.62f),48,moss);Label(root,victoryMedicine>0?T("Botiquín +","Medkit +")+victoryMedicine:T("Explora y revisa el cadáver si está disponible.","Explore and search the corpse if available."),new Vector2(.15f,.34f),new Vector2(.85f,.45f),26,bone);var p=Panel("Continue",new Vector2(.32f,.18f),new Vector2(.68f,.28f),dark);choices.Add(Label(p,T("Continuar · ENTER","Continue · ENTER"),Vector2.zero,Vector2.one,28,bone));actions.Add(()=>Show(ScreenId.Hud));Highlight();}
    void FinishBattleUI(bool victory,int oldXP,int oldMedicine){victoryXP=xp-oldXP;victoryMedicine=medicine-oldMedicine;Show(victory?ScreenId.Victory:ScreenId.Hud);}
    void EndEncounter(bool victory){int oldXP=xp,oldMedicine=medicine;victoryEnemy=EnemyName;for(int i=0;i<4;i++)if(AllyAlive(i))ChangeTrust(i,victory?5:-10);bool groupVictory=groupFight&&victory;groupFight=false;companionHP=0;targetIndex=0;if(groupVictory)GainXP(25);ClearStatus();if(guardianFight){road.FinishGuardian();guardianFight=false;if(victory&&!guardianDefeated){guardianDefeated=true;GainXP(150);ChangeSanity(20);}FinishBattleUI(victory,oldXP,oldMedicine);return;}bool roadFight=road!=null&&road.ActiveEncounter;if(road!=null){road.SetCombatView(false);road.ResolveEncounter(victory);}if(victory){if(roadFight&&chapter>=5&&!ExpansionCleared){expansionWins|=1<<chapter;GainXP(50);}if(roadFight&&chapter==3)erranteDefeated=true;GainXP(20);if(!roadFight&&CountItems()<12)medicine++;}if(storyEncounter){if(victory){chapter=4;GainXP(40);}storyEncounter=false;}FinishBattleUI(victory,oldXP,oldMedicine);}
    void NewGame(){
#if UNITY_EDITOR
        developerSession=false;developerEnding=null;developerPanel=false;
#endif
        groupFight=false;companionHP=0;targetIndex=0;ClearStatus();expansionWins=expansionPuzzles=0;personalMask=0;decisions=new int[5];campRestMask=campTalkMask=0;allyGear=new int[4];allySupplies=new int[8];allyWeaponType=new[]{0,1,2,3};allyWear=(int[])allyWearMax.Clone();departedMask=0;allyTrust=new[]{60,60,60,60};allyMask=0;allyHealth=new int[4];hunger=thirst=stamina=100;exhausted=false;deprivationTimer=0;armorMask=0;pipeWear=30;macheteWear=45;inventoryCursor=0;bag.Clear();slots=new[]{1,-1,-1};weapon=-1;torchOn=false;quickSlot=0;prologueStep=0;chapter=0;xp=0;skills=0;battery=100;sanity=100;rested=false;guardianFight=guardianDefeated=false;drawerSearched=villageDocument=tabletSolved=false;villageKeyFound=churchOpened=false;erranteDefeated=reportReward=false;metMateo=helpedMateo=tradedMateo=false;forestNote=forestAltar=false;storyEncounter=false;hp=100;medicine=hard?1:2;equipped=false;hasCheckpoint=false;PlayerPrefs.DeleteKey(SaveKey);PlayerPrefs.Save();Show(ScreenId.Story);}
    void Save(){
#if UNITY_EDITOR
        if(developerSession)return;
#endif
        if(hard||hp<=0)return;savedBag=bag.ToArray();savedSlots=(int[])slots.Clone();savedHunger=hunger;savedThirst=thirst;savedStamina=stamina;savedAllyGear=(int[])allyGear.Clone();savedAllySupplies=(int[])allySupplies.Clone();savedAllyWeaponType=(int[])allyWeaponType.Clone();savedAllyWear=(int[])allyWear.Clone();savedExpansionWins=expansionWins;savedExpansionPuzzles=expansionPuzzles;savedPersonalMask=personalMask;savedDecisions=(int[])decisions.Clone();savedCampRestMask=campRestMask;savedCampTalkMask=campTalkMask;savedDepartedMask=departedMask;savedAllyTrust=(int[])allyTrust.Clone();savedAllyMask=allyMask;savedAllyHealth=(int[])allyHealth.Clone();savedWeapon=weapon;savedArmor=armorMask;savedPipe=pipeWear;savedMachete=macheteWear;savedSkills=skills;savedBattery=battery;savedSanity=sanity;savedRested=rested;savedDrawer=drawerSearched;savedDocument=villageDocument;savedTablet=tabletSolved;savedGuardian=guardianDefeated;savedVillageKey=villageKeyFound;savedChurchOpened=churchOpened;savedErranteDefeated=erranteDefeated;savedReportReward=reportReward;savedMetMateo=metMateo;savedHelpedMateo=helpedMateo;savedTradedMateo=tradedMateo;savedForestNote=forestNote;savedForestAltar=forestAltar;savedHp=hp;savedMedicine=medicine;savedEquipped=equipped;savedHard=hard;savedChapter=chapter;savedXp=xp;hasCheckpoint=true;PlayerPrefs.SetString(SaveKey,JsonUtility.ToJson(new Checkpoint{bag=savedBag,slots=savedSlots,weapon=weapon,allyMask=allyMask,allyHealth=allyHealth,allyTrust=allyTrust,allyWear=allyWear,allyGear=allyGear,allySupplies=allySupplies,allyWeaponType=allyWeaponType,departedMask=departedMask,expansionWins=expansionWins,expansionPuzzles=expansionPuzzles,personalMask=personalMask,decisions=decisions,campRestMask=campRestMask,campTalkMask=campTalkMask,survivalVersion=1,hunger=hunger,thirst=thirst,stamina=stamina,gearVersion=1,armorMask=armorMask,pipeWear=pipeWear,macheteWear=macheteWear,skills=skills,batteryVersion=1,battery=battery,sanityVersion=1,sanity=sanity,rested=rested,drawerSearched=drawerSearched,villageDocument=villageDocument,tabletSolved=tabletSolved,guardianDefeated=guardianDefeated,villageKeyFound=villageKeyFound,churchOpened=churchOpened,erranteDefeated=erranteDefeated,reportReward=reportReward,metMateo=metMateo,helpedMateo=helpedMateo,tradedMateo=tradedMateo,forestNote=forestNote,forestAltar=forestAltar,hp=hp,medicine=medicine,equipped=equipped,hard=hard,chapter=chapter,xp=xp}));PlayerPrefs.Save();}
    void Restore(){
#if UNITY_EDITOR
        developerSession=false;developerEnding=null;developerPanel=false;
#endif
        groupFight=false;companionHP=0;targetIndex=0;ClearStatus();if(road!=null){road.gameObject.SetActive(false);Destroy(road.gameObject);road=null;}bag=new List<int>(savedBag);slots=(int[])savedSlots.Clone();hunger=savedHunger;thirst=savedThirst;stamina=savedStamina;exhausted=false;deprivationTimer=0;allyGear=(int[])savedAllyGear.Clone();allySupplies=(int[])savedAllySupplies.Clone();allyWeaponType=(int[])savedAllyWeaponType.Clone();allyWear=(int[])savedAllyWear.Clone();expansionWins=savedExpansionWins;expansionPuzzles=savedExpansionPuzzles;personalMask=savedPersonalMask;decisions=(int[])savedDecisions.Clone();campRestMask=savedCampRestMask;campTalkMask=savedCampTalkMask;departedMask=savedDepartedMask;allyTrust=(int[])savedAllyTrust.Clone();allyMask=savedAllyMask;allyHealth=(int[])savedAllyHealth.Clone();weapon=savedWeapon;armorMask=savedArmor;pipeWear=savedPipe;macheteWear=savedMachete;torchOn=false;chapter=savedChapter;xp=savedXp;skills=savedSkills;battery=savedBattery;sanity=savedSanity;rested=savedRested;drawerSearched=savedDrawer;villageDocument=savedDocument;tabletSolved=savedTablet;guardianDefeated=savedGuardian;guardianFight=false;villageKeyFound=savedVillageKey;churchOpened=savedChurchOpened;erranteDefeated=savedErranteDefeated;reportReward=savedReportReward;metMateo=savedMetMateo;helpedMateo=savedHelpedMateo;tradedMateo=savedTradedMateo;forestNote=savedForestNote;forestAltar=savedForestAltar;storyEncounter=false;hard=savedHard;hp=savedHp;medicine=savedMedicine;equipped=savedEquipped;prologueStep=0;Show(chapter<2?ScreenId.Story:ScreenId.Hud);}
    readonly RectTransform[] combatFills=new RectTransform[7];
    readonly float[] combatShown=new float[7],combatGoal=new float[7];
    float combatIntro,criticalUntil; Image combatFlash;
    int victoryXP,victoryMedicine;string victoryEnemy;
    void CombatBar(Vector2 min,Vector2 max,float fraction,Color fill,string label,int id=-1)
    {
        var bar=Panel("Health bar",min,max,brown);
        if(id<0||id>=combatFills.Length){fraction=Mathf.Clamp01(fraction);IconShape(bar,new Vector2(fraction*.5f,.5f),new Vector2(fraction,1),0,fill);}
        else{
        combatGoal[id]=Mathf.Clamp01(fraction);
        combatFills[id]=Panel("Animated fill",Vector2.zero,new Vector2(combatShown[id],1),fill);combatFills[id].SetParent(bar,false);combatFills[id].offsetMin=Vector2.zero;combatFills[id].offsetMax=Vector2.zero;
        }
        Label(bar,label,Vector2.zero,Vector2.one,23,bone);
    }
    void BuildCombatView()
    {
        Color gold=new Color32(174,145,91,255), night=new Color32(19,24,20,245), red=new Color32(145,52,42,255);
        float left=groupFight?.08f:.28f,right=groupFight?.48f:.72f;
        Panel("Enemy header",new Vector2(left,.865f),new Vector2(right,.99f),night);
        Panel("Enemy target rule",new Vector2(left,.865f),new Vector2(right,.869f),!groupFight||targetIndex==0?gold:moss);
        Label(root,(groupFight&&targetIndex==0?"> ":"")+EnemyName,new Vector2(left,.93f),new Vector2(right,.99f),34,bone);
        CombatBar(new Vector2(left+.025f,.88f),new Vector2(right-.025f,.92f),enemy/(float)EnemyMax,red,enemy+" / "+EnemyMax+" HP",0);
        if(groupFight){
            Panel("Secondary enemy",new Vector2(.52f,.865f),new Vector2(.92f,.99f),night);
            Panel("Secondary target rule",new Vector2(.52f,.865f),new Vector2(.92f,.869f),targetIndex==1?gold:moss);
            Label(root,(targetIndex==1?"> ":"")+T("EL ACECHADOR","THE STALKER"),new Vector2(.52f,.93f),new Vector2(.92f,.99f),34,bone);
            CombatBar(new Vector2(.545f,.88f),new Vector2(.895f,.92f),companionHP/35f,red,companionHP+" / 35 HP",1);
            Label(root,T("TAB: cambiar objetivo","TAB: switch target"),new Vector2(.25f,.81f),new Vector2(.75f,.86f),24,gold);
        }
        if(chapter==8||guardianFight){
            bool heavy=chapter==8?FinalHeavy:GuardianHeavy;
            Panel("Boss phase",new Vector2(.22f,.795f),new Vector2(.78f,.855f),night);
            Label(root,chapter==8?T("FASE ","PHASE ")+FinalPhase+(heavy?T(" | ATAQUE DEVASTADOR INMINENTE"," | DEVASTATING ATTACK INCOMING"):""):(enemy<=60?T("FASE II","PHASE II"):T("FASE I","PHASE I"))+(heavy?T(" | GOLPE SOLAR INMINENTE"," | SOLAR STRIKE INCOMING"):""),new Vector2(.22f,.795f),new Vector2(.78f,.855f),25,heavy?new Color32(240,125,95,255):gold);
        }
        if(SpecialAttack&&!groupFight)Label(root,T("INMINENTE: ","INCOMING: ")+SpecialName,new Vector2(.22f,.795f),new Vector2(.78f,.855f),25,new Color32(240,125,95,255));
        if(SpecialAttack&&groupFight)Label(root,SpecialName,new Vector2(.25f,.755f),new Vector2(.75f,.81f),24,gold);
        for(int i=0;i<4;i++){
            if((allyMask&(1<<i))==0)continue;
            float x=.04f+i*.23f;bool alive=AllyAlive(i);
            Panel("Companion status",new Vector2(x,.355f),new Vector2(x+.22f,.445f),night);
            Label(root,AllyName(i)+(!alive?((departedMask&(1<<i))!=0?T(" | AUSENTE"," | LEFT"):T(" | CAÍDO"," | DOWN")):""),new Vector2(x+.06f,.402f),new Vector2(x+.22f,.445f),23,alive?bone:gold);
            CombatBar(new Vector2(x+.065f,.365f),new Vector2(x+.208f,.398f),alive?allyHealth[i]/(float)allyMax[i]:0,moss,alive?allyHealth[i]+" / "+allyMax[i]:"—",i+2);
            var portrait=Panel("Combat portrait",new Vector2(x+.005f,.36f),new Vector2(x+.06f,.44f),night);CharacterPortrait(portrait,AllyName(i),32);
        }
        Panel("Combat command panel",new Vector2(.035f,.025f),new Vector2(.965f,.34f),night);
        Panel("Command rule",new Vector2(.035f,.337f),new Vector2(.965f,.34f),gold);
        Label(root,T("ACCIONES  |  A/D o flechas · ENTER","ACTIONS  |  A/D or arrows · ENTER"),new Vector2(.055f,.285f),new Vector2(.945f,.33f),23,gold);
        string[] names={T("Atacar","Attack"),T("Cubrirse","Defend"),T("Botiquín","Medkit")+" x"+medicine,T("Venda","Bandage")+" x"+Quantity(0),T("Huir","Flee")};
        string[] symbols={"[ / ]","[ O ]","[ + ]","[ = ]","[ > ]"};
        int[] ids={0,1,2,4,3};
        for(int i=0;i<5;i++){int action=ids[i];float x=.055f+i*.18f;var panel=Panel("Combat action",new Vector2(x,.195f),new Vector2(x+.17f,.28f),night);choices.Add(Label(panel,symbols[i]+"  "+names[i],Vector2.zero,Vector2.one,25,bone));actions.Add(()=>Turn(action));}
        Label(root,T("VIDA","HEALTH"),new Vector2(.055f,.155f),new Vector2(.39f,.19f),22,gold).alignment=TextAnchor.MiddleLeft;
        CombatBar(new Vector2(.055f,.115f),new Vector2(.39f,.155f),hp/100f,red,hp+" / 100 HP",6);
        Label(root,T("Cordura: ","Sanity: ")+Mathf.CeilToInt(sanity)+"% | "+SanityState(),new Vector2(.41f,.15f),new Vector2(.945f,.19f),23,gold);
        Label(root,StatusText(),new Vector2(.41f,.105f),new Vector2(.945f,.15f),23,bleeding>0||infection>0||stun>0||fear>0?new Color32(240,155,100,255):bone);
        Panel("Log rule",new Vector2(.055f,.10f),new Vector2(.945f,.102f),moss);
        Label(root,message,new Vector2(.06f,.035f),new Vector2(.94f,.098f),24,bone);
        Highlight();
    }
    int bleeding, infection, stun, fear;
    int Luck=>Mathf.Clamp(BaseLuck+(hp-50)/2-(fear>0?15:0),10,80);
    float HitChance=>Mathf.Clamp(  .75f+Luck*.002f+(Armor(9)?.05f:0)+(Skill(0)?.08f:0)-(hunger<25?.08f:0)-(thirst<25?.08f:0)-(fear>0?.20f:0)-(sanity<=25?.20f:sanity<=50?.10f:0),.25f,.95f);
    float CritChance=>.05f+Luck*.002f+(Skill(4)?.05f:0);
    string StatusText()=>T("Suerte: ","Luck: ")+Luck+" | "+(bleeding>0?T("Sangrado ","Bleeding ")+bleeding+"  ":"")+(infection>0?T("Infección ","Infection ")+infection+"  ":"")+(stun>0?T("Aturdido  ","Stunned  "):"")+(fear>0?T("Miedo ","Fear ")+fear:"");
    void ClearStatus(){bleeding=infection=stun=fear=0;}
    public void BeginCombat(){enemyRound=0;finalTurn=0;allyCooldown=new int[4];allyStagger=false;groupFight=!guardianFight&&chapter==4&&road!=null&&road.ActiveEncounter;companionHP=groupFight?35:0;targetIndex=0;ChangeSanity(hard?-12:-8);enemy=EnemyMax;combatShown[0]=combatShown[1]=1;for(int i=0;i<4;i++)combatShown[i+2]=AllyAlive(i)?allyHealth[i]/(float)allyMax[i]:0;combatShown[6]=hp/100f;combatIntro=Time.unscaledTime+.55f;criticalUntil=0;ClearStatus();message=T("Una criatura aparece.","A creature appears.");Show(ScreenId.Combat);}
    public void SetHealth(int value){hp=Mathf.Clamp(value,0,100);Show(hp==0?ScreenId.Death:screen);}
    bool turnBusy;
    void Turn(int action){if(!turnBusy&&Time.unscaledTime>=combatIntro)StartCoroutine(AnimateTurn(action));}
    IEnumerator FloatDamage(string value,bool critical,bool playerHit)
    {
        var t=Label(root,value,new Vector2(.40f,.52f),new Vector2(.60f,.64f),critical?58:42,playerHit?new Color32(220,80,65,255):critical?new Color32(255,193,83,255):new Color32(235,225,200,255));
        if(critical)criticalUntil=Time.unscaledTime+.18f;
        t.raycastTarget=false;var rt=t.rectTransform;float elapsed=0;
        while(elapsed<.55f&&t!=null){elapsed+=Time.unscaledDeltaTime;rt.anchoredPosition=Vector2.up*elapsed*90;var color=t.color;color.a=1-Mathf.Clamp01(elapsed/.55f);t.color=color;yield return null;}
        if(t!=null)Destroy(t.gameObject);
    }
    IEnumerator AnimateTurn(int action)
    {
        turnBusy=true;
        try{
        if(stun==0&&action==2&&medicine==0){message=T("No quedan medicamentos.","No medicine left.");Show(ScreenId.Combat);yield break;}
        if(stun==0&&action==4&&Quantity(0)==0){message=T("No quedan vendas.","No bandages left.");Show(ScreenId.Combat);yield break;}
        int damage=Mathf.Max(1,(guardianFight?(enemy<=60? (hard?30:22):(hard?23:17))+(GuardianHeavy?10:0):(hard?24:16))-(Resistance-5)-(Armor(8)?3:0));
        int ongoing=(bleeding>0?4:0)+(infection>0?3:0);
        if(bleeding>0)bleeding--;if(infection>0)infection--;
        hp=Mathf.Max(0,hp-ongoing);
        if(hp==0){if(road!=null)road.PlayerAction("Death");yield return new WaitForSecondsRealtime(1f);Show(ScreenId.Death);yield break;}
        bool guarded=stun==0&&action==1;
        if(stun>0){stun--;message=T("Estás aturdido. Pierdes el turno.","Stunned. You lose your turn.");}
        else if(action==0){
            if(road!=null)road.PlayerAction("Attack");yield return new WaitForSecondsRealtime(.35f);
            if(UnityEngine.Random.value<HitChance){
                int hit=(Armed?(weapon==3?35:25):15)+(Strength-10);if(guardianFight&&Armed&&weapon==3)hit=Mathf.Max(1,hit*4/5);if(guardianFight&&Armed&&weapon==2)hit+=4;
                bool critical=UnityEngine.Random.value<CritChance;
                if(critical)hit=Mathf.RoundToInt(hit*1.5f);if(guardianFight&&guardianTurn%3==0)hit=Mathf.Max(1,hit*2/3);
                if(groupFight&&targetIndex==1){companionHP=Mathf.Max(0,companionHP-hit);if(companionHP==0)targetIndex=0;}else{enemy=Mathf.Max(0,enemy-hit);if(enemy==0&&companionHP>0)targetIndex=1;}if(road!=null)road.CombatImpact(critical);
                message=(critical?T("¡Crítico! ","Critical! "):T("Impacto: ","Hit: "))+hit;
                WearWeapon();Show(ScreenId.Combat);yield return StartCoroutine(FloatDamage((critical?T("CRÍTICO ","CRITICAL "):"")+"-"+hit,critical,false));
                if(enemy==0&&companionHP==0){if(road!=null)road.CombatDeath();yield return new WaitForSecondsRealtime(.75f);EndEncounter(true);yield break;}
            }else {message=T("Fallas el ataque.","You miss.");WearWeapon();}
        }
        else if(action==1){if(road!=null)road.PlayerAction("Guard");damage=Mathf.Max(1,damage/3-(Skill(1)?2:0));message=T("Te cubres.","You defend.");}
        else if(action==2){if(road!=null)road.PlayerAction("Heal");yield return new WaitForSecondsRealtime(.65f);medicine--;hp=Mathf.Min(100,hp+25+(Skill(2)?5:0));infection=0;message=T("Usas botiquín. Infección eliminada.","Medkit used. Infection cleared.");}
        else if(action==4){if(road!=null)road.PlayerAction("Heal");yield return new WaitForSecondsRealtime(.65f);bag.Remove(0);hp=Mathf.Min(100,hp+15+(Skill(2)?5:0));bleeding=0;message=T("Usas venda. Sangrado detenido.","Bandage used. Bleeding stopped.");}
        else if(action==3){if(guardianFight||chapter==8){message=T("El guardián bloquea la salida.","The guardian blocks the exit.");Show(ScreenId.Combat);yield break;}if(UnityEngine.Random.value<Mathf.Clamp(.35f+Luck*.003f+(Agility-10)*.01f+(Skill(3)?.10f:0)+(Armor(10)?.08f:0),.25f,.80f)){EndEncounter(false);yield break;}message=T("No consigues huir.","You fail to escape.");}
        yield return StartCoroutine(AllyTurns());if(enemy==0&&companionHP==0){Show(ScreenId.Combat);if(road!=null)road.CombatDeath();yield return new WaitForSecondsRealtime(.75f);EndEncounter(true);yield break;}
        if(chapter==8){damage=Mathf.Max(1,(hard?24:16)+(FinalPhase-1)*6+(FinalHeavy?12:0)-(Resistance-5)-(Armor(8)?3:0));if(guarded)damage=Mathf.Max(1,damage/3-(Skill(1)?2:0));}
        if(groupFight){int mainDamage=enemy>0?Mathf.Max(1,(hard?24:16)-(Resistance-5)-(Armor(8)?3:0)):0;int sideDamage=companionHP>0?Mathf.Max(1,(hard?12:8)-(Resistance-5)-(Armor(8)?3:0)):0;damage=guarded?(mainDamage>0?Mathf.Max(1,mainDamage/3-(Skill(1)?2:0)):0)+(sideDamage>0?Mathf.Max(1,sideDamage/3-(Skill(1)?2:0)):0):mainDamage+sideDamage;}
        bool special=SpecialAttack&&enemy>0;
        if(special){damage+=guarded?2:chapter>=5?7:4;message+=" | "+SpecialName;}
        Show(ScreenId.Combat);
        if(guarded){var shield=Panel("Guard flash",new Vector2(.38f,.36f),new Vector2(.62f,.46f),moss);Label(shield,T("DEFENSA","GUARD"),Vector2.zero,Vector2.one,30,bone);}
        yield return new WaitForSecondsRealtime(.20f);
        if(road!=null){if(guarded)road.PlayerAction("Guard");road.CombatAttack(guarded,special||GuardianHeavy||FinalHeavy);}
        yield return new WaitForSecondsRealtime(.33f);
        if(fear>0)fear--;
        if(allyStagger)damage=Mathf.Max(1,damage/2);int victim=-1;var living=new List<int>();for(int i=0;i<4;i++)if(AllyAlive(i))living.Add(i);bool intercept=AllyAlive(0)&&allyCooldown[0]==0&&hp<55;if(intercept||living.Count>0&&UnityEngine.Random.value<.55f){victim=intercept?0:AllyAlive(0)&&UnityEngine.Random.value<.5f?0:living[UnityEngine.Random.Range(0,living.Count)];if(intercept){allyCooldown[0]=3;damage=Mathf.Max(1,PersonalDone(0)?damage/2:damage*2/3);message+=T(" | Diego intercepta"," | Diego intercepts");}if(allyGear[victim]!=0)damage=Mathf.Max(1,damage-3);allyHealth[victim]=Mathf.Max(0,allyHealth[victim]-damage);if(road!=null)road.AllyAction(victim,allyHealth[victim]==0?4:2);if(allyHealth[victim]==0){ChangeSanity(-15);for(int j=0;j<4;j++)if(AllyAlive(j))ChangeTrust(j,-15);message+=T(" | Ha muerto "," | Fallen: ")+AllyName(victim);}message+=" | "+AllyName(victim)+" -"+damage;}else {hp=Mathf.Max(0,hp-damage);if(road!=null)road.PlayerAction(hp==0?"Death":guarded?"Guard":"Hit");}if(guarded&&AllyAlive(0)&&road!=null&&victim!=0)road.AllyAction(0,3);if(guardianFight){if(GuardianHeavy&&!guarded){ChangeSanity(-8);message+=T(" | Golpe solar"," | Solar strike");}guardianTurn++;}
        if(chapter==8){if(FinalPhase>=2&&!guarded)ChangeSanity(FinalHeavy?-10:-3);if(FinalPhase==3&&FinalHeavy&&!guarded&&victim<0)fear=Mathf.Max(fear,3);finalTurn++;}
        if(special&&!guarded){
            if(chapter==3)ChangeSanity(-6);
            if(victim<0&&hp>0){
                if(chapter==2){bleeding=Mathf.Max(bleeding,3);message+=T(" | Sangrado"," | Bleeding");}
                else if(chapter==3||chapter==6){fear=Mathf.Max(fear,3);message+=T(" | Miedo"," | Fear");}
                else if(chapter==5){infection=Mathf.Max(infection,4);message+=T(" | Infección"," | Infection");}
                else if((chapter==4||chapter==7)&&(!Armor(7)||UnityEngine.Random.value<.5f)){stun=1;message+=T(" | Aturdimiento"," | Stunned");}
            }
        }
        enemyRound++;
        if(victim<0&&!guarded&&hp>0&&!special){float roll=UnityEngine.Random.value;float risk=hard?1.3f:1f;
            if(roll<.16f*risk){bleeding=3;message+=T(" | Sangrado"," | Bleeding");}
            else if(roll<.24f*risk){infection=4;message+=T(" | Infección"," | Infection");}
            else if(roll<.32f*risk&&(!Armor(7)||UnityEngine.Random.value<.5f)){stun=1;message+=T(" | Aturdimiento"," | Stunned");}
            else if(roll<.45f*risk){fear=3;message+=T(" | Miedo"," | Fear");}
        }
        if(ongoing>0)message+=" | -"+ongoing+" HP";
        Show(ScreenId.Combat);yield return StartCoroutine(FloatDamage("-"+damage,false,true));
        if(hp==0)yield return new WaitForSecondsRealtime(1f);
        Show(hp==0?ScreenId.Death:ScreenId.Combat);
        }finally{turnBusy=false;}
    }
    void Quit(){Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
#endif
    }
#if UNITY_EDITOR
    bool developerSession, developerPanel;
    void DeveloperJump(int zone){
        developerSession=true;developerPanel=false;developerEnding=null;
        if(road!=null){road.gameObject.SetActive(false);Destroy(road.gameObject);road=null;}
        chapter=zone;guardianFight=false;storyEncounter=false;groupFight=false;companionHP=0;targetIndex=0;ClearStatus();
        hp=100;expansionWins&=~(1<<zone);if(zone==3)erranteDefeated=false;if(zone==4)guardianDefeated=false;Show(ScreenId.Hud);
    }
    int developerTab,developerSelection;
    float developerFrameTime;
    readonly List<Action> developerActions=new List<Action>();
    readonly List<string> developerLabels=new List<string>();
    void DevAction(string label,Action action){developerLabels.Add(label);developerActions.Add(action);}
    void BuildDevActions(){
        developerActions.Clear();developerLabels.Clear();
        if(developerTab==0){
            string[] zones={"Carretera","Bosque","Pueblo","Hospital","Tuneles","Templo","Santuario"};
            for(int i=0;i<zones.Length;i++){int zone=i+2;DevAction(zones[i],()=>DeveloperJump(zone));}
        }else if(developerTab==1){
            DevAction("Restaurar vida y necesidades",()=>{hp=100;hunger=thirst=stamina=100;exhausted=false;developerSession=true;});
            foreach(int value in new[]{100,50,10}){int v=value;DevAction("Cordura: "+v+"%",()=>{sanity=v;developerSession=true;});}
            DevAction("Armas y recursos",()=>{developerSession=true;bag.Clear();bag.AddRange(new[]{0,0,2,3,4,5,6,8,15,16});medicine=2;weapon=3;equipped=true;pipeWear=30;macheteWear=45;battery=100;});
            DevAction("Reclutar a los cuatro",()=>{developerSession=true;allyMask=15;departedMask=0;for(int i=0;i<4;i++){allyHealth[i]=allyMax[i];allyTrust[i]=100;allyWear[i]=AllyCapacity(i);}});
        }else if(developerTab==2){
            string[] enemies={"Desollado","Errante","Vigia","Sombra","Rastreador","Centinela","Ultimo dios"};
            for(int i=0;i<enemies.Length;i++){int zone=i+2;DevAction(enemies[i],()=>{DeveloperJump(zone);if(road!=null){road.StartDeveloperEncounter();BeginCombat();}});}
            DevAction("Guardian del pueblo",()=>{DeveloperJump(4);if(road!=null)BeginGuardian();});
        }else{
            string[] names={"Final bueno","Final neutral","Final malo","Final solitario","Final secreto"};
            for(int i=0;i<names.Length;i++){EndingKind kind=(EndingKind)i;DevAction(names[i],()=>{developerSession=true;developerPanel=false;developerEnding=kind;Show(ScreenId.Ending);});}
        }
        DevAction("Cerrar panel",()=>developerPanel=false);
        DevAction("Menu principal (sin guardar)",()=>{developerPanel=false;Show(ScreenId.Main);});
        developerSelection=Mathf.Clamp(developerSelection,0,developerActions.Count-1);
    }
    void DeveloperInput(Keyboard k){
        if(k.escapeKey.wasPressedThisFrame){developerPanel=false;return;}
        if(k.leftArrowKey.wasPressedThisFrame||k.aKey.wasPressedThisFrame){developerTab=(developerTab+3)%4;developerSelection=0;}
        if(k.rightArrowKey.wasPressedThisFrame||k.dKey.wasPressedThisFrame||k.tabKey.wasPressedThisFrame){developerTab=(developerTab+1)%4;developerSelection=0;}
        BuildDevActions();
        if(k.upArrowKey.wasPressedThisFrame||k.wKey.wasPressedThisFrame)developerSelection=(developerSelection+developerActions.Count-1)%developerActions.Count;
        if(k.downArrowKey.wasPressedThisFrame||k.sKey.wasPressedThisFrame)developerSelection=(developerSelection+1)%developerActions.Count;
        if(k.enterKey.wasPressedThisFrame||k.numpadEnterKey.wasPressedThisFrame)developerActions[developerSelection]();
    }
    void OnGUI(){
        if(!developerPanel)return;
        BuildDevActions();
        var oldMatrix=GUI.matrix;var oldColor=GUI.color;var oldBackground=GUI.backgroundColor;var oldContent=GUI.contentColor;
        float scale=Mathf.Min(Screen.width/1000f,Screen.height/720f);
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-900*scale)*.5f,(Screen.height-650*scale)*.5f,0),Quaternion.identity,new Vector3(scale,scale,1));
        GUI.color=new Color(.075f,.095f,.075f,.98f);GUI.DrawTexture(new Rect(0,0,900,650),Texture2D.whiteTexture);GUI.color=Color.white;
        var heading=new GUIStyle(GUI.skin.label){fontSize=28,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter};heading.normal.textColor=new Color(.82f,.70f,.44f);
        var info=new GUIStyle(GUI.skin.label){fontSize=17,alignment=TextAnchor.MiddleCenter};info.normal.textColor=new Color(.9f,.87f,.77f);
        var button=new GUIStyle(GUI.skin.button){fontSize=19,alignment=TextAnchor.MiddleCenter};
        GUI.Label(new Rect(20,12,860,48),"QUINTO SOL  |  DEV TOOLS",heading);
        GUI.Label(new Rect(20,60,860,30),"FPS "+(1f/Mathf.Max(.0001f,developerFrameTime)).ToString("F0")+"   |   HP "+hp+"   |   Cordura "+Mathf.RoundToInt(sanity)+"%   |   Zona "+chapter,info);
        string[] tabs={"Escenarios","Estadisticas","Combate","Finales"};
        for(int i=0;i<4;i++){GUI.backgroundColor=i==developerTab?new Color(.75f,.65f,.32f):new Color(.40f,.48f,.32f);if(GUI.Button(new Rect(24+i*215,104,207,44),tabs[i],button)){developerTab=i;developerSelection=0;}}
        for(int i=0;i<developerLabels.Count;i++){
            GUI.backgroundColor=i==developerSelection?new Color(.78f,.68f,.35f):new Color(.43f,.52f,.35f);
            if(GUI.Button(new Rect(36+(i%2)*420,170+(i/2)*72,408,58),developerLabels[i],button)){developerSelection=i;developerActions[i]();break;}
        }
        GUI.Label(new Rect(20,550,860,35),"W/S: seleccionar   A/D: categoria   ENTER: confirmar   ESC: cerrar",info);
        GUI.Label(new Rect(20,590,860,35),"SOLO EDITOR  |  Las sesiones modificadas no se guardan",info);
        GUI.matrix=oldMatrix;GUI.color=oldColor;GUI.backgroundColor=oldBackground;GUI.contentColor=oldContent;
    }
    EndingKind? developerEnding;
#endif
    void Update()
    {
        var k=Keyboard.current;if(k==null||root==null||turnBusy)return;
#if UNITY_EDITOR
        if((k.f10Key.wasPressedThisFrame||k.f9Key.wasPressedThisFrame)&&(screen==ScreenId.Hud||screen==ScreenId.Main||developerPanel)){developerPanel=!developerPanel;return;}
        developerFrameTime=Mathf.Lerp(developerFrameTime>0?developerFrameTime:Time.unscaledDeltaTime,Time.unscaledDeltaTime,.08f);
        if(developerPanel){DeveloperInput(k);return;}
#endif
        if(screen==ScreenId.Ending){if(k.enterKey.wasPressedThisFrame||k.numpadEnterKey.wasPressedThisFrame){if(endingCaption!=null&&endingCaption.text.Length<endingCaptionFull.Length){endingCaption.text=endingCaptionFull;return;}if(endingStep<2){endingStep++;Show(ScreenId.Ending);uiFadeStart=Time.unscaledTime;cinematicStart=Time.unscaledTime;}else Show(ScreenId.Main);}return;}
        if((screen==ScreenId.Dialogue||screen==ScreenId.AllyDialogue)&&dialogueText!=null){int n=Mathf.Min(dialogueFull.Length,Mathf.FloorToInt((Time.unscaledTime-dialogueStart)*45));if(dialogueText.text.Length<dialogueFull.Length){if(k.enterKey.wasPressedThisFrame||k.numpadEnterKey.wasPressedThisFrame){dialogueText.text=dialogueFull;return;}dialogueText.text=dialogueFull.Substring(0,n);}}
        if(screen==ScreenId.Story&&chapter==0){if(k.enterKey.wasPressedThisFrame||k.numpadEnterKey.wasPressedThisFrame)NextPrologue();return;}
        if(screen==ScreenId.Combat&&groupFight&&k.tabKey.wasPressedThisFrame){if(enemy>0&&companionHP>0)targetIndex=1-targetIndex;Show(ScreenId.Combat);return;}
        if(screen==ScreenId.Hud&&k.gKey.wasPressedThisFrame){Show(ScreenId.Party);return;}
        if(screen==ScreenId.Hud)
        {
            if(Exploring&&road!=null){TickBattery();float speed=TickSurvival(k);if(screen!=ScreenId.Hud)return;bool stealth=k.leftCtrlKey.isPressed;road.Move(k,speed*(stealth?.5f:1f),stealth,!stealth&&speed>1f);road.SyncAllies(allyMask,VisibleAllyHealth(),false);if(!(chapter>=5&&(ExpansionCleared||!ExpansionPuzzleDone))&&road.Encounter()){storyEncounter=false;BeginCombat();return;}if(lootPrompt!=null)lootPrompt.text=road.NearbyAlly(allyMask)>=0?T("E — Hablar con ","E — Talk to ")+AllyName(road.NearbyAlly(allyMask)):road.NearCorpse?T("E — Saquear cadáver","E — Loot corpse"):road.NearWorkbench?T("E — Mesa de trabajo","E — Workbench"):road.NearDrawer&&!drawerSearched?T("E — Revisar cajón","E — Search drawer"):road.NearDocument&&!villageDocument?T("E — Leer documento","E — Read document"):road.NearTablet&&tabletSolved&&!guardianDefeated?T("E — Enfrentar guardián","E — Face guardian"):road.NearTablet&&churchOpened&&!tabletSolved?T("E — Examinar piedra","E — Examine stone"):road.NearVillageKey?T("E — Recoger llave","E — Take key"):road.NearChurch&&!churchOpened?T("E — Abrir iglesia","E — Open church"):road.NearSurvivor?T("E — Hablar con Mateo","E — Talk to Mateo"):road.NearNote&&!forestNote?T("E — Leer nota","E — Read note"):road.NearAltar&&!forestAltar?T("E — Investigar altar","E — Investigate altar"):road.NearShelter?T("E — Refugio","E — Shelter"):road.CanExit?T("E — Continuar","E — Continue"):"";}
            if(k.digit1Key.wasPressedThisFrame||k.digit2Key.wasPressedThisFrame||k.digit3Key.wasPressedThisFrame){quickSlot=k.digit1Key.wasPressedThisFrame?0:k.digit2Key.wasPressedThisFrame?1:2;Show(ScreenId.Hud);}
            else if(k.escapeKey.wasPressedThisFrame){message="";Show(ScreenId.Pause);}
            else if(k.tabKey.wasPressedThisFrame)Show(ScreenId.Inventory);
            else if(k.pKey.wasPressedThisFrame)Show(ScreenId.Progress);
            else if(k.jKey.wasPressedThisFrame)Show(ScreenId.Quests);
            else if(k.qKey.wasPressedThisFrame){DropSelected();Show(ScreenId.Hud);}
            else if(k.fKey.wasPressedThisFrame){UseItem(slots[quickSlot]);Show(ScreenId.Hud);}
            else if(k.eKey.wasPressedThisFrame){if(Exploring&&road!=null&&road.NearbyAlly(allyMask)>=0){TalkAlly(road.NearbyAlly(allyMask));return;}if(Exploring&&road!=null&&road.NearCorpse){road.SearchCorpse(hard);message="";Show(ScreenId.Loot);return;}if(chapter==4&&road!=null&&road.NearWorkbench){message="";Show(ScreenId.Crafting);return;}if(chapter==4&&road!=null&&road.NearDrawer&&!drawerSearched){if(CountItems()<12){drawerSearched=true;bag.Add(0);Show(ScreenId.Hud);}else if(lootPrompt!=null)lootPrompt.text=T("Mochila llena","Backpack full");return;}if(chapter==4&&road!=null&&road.NearDocument&&!villageDocument){villageDocument=true;GainXP(20);Show(ScreenId.Notebook);return;}if(chapter==4&&road!=null&&road.NearTablet&&tabletSolved&&!guardianDefeated){BeginGuardian();return;}if(chapter==4&&road!=null&&road.NearTablet&&churchOpened&&!tabletSolved){message="";Show(ScreenId.Puzzle);return;}if(chapter==4&&road!=null&&road.NearVillageKey){villageKeyFound=true;road.TakeVillageKey();GainXP(15);Show(ScreenId.Hud);return;}if(chapter==4&&road!=null&&road.NearChurch&&!churchOpened){if(villageKeyFound){churchOpened=true;road.OpenChurch();GainXP(35);Show(ScreenId.Notebook);}else if(lootPrompt!=null)lootPrompt.text=T("Necesitas la llave.","You need the key.");return;}if(chapter==3&&road!=null&&road.NearSurvivor){TalkMateo();return;}if(chapter==3&&road!=null&&road.NearNote&&!forestNote){forestNote=true;GainXP(20);Show(ScreenId.Notebook);return;}if(chapter==3&&road!=null&&road.NearAltar&&!forestAltar){forestAltar=true;GainXP(40);Show(ScreenId.Notebook);return;}if(Exploring&&road!=null&&road.NearShelter){message="";Show(ScreenId.Camp);return;}int item=Exploring&&road!=null&&CountItems()<12?road.CollectItem():-1;if(item>=0){if(item==1)medicine++;else bag.Add(item);Notify(T("Recogido: ","Collected: ")+ItemName(item));Show(ScreenId.Hud);}else if(!Exploring||road==null||road.CanExit){if(chapter>=5&&(!ExpansionCleared||!ExpansionPuzzleDone)){if(lootPrompt!=null)lootPrompt.text=T("Derrota al enemigo primero.","Defeat the enemy first.");return;}if(chapter==4&&!guardianDefeated){if(lootPrompt!=null)lootPrompt.text=T("Completa el ritual y derrota al guardián.","Complete the ritual and defeat the guardian.");return;}if(chapter==3&&!forestAltar){message=T("Investiga el altar primero.","Investigate the altar first.");if(lootPrompt!=null)lootPrompt.text=message;}else Show(ScreenId.Story);}}
            else if(k.f6Key.wasPressedThisFrame){storyEncounter=false;BeginCombat();}
            else if(k.f7Key.wasPressedThisFrame)SetHealth(0);
            return;
        }
        if(screen==ScreenId.Inventory){InventoryInput(k);return;}
        if(k.escapeKey.wasPressedThisFrame)
        {
            switch(screen){
                case ScreenId.Victory:case ScreenId.Decision:case ScreenId.Camp:case ScreenId.AllyInventory:case ScreenId.Party:case ScreenId.AllyDialogue:case ScreenId.Crafting:case ScreenId.Puzzle:case ScreenId.Quests:case ScreenId.Dialogue:case ScreenId.Progress:case ScreenId.Loot:case ScreenId.Pause:case ScreenId.Inventory:case ScreenId.Equipment:case ScreenId.Notebook:Show(ScreenId.Hud);break;
                case ScreenId.Settings:Show(settingsReturn);break;
            }return;
        }
        if(choices.Count==0)return;
        if(k.upArrowKey.wasPressedThisFrame||k.wKey.wasPressedThisFrame||(screen==ScreenId.Combat&&(k.leftArrowKey.wasPressedThisFrame||k.aKey.wasPressedThisFrame))){selected=(selected+choices.Count-1)%choices.Count;UISound(false);Highlight();}
        else if(k.downArrowKey.wasPressedThisFrame||k.sKey.wasPressedThisFrame||(screen==ScreenId.Combat&&(k.rightArrowKey.wasPressedThisFrame||k.dKey.wasPressedThisFrame))){selected=(selected+1)%choices.Count;UISound(false);Highlight();}
        else if(k.enterKey.wasPressedThisFrame||k.numpadEnterKey.wasPressedThisFrame){UISound(true);actions[selected]();}
    }
}
