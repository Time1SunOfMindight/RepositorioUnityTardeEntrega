using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TMPro;
[InitializeOnLoad] public static class VenusLabRiddleSetup {
 const string Report="C:/Users/49958944898/Documents/Codex/2026-10-23/na-x20/outputs/resultado-charada-laboratorio.txt";
 static VenusLabRiddleSetup(){EditorApplication.delayCall+=Run;}
 static Material Mat(string name,Color color){string p="Assets/02 - CENARIOS/Venus/InterioresMateriais/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(p);if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,p);}m.color=color;m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color*.65f);return m;}
 static void Label(Transform root,string text,Vector3 pos,float size,float width){var g=new GameObject("Pista - "+text);g.transform.SetParent(root,false);g.transform.position=pos;var t=g.AddComponent<TextMeshPro>();t.font=TMP_Settings.defaultFontAsset;t.text=text;t.fontSize=size;t.alignment=TextAlignmentOptions.Center;t.rectTransform.sizeDelta=new Vector2(width,2.5f);t.color=Color.white;}
 static void Run(){if(!System.IO.Directory.Exists(System.IO.Path.GetDirectoryName(Report))||!System.IO.Directory.Exists(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(System.IO.Path.GetDirectoryName(Report)),"work"))||File.Exists(Report))return;if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=Run;return;}try{
 if(EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.delayCall+=Run;return;}var previous=SceneManager.GetActiveScene();if(previous.isDirty)EditorSceneManager.SaveScene(previous);
 const string path="Assets/Scenes/VenusInteriores/Venus_Laboratorio.unity";File.Copy(path,"C:/Users/49958944898/Documents/Codex/2026-10-23/na-x20/work/Laboratorio-antes-charada.unity",true);
 var s=EditorSceneManager.OpenScene(path,OpenSceneMode.Single);if(s.GetRootGameObjects().Any(g=>g.name=="Enigma - Protocolo da amostra"))throw new Exception("Desafio já existe.");
 RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.14f,.20f,.29f);RenderSettings.fog=false;
 foreach(var l in s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Light>())){l.color=new Color(.4f,.7f,1);l.intensity*=.65f;}
 var root=new GameObject("Enigma - Protocolo da amostra");var puzzle=root.AddComponent<VenusLabRiddle>();puzzle.stations=new Transform[3];puzzle.indicators=new Renderer[3];puzzle.lamps=new Light[3];
 var blue=Mat("Enigma - azul",new Color(.05f,.45f,.8f));var amber=Mat("Enigma - ambar",new Color(.85f,.32f,.035f));var mint=Mat("Enigma - menta",new Color(.04f,.65f,.48f));
 var positions=new[]{new Vector3(-8,1.7f,-1),new Vector3(8,1.7f,6),new Vector3(-8,1.7f,13)};
 var names=new[]{"AQUECEDOR","FILTRO","RESFRIADOR"};var hints=new[]{"O calor desperta a reação.","Remova as impurezas antes de reagir.","O frio encerra e estabiliza."};
 for(int i=0;i<3;i++){var g=GameObject.CreatePrimitive(PrimitiveType.Cylinder);g.name="Terminal - "+names[i];g.transform.SetParent(root.transform);g.transform.position=positions[i];g.transform.localScale=new Vector3(.8f,1.7f,.8f);g.GetComponent<Renderer>().sharedMaterial=i==0?amber:i==1?mint:blue;puzzle.stations[i]=g.transform;puzzle.indicators[i]=g.GetComponent<Renderer>();Label(root.transform,names[i]+"\n"+hints[i],positions[i]+Vector3.up*2.7f,2.7f,8);var lamp=new GameObject("Luz de investigação - "+names[i]).AddComponent<Light>();lamp.transform.SetParent(root.transform);lamp.transform.position=positions[i]+Vector3.up*3;lamp.type=LightType.Point;lamp.range=13;lamp.intensity=4;lamp.color=i==0?new Color(1,.55f,.2f):new Color(.25f,.7f,1);puzzle.lamps[i]=lamp;}
 Label(root.transform,"PROTOCOLO DA AMOSTRA\nInvestigue as bancadas. Ative os terminais com E.",new Vector3(0,4,-5),3,16);
 Label(root.transform,VenusLabRiddle.Clue,new Vector3(0,5,20),2.8f,25);
 var sample=s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>()).First(t=>t.name=="Amostra energetica");puzzle.reward=sample;Label(root.transform,"AMOSTRA INSTÁVEL\nComplete as três etapas",new Vector3(0,6,9),3,13);
 // Exercise the actual gameplay state transitions without leaving test state in the scene.
 if(puzzle.Activate(0)||puzzle.progress!=0||puzzle.mistakes!=1)throw new Exception("Falha na reinicialização");if(!puzzle.Activate(1)||!puzzle.Activate(0)||!puzzle.Activate(2)||!puzzle.solved)throw new Exception("Falha na sequência");
 puzzle.progress=0;puzzle.mistakes=0;puzzle.solved=false;puzzle.collected=false;foreach(var r in puzzle.indicators)r.SetPropertyBlock(null);puzzle.lamps[0].color=new Color(1,.55f,.2f);puzzle.lamps[1].color=puzzle.lamps[2].color=new Color(.25f,.7f,1);
 AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(s);EditorSceneManager.SaveScene(s);Selection.activeGameObject=root;if(SceneView.lastActiveSceneView)SceneView.lastActiveSceneView.LookAt(new Vector3(0,2,5),Quaternion.Euler(35,0,0),28,true);
 File.WriteAllText(Report,"OK: laboratório com iluminação fria e destaques âmbar; charada ambiental; 3 terminais por E/X; erros reiniciam; filtro > aquecedor > resfriador estabiliza a amostra; coleta central e pontuação; conclusão salva em VenusLaboratorioConcluido. Testes da sequência correta e incorreta passaram. Cena salva.");
 }catch(Exception e){File.WriteAllText(Report,"FALHA: "+e);Debug.LogException(e);}}
}
