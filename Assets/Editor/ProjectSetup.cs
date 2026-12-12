using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Animations;
using System.Linq;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FromZero.Editor {
 public static class ProjectSetup {
    const string ScenePath="Assets/Scenes/FirstShift.unity";
    [InitializeOnLoadMethod] static void Initialize(){EditorApplication.delayCall+=()=>{if(!File.Exists(ScenePath)&&!EditorApplication.isPlayingOrWillChangePlaymode)Setup();};}
    [MenuItem("From Zero/Prepare First Shift")]
    public static void Setup(){
      Directory.CreateDirectory("Assets/Scenes"); Directory.CreateDirectory("Assets/Settings"); Directory.CreateDirectory("Assets/Resources/Animations");
      var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/UniversalRenderer.asset");
      if(!renderer){renderer=ScriptableObject.CreateInstance<UniversalRendererData>();AssetDatabase.CreateAsset(renderer,"Assets/Settings/UniversalRenderer.asset");}
      var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/FromZeroURP.asset");
      bool firstPipeline=!pipeline;
      if(!pipeline){pipeline=UniversalRenderPipelineAsset.Create(renderer);AssetDatabase.CreateAsset(pipeline,"Assets/Settings/FromZeroURP.asset");}
      pipeline.renderScale=1;pipeline.shadowDistance=65;pipeline.msaaSampleCount=2;
      GraphicsSettings.defaultRenderPipeline=pipeline;QualitySettings.renderPipeline=pipeline;
      if(firstPipeline){AssetDatabase.SaveAssets();foreach(var p in Directory.GetFiles("Assets/Resources/Models","*.glb"))AssetDatabase.ImportAsset(p.Replace('\\','/'),ImportAssetOptions.ForceUpdate);}
      PlayerSettings.companyName="From Zero Studio";PlayerSettings.productName="From Zero Business Empire";
      PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;
      PlayerSettings.fullScreenMode=FullScreenMode.FullScreenWindow;
      PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
      PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android,"com.fromzero.empire");
      if(!File.Exists(ScenePath)){
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        new GameObject("First Shift Game").AddComponent<WorkshopGame>();
        EditorSceneManager.SaveScene(scene,ScenePath);
      }
      for(int i=1;i<=6;i++){
        string controllerPath="Assets/Resources/Animations/resident-"+i+".controller";
        if(File.Exists(controllerPath))continue;
        var clips=AssetDatabase.LoadAllAssetsAtPath("Assets/Resources/Models/resident-"+i+".glb").OfType<AnimationClip>().ToArray();
        var idle=clips.FirstOrDefault(c=>c.name.Contains("Idle"));var wave=clips.FirstOrDefault(c=>c.name.Contains("Wave"));
        if(!idle){Debug.LogWarning("Resident "+i+" has no imported idle clip yet: re-run Prepare First Shift after import.");continue;}
        var control=AnimatorController.CreateAnimatorControllerAtPath(controllerPath);var sm=control.layers[0].stateMachine;
        var idleState=sm.AddState("Idle");idleState.motion=idle;sm.defaultState=idleState;control.AddParameter("Wave",AnimatorControllerParameterType.Trigger);
        if(wave){var waveState=sm.AddState("Wave");waveState.motion=wave;var t=idleState.AddTransition(waveState);t.hasExitTime=false;t.duration=.15f;t.AddCondition(AnimatorConditionMode.If,0,"Wave");var back=waveState.AddTransition(idleState);back.hasExitTime=true;back.exitTime=.95f;back.duration=.2f;}
      }
      EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
      AssetDatabase.SaveAssets();AssetDatabase.Refresh();
      EditorSceneManager.OpenScene(ScenePath);
      Debug.Log("From Zero: First Shift scene prepared. Press Play.");
    }
    [MenuItem("From Zero/Build Windows")]
    public static void BuildWindows(){Setup();Build("Builds/Windows/FromZero.exe",BuildTarget.StandaloneWindows64);}
    [MenuItem("From Zero/Build Android APK")]
    public static void BuildAndroid(){Setup();EditorUserBuildSettings.buildAppBundle=false;Build("Builds/Android/FromZero.apk",BuildTarget.Android);}
    static void Build(string path,BuildTarget target){Directory.CreateDirectory(Path.GetDirectoryName(path));var report=BuildPipeline.BuildPlayer(new[]{ScenePath},path,target,BuildOptions.None);if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception("Build failed: "+report.summary.result);Debug.Log("Build completed: "+path);}
 }
}
