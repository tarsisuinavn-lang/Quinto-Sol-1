using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using System;
using System.Collections.Generic;

// Standalone UI preview. Attach to an empty GameObject in a dedicated scene.
public class QuintoSolUI : MonoBehaviour
{
    enum ScreenId { Main, Hud, Pause, Equipment, Inventory, Notebook, Combat, Settings, Death }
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
    [Serializable] class Checkpoint { public int hp, medicine; public bool equipped, hard; }
    string T(string es, string en) => english ? en : es;
    void Refresh(){int index=selected;Show(screen);selected=Mathf.Clamp(index,0,Mathf.Max(0,choices.Count-1));Highlight();}
    void ToggleLanguage(){english=!english;PlayerPrefs.SetInt("QS.Language",english?1:0);PlayerPrefs.Save();Refresh();}
    void ChangeVolume(){AudioListener.volume=AudioListener.volume>=.99f?0:Mathf.Min(1,AudioListener.volume+.1f);PlayerPrefs.SetFloat("QS.Volume",AudioListener.volume);PlayerPrefs.Save();Refresh();}
    void SetPaused(bool pause){if(pause&&!pausedByUI){previousTimeScale=Time.timeScale;Time.timeScale=0;pausedByUI=true;}else if(!pause&&pausedByUI){Time.timeScale=previousTimeScale;pausedByUI=false;}}
    void OnDisable(){SetPaused(false);}
    void ReadCheckpoint(){if(!PlayerPrefs.HasKey(SaveKey))return;try{var c=JsonUtility.FromJson<Checkpoint>(PlayerPrefs.GetString(SaveKey));if(c==null||c.hp<=0||c.hp>100||c.medicine<0||c.hard)return;savedHp=c.hp;savedMedicine=c.medicine;savedEquipped=c.equipped;savedHard=c.hard;hasCheckpoint=true;}catch(Exception){hasCheckpoint=false;}}
    int savedHp, savedMedicine;
    bool savedEquipped;
    string message = "";
    readonly Color dark = new Color32(53,67,45,255);
    readonly Color bone = new Color32(227,216,196,255);
    readonly Color moss = new Color32(139,148,103,255);
    readonly Color brown = new Color32(75,56,34,255);

    void Start()
    {
        english=PlayerPrefs.GetInt("QS.Language",0)==1;
        AudioListener.volume=Mathf.Clamp01(PlayerPrefs.GetFloat("QS.Volume",1));
        ReadCheckpoint();
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var go = new GameObject("Quinto Sol Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        go.transform.SetParent(transform, false);
        canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920,1080);
        root = go.GetComponent<RectTransform>();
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
        float y=.70f-i*.085f;
        var p=Panel(name,new Vector2(.31f,y),new Vector2(.69f,y+.065f),bone);
        choices.Add(Label(p,name,Vector2.zero,Vector2.one,32,dark));
        actions.Add(action);
    }

    void Highlight()
    {
        for(int i=0;i<choices.Count;i++)
        {
            choices[i].transform.parent.GetComponent<Image>().color=i==selected?moss:bone;
            choices[i].color=dark;
        }
    }

