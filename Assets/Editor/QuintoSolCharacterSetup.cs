using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.Linq;
using System.IO;
public static class QuintoSolCharacterSetup {
    [MenuItem("Quinto Sol/Preparar personajes")]
    public static void Setup(){
        const string folder="Assets/Resources/QuintoSolCharacters";
        Directory.CreateDirectory(folder); AssetDatabase.Refresh();
        string[] names={"Protagonista","Diego","Valeria","Alex","Daniel"};
        string[] states={"Idle","Walk","Run","Sneak","Attack","Guard","Hit","Heal","Death"};
        foreach(var name in names){
            string path="Assets/Art/Characters/"+name+".fbx";
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(model==null){Debug.LogError("Falta "+path);continue;}
            var clips=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().ToArray();
            if(states.Any(s=>!clips.Any(c=>c.name.EndsWith("_"+s)||c.name==s))){Debug.LogError("Faltan animaciones: "+name);continue;}
            var importer=AssetImporter.GetAtPath(path) as ModelImporter;
            if(importer!=null){
                var settings=importer.clipAnimations;
                if(settings.Length==0)settings=importer.defaultClipAnimations;
                foreach(var c in settings)c.loopTime=states.Take(4).Any(s=>c.name.EndsWith("_"+s)||c.name==s);
                importer.clipAnimations=settings; importer.SaveAndReimport();
                model=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                clips=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().ToArray();
            }
            string controllerPath=folder+"/"+name+".controller";
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if(controller==null)controller=AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            var machine=controller.layers[0].stateMachine;
            foreach(var s in states){
                var clip=clips.First(c=>c.name.EndsWith("_"+s)||c.name==s);
                var state=machine.states.Select(x=>x.state).FirstOrDefault(x=>x.name==s);
                if(state==null)state=machine.AddState(s);
                state.motion=clip;if(s=="Idle")machine.defaultState=state;
            }
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(model);
            try{
                PrefabUtility.UnpackPrefabInstance(instance,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
                var animator=instance.GetComponent<Animator>();
                if(animator==null)animator=instance.AddComponent<Animator>();
                animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;
                instance.transform.position=Vector3.zero;
                PrefabUtility.SaveAsPrefabAsset(instance,folder+"/"+name+".prefab");
            }finally{Object.DestroyImmediate(instance);}
            Debug.Log("Quinto Sol: preparado "+name);
        }
        AssetDatabase.SaveAssets();AssetDatabase.Refresh();
    }
}
