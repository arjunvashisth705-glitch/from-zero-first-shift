using UnityEditor;
using UnityEngine;
using System.Linq;
using System.IO;
namespace FromZero.Editor {
  public static class ImportAudit {
    [MenuItem("From Zero/Verify Imported Assets")]
    public static void Run(){
      ProjectSetup.Setup();
      int count=0;
      foreach(var path in Directory.GetFiles("Assets/Resources/Models","*.glb")){
        var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path.Replace('\\','/'));
        if(!asset||asset.GetComponentsInChildren<Renderer>(true).Length==0)throw new System.Exception("Missing mesh import: "+path);
        count++;
      }
      for(int i=1;i<=6;i++){
        var path="Assets/Resources/Models/resident-"+i+".glb";
        var clips=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().ToArray();
        if(!clips.Any(c=>c.name.Contains("Idle"))||!clips.Any(c=>c.name.Contains("Wave")))throw new System.Exception("Missing animation imports: "+path);
      }
      Debug.Log("From Zero import audit passed: "+count+" models and 6 character animation sets.");
    }
  }
}