    void Show(ScreenId next)
    {
        SetPaused(next==ScreenId.Pause||(next==ScreenId.Settings&&settingsReturn==ScreenId.Pause));
        screen=next; selected=0; choices.Clear(); actions.Clear();
        for(int i=root.childCount-1;i>=0;i--){var child=root.GetChild(i);child.gameObject.SetActive(false);Destroy(child.gameObject);}
        if(next==ScreenId.Hud)
        {
            var h=Panel("Vida",new Vector2(.025f,.88f),new Vector2(.16f,.96f),dark);
            Label(h,"HP  "+hp,Vector2.zero,Vector2.one,34,bone);
            var p=Panel("Pausa",new Vector2(.025f,.79f),new Vector2(.09f,.86f),dark);
            Label(p,"II  ESC",Vector2.zero,Vector2.one,24,bone);
            var b=Panel("Mochila",new Vector2(.025f,.69f),new Vector2(.16f,.77f),dark);
            Label(b,T("MOCHILA [TAB]","BAG [TAB]"),Vector2.zero,Vector2.one,22,bone);
            return;
        }
        Panel("Fondo",Vector2.zero,Vector2.one,brown);
        Panel("Marco",new Vector2(.12f,.06f),new Vector2(.88f,.94f),moss);
        Panel("Interior",new Vector2(.126f,.07f),new Vector2(.874f,.93f),dark);
        string title="";
        switch(next)
        {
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
                Option(T("Ajustes","Settings"),()=>OpenSettings(ScreenId.Pause));
                Option(T("Menú principal","Main menu"),()=>Show(ScreenId.Main));
                Label(root,message,new Vector2(.15f,.15f),new Vector2(.85f,.24f),24,bone);break;
            case ScreenId.Equipment:
                title=T("EQUIPO","EQUIPMENT");
                Option(equipped?T("Desequipar arma","Unequip weapon"):T("Equipar arma de prueba","Equip test weapon"),()=>{equipped=!equipped;Show(ScreenId.Equipment);});
                Option(T("Inventario","Inventory"),()=>Show(ScreenId.Inventory));
                Option(T("Libreta","Notebook"),()=>Show(ScreenId.Notebook));
                Option(T("Volver","Back"),()=>Show(ScreenId.Hud)); break;
            case ScreenId.Inventory:
                title=T("INVENTARIO","INVENTORY");
                Option(T("Medicamento x","Medicine x")+medicine+T(" / usar"," / use"),()=>{if(medicine>0&&hp<100){medicine--;hp=Mathf.Min(100,hp+25);}Show(ScreenId.Inventory);});
                Option(T("Equipo","Equipment"),()=>Show(ScreenId.Equipment));
                Option(T("Libreta","Notebook"),()=>Show(ScreenId.Notebook));
                Option(T("Volver","Back"),()=>Show(ScreenId.Hud)); break;
            case ScreenId.Notebook:
                title=T("LIBRETA","NOTEBOOK");
                Label(root,T("No recuerdo mi nombre. Debo encontrar una salida.","I cannot remember my name. I must find a way out."),new Vector2(.18f,.36f),new Vector2(.82f,.60f),30,bone);
                Option(T("Volver al inventario","Back to inventory"),()=>Show(ScreenId.Inventory)); break;
            case ScreenId.Combat:
                title=T("COMBATE / ENEMIGO ","COMBAT / ENEMY ")+enemy+" HP";
                Option(T("Atacar","Attack"),()=>Turn(0));
                Option(T("Cubrirse","Defend"),()=>Turn(1));
                Option(T("Medicamento x","Medicine x")+medicine,()=>Turn(2));
                Option(T("Huir","Flee"),()=>Turn(3));
                Label(root,"HP "+hp+" | "+message,new Vector2(.15f,.18f),new Vector2(.85f,.32f),26,bone);break;
            case ScreenId.Settings:
                title=T("AJUSTES","SETTINGS");
                Option(T("Volumen: ","Volume: ")+Mathf.RoundToInt(AudioListener.volume*100)+"%",ChangeVolume);
                Option(T("Idioma: Español","Language: English"),ToggleLanguage);
                Option(T("Pantalla: ","Display: ")+(Screen.fullScreen?T("Completa","Fullscreen"):T("Ventana","Window")),()=>{Screen.fullScreen=!Screen.fullScreen;Show(ScreenId.Settings);});
                Option(T("Dificultad: ","Difficulty: ")+(hard?T("Alta","Hard"):T("Normal","Normal")),()=>{if(settingsReturn==ScreenId.Main)hard=!hard;Show(ScreenId.Settings);});
                Option(T("Volver","Back"),()=>Show(settingsReturn));break;
            case ScreenId.Death:
                title=T("HAS MUERTO","YOU DIED");
                Option(T("Cargar partida","Load game")+(!hard&&hasCheckpoint?"":T(" (no disponible)"," (unavailable)")),()=>{if(!hard&&hasCheckpoint)Restore();});
                Option(T("Menu principal","Main menu"),()=>Show(ScreenId.Main));break;
        }
        Label(root,title,new Vector2(.14f,.79f),new Vector2(.86f,.90f),54,bone);
        Label(root,T("W/S o flechas: seleccionar   ENTER: confirmar   ESC: volver","W/S or arrows: select   ENTER: confirm   ESC: back"),new Vector2(.14f,.08f),new Vector2(.86f,.15f),23,bone);
        Highlight();
    }
    void OpenSettings(ScreenId from){settingsReturn=from;Show(ScreenId.Settings);}
    void NewGame(){hp=100;medicine=hard?1:2;equipped=false;hasCheckpoint=false;PlayerPrefs.DeleteKey(SaveKey);PlayerPrefs.Save();Show(ScreenId.Hud);}
    void Save(){if(hard||hp<=0)return;savedHp=hp;savedMedicine=medicine;savedEquipped=equipped;savedHard=hard;hasCheckpoint=true;PlayerPrefs.SetString(SaveKey,JsonUtility.ToJson(new Checkpoint{hp=hp,medicine=medicine,equipped=equipped,hard=hard}));PlayerPrefs.Save();}
    void Restore(){hard=savedHard;hp=savedHp;medicine=savedMedicine;equipped=savedEquipped;Show(ScreenId.Hud);}
    public void BeginCombat(){enemy=60;message=T("Una criatura aparece.","A creature appears.");Show(ScreenId.Combat);}
    public void SetHealth(int value){hp=Mathf.Clamp(value,0,100);Show(hp==0?ScreenId.Death:screen);}
    void Turn(int action)
    {
        int damage=hard?24:16;
        if(action==0){enemy=Mathf.Max(0,enemy-(equipped?30:15));if(enemy==0){Show(ScreenId.Hud);return;}message=T("Atacas.","You attack.");}
        if(action==1){damage/=3;message=T("Te cubres.","You defend.");}
        if(action==2){if(medicine==0){message=T("No quedan medicamentos.","No medicine left.");Show(ScreenId.Combat);return;}medicine--;hp=Mathf.Min(100,hp+25);message=T("Usas medicamento.","You use medicine.");}
        if(action==3){if(UnityEngine.Random.value<.5f){Show(ScreenId.Hud);return;}message=T("No consigues huir.","You fail to escape.");}
        hp=Mathf.Max(0,hp-damage);Show(hp==0?ScreenId.Death:ScreenId.Combat);
    }
    void Quit(){Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
#endif
    }
    void Update()
    {
        var k=Keyboard.current;if(k==null||root==null)return;
        if(screen==ScreenId.Hud)
        {
            if(k.escapeKey.wasPressedThisFrame){message="";Show(ScreenId.Pause);}
            else if(k.tabKey.wasPressedThisFrame)Show(ScreenId.Inventory);
            else if(k.f6Key.wasPressedThisFrame)BeginCombat();
            else if(k.f7Key.wasPressedThisFrame)SetHealth(0);
            return;
        }
        if(k.escapeKey.wasPressedThisFrame)
        {
            switch(screen){
                case ScreenId.Pause:case ScreenId.Inventory:case ScreenId.Equipment:case ScreenId.Notebook:Show(ScreenId.Hud);break;
                case ScreenId.Settings:Show(settingsReturn);break;
            }return;
        }
        if(choices.Count==0)return;
        if(k.upArrowKey.wasPressedThisFrame||k.wKey.wasPressedThisFrame){selected=(selected+choices.Count-1)%choices.Count;Highlight();}
        else if(k.downArrowKey.wasPressedThisFrame||k.sKey.wasPressedThisFrame){selected=(selected+1)%choices.Count;Highlight();}
        else if(k.enterKey.wasPressedThisFrame||k.numpadEnterKey.wasPressedThisFrame)actions[selected]();
    }
}
