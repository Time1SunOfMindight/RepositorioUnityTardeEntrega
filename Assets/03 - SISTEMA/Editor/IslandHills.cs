using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
public static class IslandHills
{
 const string Out="C:/Users/49958944898/Documents/Codex/2026-10-09/co/outputs/";
 const string Folder="Assets/02 - CENARIOS/Terra2/IslandHills";static double ready;
 [InitializeOnLoadMethod]static void Init(){ready=EditorApplication.timeSinceStartup+4;EditorApplication.update+=Poll;}
 static void Poll(){if(!File.Exists("Logs/IslandHills.request")){EditorApplication.update-=Poll;return;}if(Application.isPlaying||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isUpdating||EditorApplication.isCompiling||EditorApplication.timeSinceStartup<ready)return;EditorApplication.update-=Poll;File.Delete("Logs/IslandHills.request");try{Run();}catch(Exception e){File.WriteAllText(Out+"verificacao-morros.txt",e.ToString());Debug.LogException(e);}}
 static Bounds BoundsOf(GameObject g){var rs=g.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;}
 static Material Mat(string name,Color color){var path=Folder+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.04f);EditorUtility.SetDirty(m);return m;}
 static void Preview(GameObject target,string filename,bool close){var bounds=BoundsOf(target);float span=Mathf.Max(bounds.size.x,bounds.size.z);var cam=new GameObject("Temporary hill preview").AddComponent<Camera>();cam.transform.position=bounds.center+(close?new Vector3(-span*.9f,span*.65f,-span*1.1f):new Vector3(-span*.15f,span,-span*.85f));cam.transform.LookAt(bounds.center);cam.fieldOfView=close?42:52;cam.farClipPlane=3000;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=close?new Color(.77f,.84f,.89f):new Color(.29f,.48f,.63f);var fog=RenderSettings.fog;RenderSettings.fog=false;var rt=new RenderTexture(1500,1000,24);cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var img=new Texture2D(1500,1000,TextureFormat.RGB24,false);img.ReadPixels(new Rect(0,0,1500,1000),0,0);img.Apply();File.WriteAllBytes(Out+filename,img.EncodeToPNG());RenderTexture.active=null;cam.targetTexture=null;RenderSettings.fog=fog;UnityEngine.Object.DestroyImmediate(cam.gameObject);UnityEngine.Object.DestroyImmediate(img);UnityEngine.Object.DestroyImmediate(rt);}
 public static void Run(){
  var scene=SceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/FaseTerra2.unity")throw new Exception("Cena incorreta");EditorSceneManager.SaveScene(scene,Out+"FaseTerra2-antes-dos-morros.unity",true);Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
  var materials=new[]{Mat("Grass-Olive",new Color(.43f,.53f,.20f)),Mat("Grass-Light",new Color(.58f,.67f,.28f)),Mat("Grass-Dark",new Color(.33f,.43f,.16f)),Mat("Rock-Beige",new Color(.57f,.52f,.44f)),Mat("Rock-Light",new Color(.69f,.64f,.56f))};
  var root=scene.GetRootGameObjects().First(g=>g.name=="Ilhas de floresta / Low Poly Tree Pack");var random=new System.Random(91026);int islands=0,trees=0,rocks=0;
  foreach(Transform island in root.transform){
   var previous=island.Find("Morro facetado / referencia");if(previous!=null)UnityEngine.Object.DestroyImmediate(previous.gameObject);
   var ground=island.Find("Chao e margem da ilha");float rx=ground.localScale.x*.65f,rz=ground.localScale.z*.63f,h=7+(float)random.NextDouble()*4;var center=new Vector3(ground.localScale.x*.12f,0,ground.localScale.z*.1f);
   var vertices=new List<Vector3>();var indices=Enumerable.Range(0,5).Select(i=>new List<int>()).ToArray();const int sides=12;var rings=new Vector3[3][];float[] radii={1,.65f,.26f};float[] heights={0,.5f,.91f};
   for(int r=0;r<3;r++){rings[r]=new Vector3[sides];for(int i=0;i<sides;i++){float a=i*Mathf.PI*2/sides;float irregular=1+.10f*Mathf.Sin(i*2.1f+islands);rings[r][i]=center+new Vector3(Mathf.Cos(a)*rx*radii[r]*irregular+r*rx*.055f,h*heights[r]+(r==0?0:Mathf.Sin(i*1.8f)*h*.035f),Mathf.Sin(a)*rz*radii[r]*irregular);}}
   void Tri(Vector3 a,Vector3 b,Vector3 c,int material){int n=vertices.Count;vertices.AddRange(new[]{a,b,c});if(Vector3.Cross(b-a,c-a).y<0)indices[material].AddRange(new[]{n,n+2,n+1});else indices[material].AddRange(new[]{n,n+1,n+2});}
   for(int r=0;r<2;r++)for(int i=0;i<sides;i++){int j=(i+1)%sides;int mat=r==0&&i%4==0?3+(i%2):random.Next(3);Tri(rings[r][i],rings[r+1][i],rings[r][j],mat);Tri(rings[r][j],rings[r+1][i],rings[r+1][j],mat);}
   var peak=center+new Vector3(rx*.15f,h,rz*.06f);for(int i=0;i<sides;i++)Tri(rings[2][i],peak,rings[2][(i+1)%sides],random.Next(3));
   var mesh=new Mesh();mesh.name="Hill-"+islands;mesh.SetVertices(vertices);mesh.subMeshCount=5;for(int i=0;i<5;i++)mesh.SetTriangles(indices[i],i);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(Folder+"/Hill-"+islands+".asset"));
   var hill=new GameObject("Morro facetado / referencia",typeof(MeshFilter),typeof(MeshRenderer),typeof(MeshCollider));hill.transform.SetParent(island,false);hill.GetComponent<MeshFilter>().sharedMesh=mesh;hill.GetComponent<MeshRenderer>().sharedMaterials=materials;var collider=hill.GetComponent<MeshCollider>();collider.sharedMesh=mesh;hill.isStatic=true;Physics.SyncTransforms();
   foreach(Transform tree in island.Cast<Transform>().Where(t=>t.name.StartsWith("Arvore do pacote"))){var b=BoundsOf(tree.gameObject);if(collider.Raycast(new Ray(new Vector3(b.center.x,island.position.y+h+10,b.center.z),Vector3.down),out var hit,h+20)){tree.position+=Vector3.up*(hit.point.y-b.min.y);if(Mathf.Abs(BoundsOf(tree.gameObject).min.y-hit.point.y)>.02f)throw new Exception("Arvore sem apoio");}trees++;}
   for(int k=0;k<5;k++){float a=(k*72+islands*21)*Mathf.Deg2Rad;var p=island.position+center+new Vector3(Mathf.Cos(a)*rx*.97f,0,Mathf.Sin(a)*rz*.97f);float y=island.position.y;if(collider.Raycast(new Ray(p+Vector3.up*(h+5),Vector3.down),out var hit,h+10))y=hit.point.y;float scale=1.8f+(float)random.NextDouble()*2;
    var rv=new List<Vector3>();var rt=new List<int>();for(int j=0;j<6;j++){float angle=j*Mathf.PI/3;rv.Add(new Vector3(Mathf.Cos(angle),.35f+Mathf.Sin(j*2)*.13f,Mathf.Sin(angle)));}rv.Add(new Vector3(.15f,1.35f,-.1f));rv.Add(new Vector3(0,-.2f,0));for(int j=0;j<6;j++){int next=(j+1)%6;rt.AddRange(new[]{j,6,next,j,next,7});}
    var flatV=new List<Vector3>();var flatT=new List<int>();foreach(int id in rt){flatT.Add(flatV.Count);flatV.Add(rv[id]);}var rm=new Mesh();rm.name="Rock-"+islands+"-"+k;rm.SetVertices(flatV);rm.SetTriangles(flatT,0);rm.RecalculateNormals();rm.RecalculateBounds();AssetDatabase.CreateAsset(rm,AssetDatabase.GenerateUniqueAssetPath(Folder+"/Rock-"+islands+"-"+k+".asset"));var rock=new GameObject("Pedra facetada "+k,typeof(MeshFilter),typeof(MeshRenderer),typeof(MeshCollider));rock.transform.SetParent(hill.transform,true);rock.transform.position=new Vector3(p.x,y-.1f,p.z);rock.transform.localScale=new Vector3(scale,scale*.7f,scale*.85f);rock.transform.rotation=Quaternion.Euler(0,random.Next(360),0);rock.GetComponent<MeshFilter>().sharedMesh=rm;rock.GetComponent<MeshRenderer>().sharedMaterial=materials[3+k%2];rock.GetComponent<MeshCollider>().sharedMesh=rm;rock.isStatic=true;rocks++;}
   islands++;
  }
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Preview(root,"ilhas-com-morros.png",false);Preview(root.transform.GetChild(0).gameObject,"ilha-com-morro-detalhe.png",true);File.WriteAllText(Out+"verificacao-morros.txt","SUCCESS\n"+islands+" morros facetados com grama, rocha e colisao.\n"+rocks+" pedras decorativas.\n"+trees+" arvores mantidas e ajustadas ao relevo.\nCena salva.");
 }
}
