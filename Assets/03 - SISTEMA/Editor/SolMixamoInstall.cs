using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using StarterAssets;

public static class SolMixamoInstall {
 const string Folder="Assets/02 - CENARIOS/Player/Sol/Mixamo";
 const string Model=Folder+"/Sol-Mixamo.fbx";

 [MenuItem("Tools/Sol/Aplicar Mixamo ao jogador de Jupiter")]
 public static void Run(){
  var importer=(ModelImporter)AssetImporter.GetAtPath(Model);if(importer==null)throw new Exception("FBX não importado");
  if(importer.animationType!=ModelImporterAnimationType.Human||!Mathf.Approximately(importer.globalScale,100f)){importer.globalScale=100f;importer.animationType=ModelImporterAnimationType.Human;importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;importer.SaveAndReimport();}
  var source=AssetDatabase.LoadAssetAtPath<GameObject>(Model);var avatar=AssetDatabase.LoadAllAssetsAtPath(Model).OfType<Avatar>().FirstOrDefault(a=>a.isValid&&a.isHuman);if(avatar==null)throw new Exception("Avatar humano do Mixamo inválido.");
  int count=0;string report="";
  {
   var scene=SceneManager.GetActiveScene();if(scene.name!="FaseJupiter")throw new Exception("Abra a cena FaseJupiter antes de aplicar.");
   var players=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<ThirdPersonController>(true)).Where(p=>p.enabled&&p.CompareTag("Player")).ToArray();if(players.Length!=1)throw new Exception("Esperado um único jogador na cena.");
   foreach(var player in players){
    EditorSceneManager.SaveScene(scene,"Logs/"+scene.name+"-before-Mixamo.unity",true);
    var animator=player.GetComponent<Animator>();var controller=animator.runtimeAnimatorController;
    foreach(var old in player.transform.Cast<Transform>().Where(t=>t.name=="Sol_Modelagem"||t.name=="Sol / Modelagem").ToArray())UnityEngine.Object.DestroyImmediate(old.gameObject);
    foreach(var r in player.GetComponentsInChildren<Renderer>(true))r.enabled=false;
    var visual=(GameObject)PrefabUtility.InstantiatePrefab(source,scene);visual.name="Sol_Modelagem";visual.transform.SetParent(player.transform,false);visual.transform.localPosition=Vector3.zero;visual.transform.localRotation=Quaternion.identity;
    var renderers=visual.GetComponentsInChildren<Renderer>(true);visual.transform.localScale=Vector3.one;visual.transform.localPosition=Vector3.zero;
    foreach(var a in visual.GetComponentsInChildren<Animator>(true))UnityEngine.Object.DestroyImmediate(a);
    var desc=importer.humanDescription;desc.skeleton=player.GetComponentsInChildren<Transform>(true).Select(t=>new SkeletonBone{name=t.name,position=t==player.transform?Vector3.zero:t.localPosition,rotation=t==player.transform?Quaternion.identity:t.localRotation,scale=t==player.transform?Vector3.one:t.localScale}).ToArray();
    var playerAvatar=AvatarBuilder.BuildHumanAvatar(player.gameObject,desc);if(!playerAvatar.isValid||!playerAvatar.isHuman)throw new Exception("Falha no avatar do jogador em "+scene.name);
    playerAvatar.name="Sol-Mixamo-"+scene.name;AssetDatabase.CreateAsset(playerAvatar,AssetDatabase.GenerateUniqueAssetPath(Folder+"/Avatar-"+scene.name+".asset"));animator.avatar=playerAvatar;animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;
    foreach(var r in renderers){r.enabled=true;if(r is SkinnedMeshRenderer skin)skin.updateWhenOffscreen=true;var mats=r.sharedMaterials;for(int i=0;i<mats.Length;i++){var old=mats[i];if(old==null)continue;string path=Folder+"/"+old.name.Replace(":","_").Replace("/","_")+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(old);Color color=old.HasProperty("_BaseColor")?old.GetColor("_BaseColor"):old.HasProperty("_Color")?old.color:Color.white;m.shader=Shader.Find("Universal Render Pipeline/Lit");m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.2f);AssetDatabase.CreateAsset(m,path);}mats[i]=m;}r.sharedMaterials=mats;}
    if(animator.GetBoneTransform(HumanBodyBones.Head)==null||animator.GetBoneTransform(HumanBodyBones.LeftFoot)==null)throw new Exception("Mapeamento humano incompleto.");
    count++;
   }
   EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);report+=scene.name+": "+players.Length+" jogador(es)\n";
  }
  AssetDatabase.SaveAssets();File.WriteAllText("Logs/Sol-Mixamo-report.txt","SUCCESS\nEsqueleto e pesos originais do Mixamo instalados em "+count+" jogadores.\n"+report+"Avatar humano validado; controller existente preservado; corpo antigo invisível.");
 }
}



