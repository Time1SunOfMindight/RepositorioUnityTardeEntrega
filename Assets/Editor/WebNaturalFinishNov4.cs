using System.IO;using System.Linq;using System.Reflection;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;
[InitializeOnLoad]public static class WebNaturalFinishNov4{
 const string W="C:/Users/49958944898/Documents/Codex/2026-10-28/ent6/work/web-natural/";const string F="Assets/02 - CENARIOS/Venus/MinaLowpolyNov3/";
 static WebNaturalFinishNov4(){EditorApplication.update+=Run;}
 static void Run(){if(File.Exists(W+"finish.done")||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;var gate=Object.FindAnyObjectByType<VenusMinePassageGate>();if(!gate||!GameObject.Find("Residuos PolyOne presos nas bordas"))return;
 var texturePath="Assets/PolyOne/Cobwebs Pack/Texture/Cobwebs_BaseColor.png";var importer=(TextureImporter)AssetImporter.GetAtPath(texturePath);importer.alphaIsTransparency=true;importer.SaveAndReimport();var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
 foreach(var name in new[]{"Teia PolyOne - URP.mat","Teia de canto discreta.mat"}){var mat=AssetDatabase.LoadAssetAtPath<Material>(F+name);mat.SetTexture("_BaseMap",texture);mat.SetFloat("_AlphaClip",1);mat.SetFloat("_Cutoff",.12f);mat.EnableKeyword("_ALPHATEST_ON");EditorUtility.SetDirty(mat);}
 var corners=GameObject.Find("Residuos PolyOne presos nas bordas");foreach(var r in corners.GetComponentsInChildren<Renderer>()){var block=new MaterialPropertyBlock();r.GetPropertyBlock(block);block.SetColor("_BaseColor",new Color(.6f,.58f,.52f,.8f));r.SetPropertyBlock(block);}
 int i=0;foreach(var line in gate.barrier.GetComponentsInChildren<LineRenderer>()){if(i++%3==0)line.gameObject.SetActive(false);}
 EditorSceneManager.MarkSceneDirty(gate.gameObject.scene);EditorSceneManager.SaveScene(gate.gameObject.scene);AssetDatabase.SaveAssets();var capture=typeof(MineWallTorchesNov3).GetMethod("Capture",BindingFlags.NonPublic|BindingFlags.Static);capture.Invoke(null,new object[]{gate.barrier.transform.position+new Vector3(.4f,1.55f,-2.4f),gate.barrier.transform.position+Vector3.up*1.15f,W+"final.png"});File.WriteAllText(W+"finish.done","OK: transparencias corrigidas e excesso de fios reduzido.");}
}
