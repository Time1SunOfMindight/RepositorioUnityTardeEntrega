using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using UnityEngine;
using UnityEditor;
[InitializeOnLoad]
public static class SolMixamoExport{
 static SolMixamoExport(){EditorApplication.update+=Poll;}
 static void Poll(){if(!File.Exists("Logs/Sol.export")||EditorApplication.isCompiling||EditorApplication.isUpdating)return;File.Delete("Logs/Sol.export");try{Export();}catch(Exception e){File.WriteAllText("Logs/Sol-export.txt",e.ToString());}}
 static string F(float v)=>v.ToString("R",CultureInfo.InvariantCulture);
 static string Name(string s)=>s.Replace(":","_").Replace(" ","_").Replace("/","_");
 static void Export(){var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/02 - CENARIOS/Player/Sol/Sol.fbx");var root=UnityEngine.Object.Instantiate(source);root.transform.position=Vector3.zero;root.transform.rotation=Quaternion.identity;var renderers=root.GetComponentsInChildren<MeshRenderer>(true).Where(r=>!(r.bounds.center.y<.5f&&r.bounds.center.x>1.2f)).ToArray();var bounds=renderers.First(r=>r.name=="Cube").bounds;float scale=1.8f/bounds.size.y;var obj=new StringBuilder("mtllib Sol.mtl\n");var mtl=new StringBuilder();int offset=1;
 foreach(var mat in renderers.SelectMany(r=>r.sharedMaterials).Where(m=>m!=null).Distinct()){Color c=mat.HasProperty("_BaseColor")?mat.GetColor("_BaseColor"):Color.white;mtl.AppendLine("newmtl "+Name(mat.name));mtl.AppendLine("Kd "+F(c.r)+" "+F(c.g)+" "+F(c.b));mtl.AppendLine("d 1\nillum 2");}
 foreach(var r in renderers){var f=r.GetComponent<MeshFilter>();if(f==null||f.sharedMesh==null)continue;var mesh=f.sharedMesh;var vv=mesh.vertices;var uv=mesh.uv;obj.AppendLine("o "+Name(r.name));for(int i=0;i<vv.Length;i++){var p=(f.transform.TransformPoint(vv[i])-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z))*scale;obj.AppendLine("v "+F(-p.x)+" "+F(p.y)+" "+F(p.z));}for(int i=0;i<vv.Length;i++){var p=uv.Length==vv.Length?uv[i]:Vector2.zero;obj.AppendLine("vt "+F(p.x)+" "+F(p.y));}for(int s=0;s<mesh.subMeshCount;s++){obj.AppendLine("usemtl "+Name(r.sharedMaterials[Mathf.Min(s,r.sharedMaterials.Length-1)].name));var ids=mesh.GetTriangles(s);for(int i=0;i<ids.Length;i+=3){int a=offset+ids[i],b=offset+ids[i+2],c=offset+ids[i+1];obj.AppendLine("f "+a+"/"+a+" "+b+"/"+b+" "+c+"/"+c);}}offset+=vv.Length;}
 string folder="C:/Users/49958944898/Documents/Codex/2026-10-20/ent/work/mixamo-sol";Directory.CreateDirectory(folder);File.WriteAllText(folder+"/Sol.obj",obj.ToString());File.WriteAllText(folder+"/Sol.mtl",mtl.ToString());UnityEngine.Object.DestroyImmediate(root);File.WriteAllText("Logs/Sol-export.txt","SUCCESS: geometria limpa exportada para OBJ, sem auxiliares soltos.");}
}
