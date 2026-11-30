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
    bool equipped, hard, hasCheckpoint;
    int savedHp, savedMedicine;
    bool savedEquipped;
    string message = "";
    readonly Color dark = new Color32(53,67,45,255);
    readonly Color bone = new Color32(227,216,196,255);
    readonly Color moss = new Color32(139,148,103,255);
    readonly Color brown = new Color32(75,56,34,255);

    void Start()
    {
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
        screen=next; selected=0; choices.Clear(); actions.Clear();
        for(int i=root.childCount-1;i>=0;i--){var child=root.GetChild(i);child.gameObject.SetActive(false);Destroy(child.gameObject);}
        if(next==ScreenId.Hud)
        {
            var h=Panel("Vida",new Vector2(.025f,.88f),new Vector2(.16f,.96f),dark);
            Label(h,"HP  "+hp,Vector2.zero,Vector2.one,34,bone);
            var p=Panel("Pausa",new Vector2(.025f,.79f),new Vector2(.09f,.86f),dark);
            Label(p,"II  ESC",Vector2.zero,Vector2.one,24,bone);
            var b=Panel("Mochila",new Vector2(.025f,.69f),new Vector2(.16f,.77f),dark);
            Label(b,"MOCHILA [TAB]",Vector2.zero,Vector2.one,22,bone);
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
                Option("Nueva partida",NewGame);
                Option("Continuar"+(hasCheckpoint?"":" (sin partida)"),()=>{if(hasCheckpoint)Restore();});
                Option("Ajustes",()=>OpenSettings(ScreenId.Main));
                Option("Salir",Quit); break;
            case ScreenId.Pause:
                title="PAUSA";
                Option("Reanudar",()=>Show(ScreenId.Hud));
                Option("Ajustes",()=>OpenSettings(ScreenId.Pause));
                Option(hard?"Guardar (no disponible)":"Guardar demo",()=>{if(!hard){Save();Show(ScreenId.Pause);}});
                Option("Menu principal",()=>Show(ScreenId.Main)); break;
            case ScreenId.Equipment:
                title="EQUIPO";
                Option(equipped?"Desequipar arma":"Equipar arma de prueba",()=>{equipped=!equipped;Show(ScreenId.Equipment);});
                Option("Inventario",()=>Show(ScreenId.Inventory));
                Option("Libreta",()=>Show(ScreenId.Notebook));
                Option("Volver",()=>Show(ScreenId.Hud)); break;
            case ScreenId.Inventory:
                title="INVENTARIO";
                Option("Medicamento x"+medicine+" / usar",()=>{if(medicine>0&&hp<100){medicine--;hp=Mathf.Min(100,hp+25);}Show(ScreenId.Inventory);});
                Option("Equipo",()=>Show(ScreenId.Equipment));
                Option("Libreta",()=>Show(ScreenId.Notebook));
                Option("Volver",()=>Show(ScreenId.Hud)); break;
            case ScreenId.Notebook:
                title="LIBRETA";
                Label(root,"No recuerdo mi nombre. Debo encontrar una salida.",new Vector2(.18f,.36f),new Vector2(.82f,.60f),30,bone);
                Option("Volver al inventario",()=>Show(ScreenId.Inventory)); break;
            case ScreenId.Combat:
                title="COMBATE / ENEMIGO "+enemy+" HP";
                Option("Atacar",()=>Turn(0));
                Option("Cubrirse",()=>Turn(1));
                Option("Medicamento x"+medicine,()=>Turn(2));
                Option("Huir",()=>Turn(3));
                Label(root,"HP "+hp+" | "+message,new Vector2(.15f,.18f),new Vector2(.85f,.32f),26,bone);break;
            case ScreenId.Settings:
                title="AJUSTES";
                Option("Volumen: "+Mathf.RoundToInt(AudioListener.volume*100)+"%",()=>{AudioListener.volume=AudioListener.volume>=.99f?0:Mathf.Min(1,AudioListener.volume+.1f);Show(ScreenId.Settings);});
                Option("Pantalla: "+(Screen.fullScreen?"Completa":"Ventana"),()=>{Screen.fullScreen=!Screen.fullScreen;Show(ScreenId.Settings);});
                Option("Dificultad: "+(hard?"Alta":"Normal"),()=>{if(settingsReturn==ScreenId.Main)hard=!hard;Show(ScreenId.Settings);});
                Option("Volver",()=>Show(settingsReturn));break;
            case ScreenId.Death:
                title="HAS MUERTO";
                Option("Cargar partida"+(!hard&&hasCheckpoint?"":" (no disponible)"),()=>{if(!hard&&hasCheckpoint)Restore();});
                Option("Menu principal",()=>Show(ScreenId.Main));break;
        }
        Label(root,title,new Vector2(.14f,.79f),new Vector2(.86f,.90f),54,bone);
        Label(root,"W/S o flechas: seleccionar   ENTER: confirmar   ESC: volver",new Vector2(.14f,.08f),new Vector2(.86f,.15f),23,bone);
        Highlight();
    }
    void OpenSettings(ScreenId from){settingsReturn=from;Show(ScreenId.Settings);}
    void NewGame(){hp=100;medicine=2;equipped=false;hasCheckpoint=false;Show(ScreenId.Hud);}
    void Save(){savedHp=hp;savedMedicine=medicine;savedEquipped=equipped;hasCheckpoint=true;}
    void Restore(){hp=savedHp;medicine=savedMedicine;equipped=savedEquipped;Show(ScreenId.Hud);}
    public void BeginCombat(){enemy=60;message="Una criatura aparece.";Show(ScreenId.Combat);}
    public void SetHealth(int value){hp=Mathf.Clamp(value,0,100);Show(hp==0?ScreenId.Death:screen);}
    void Turn(int action)
    {
        int damage=hard?24:16;
        if(action==0){enemy=Mathf.Max(0,enemy-(equipped?30:15));if(enemy==0){Show(ScreenId.Hud);return;}message="Atacas.";}
        if(action==1){damage/=3;message="Te cubres.";}
        if(action==2){if(medicine==0){message="No quedan medicamentos.";Show(ScreenId.Combat);return;}medicine--;hp=Mathf.Min(100,hp+25);message="Usas medicamento.";}
        if(action==3){if(UnityEngine.Random.value<.5f){Show(ScreenId.Hud);return;}message="No consigues huir.";}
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
            if(k.escapeKey.wasPressedThisFrame)Show(ScreenId.Pause);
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
