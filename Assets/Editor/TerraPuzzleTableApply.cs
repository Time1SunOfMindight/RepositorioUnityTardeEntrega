using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class TerraPuzzleTableApply
{
    const string ScenePath="Assets/Scenes/TerraCorrigida.unity";
    const string Request="Assets/Editor/TerraPuzzleTableApply.request";
    const string Materials="Assets/03 - SISTEMA/Scripts/TerraPuzzleMaterials";
    static TerraPuzzleTableApply(){EditorApplication.update+=Poll;}
    static double nextPoll;
    static void Poll(){if(EditorApplication.timeSinceStartup<nextPoll)return;nextPoll=EditorApplication.timeSinceStartup+.5;if(!File.Exists(Request)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;File.Delete(Request);try{Apply();}catch(System.Exception e){File.WriteAllText("Logs/TerraPuzzleTableApply-error.txt",e.ToString());Debug.LogException(e);}}
    public static void Apply()
    {
        var prior=SceneManager.GetActiveScene();var scene=SceneManager.GetSceneByPath(ScenePath);bool opened=!scene.isLoaded;if(opened)scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);SceneManager.SetActiveScene(scene);
        var transforms=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Where(t=>t&&t.gameObject.scene==scene).ToArray();
        var oldGroups=transforms.Where(t=>t.name.StartsWith("04 - DESAFIOS E PORTOES / TerraCorrigida")).Select(t=>t.gameObject).Distinct().ToArray();
        foreach(var old in oldGroups)if(old)Object.DestroyImmediate(old);
        transforms=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Where(t=>t&&t.gameObject.scene==scene).ToArray();
        foreach(var old in transforms.Where(t=>t.name=="Mesa química / plataforma 1"||t.name=="Mesa molecular / TerraCorrigida").Select(t=>t.gameObject).Distinct().ToArray())if(old)Object.DestroyImmediate(old);
        transforms=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Where(t=>t&&t.gameObject.scene==scene).ToArray();
        var platformTransform=transforms.FirstOrDefault(t=>t.name.ToLowerInvariant().Contains("purificador.fbx"));
        Vector3 circleCenter=platformTransform?platformTransform.position:new Vector3(0,.016965866f,0);
        float circleYaw=platformTransform?platformTransform.eulerAngles.y:0f;
        Directory.CreateDirectory(Materials);AssetDatabase.Refresh();
        Material stone=Mat("Basalto",new Color(.14f,.17f,.17f),.12f,.18f),green=Mat("Verde-musgo",new Color(.27f,.37f,.21f),.04f,.1f),edge=Mat("Veio-mineral",new Color(.48f,.58f,.34f),.18f,.24f),cyan=Mat("Molecula-turquesa",new Color(.18f,.85f,.73f),.08f,.2f,new Color(.04f,.32f,.22f)),lime=Mat("Molecula-lima",new Color(.7f,.88f,.35f),.05f,.15f,new Color(.24f,.3f,.05f)),ivory=Mat("Molecula-marfim",new Color(.87f,.79f,.57f),.04f,.12f,new Color(.18f,.12f,.03f));
        var table=new GameObject("Mesa química / plataforma 1");SceneManager.MoveGameObjectToScene(table,scene);table.transform.position=circleCenter+Vector3.up*.08f;table.transform.rotation=Quaternion.Euler(0,circleYaw,0);
        Disc(table.transform,"Base de basalto",2.8f,.34f,.18f,stone);Disc(table.transform,"Aro de musgo",2.72f,.07f,.39f,green);Disc(table.transform,"Coluna de pedra",.55f,1.58f,1.22f,stone);Disc(table.transform,"Tampo de basalto",4.65f,.34f,2.17f,stone);Disc(table.transform,"Borda verde",4.5f,.07f,2.38f,green);Disc(table.transform,"Superfície mineral",4.26f,.06f,2.43f,edge);Disc(table.transform,"Centro escuro",3.84f,.035f,2.48f,stone);
        var floaters=new Transform[3];floaters[0]=Molecule(table.transform,"Assinatura central",new Vector3(0,3.55f,0),.8f,cyan,lime,ivory);floaters[1]=Molecule(table.transform,"Assinatura H2O",new Vector3(-1.18f,3.3f,.18f),.56f,lime,cyan,ivory);floaters[2]=Molecule(table.transform,"Assinatura CO2",new Vector3(1.17f,3.42f,-.2f),.6f,ivory,lime,cyan);
        var lg=new GameObject("Luz de proximidade");lg.transform.SetParent(table.transform,false);lg.transform.localPosition=new Vector3(0,3.4f,0);var light=lg.AddComponent<Light>();light.type=LightType.Point;light.range=9;light.color=new Color(.38f,1f,.68f);light.intensity=.08f;light.shadows=LightShadows.None;
        var puzzle=table.AddComponent<TerraSimpleChemistryPuzzle>();puzzle.molecules=floaters;puzzle.activationLight=light;puzzle.interactionDistance=5f;
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        SceneManager.SetActiveScene(scene);
        File.WriteAllText("Logs/TerraPuzzleTableApply-report.txt","SUCCESS\nRemovido o grupo copiado da fase antiga da TerraCorrigida. Ficou apenas a mesa no centro do círculo e um puzzle químico próprio: 3 rodadas, assinatura + canal, limite de 120 s. A cena TerraCorrigida permanece ativa no editor.\n");Debug.Log("TerraCorrigida: grupo extra removido; mesa e puzzle químico curto salvos no círculo.");
    }
    static Material Mat(string name,Color color,float metallic,float smooth,Color? emission=null){string path=Materials+"/TerraPuzzle-"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(!m){var s=Shader.Find("Universal Render Pipeline/Lit");if(!s)s=Shader.Find("Standard");m=new Material(s){name=name};AssetDatabase.CreateAsset(m,path);}if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",color);if(m.HasProperty("_Color"))m.SetColor("_Color",color);if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",metallic);if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",smooth);if(emission.HasValue&&m.HasProperty("_EmissionColor")){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",emission.Value);}EditorUtility.SetDirty(m);return m;}
    static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
    static GameObject Primitive(string name,PrimitiveType type,Transform parent,Vector3 pos,Vector3 size,Material mat){var g=GameObject.CreatePrimitive(type);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.transform.localScale=size;var c=g.GetComponent<Collider>();if(c)Object.DestroyImmediate(c);var r=g.GetComponent<Renderer>();if(r)r.sharedMaterial=mat;return g;}
    static void Disc(Transform p,string n,float d,float h,float y,Material m)=>Primitive(n,PrimitiveType.Cylinder,p,P(0,y,0),P(d/2,h/2,d/2),m);
    static Transform Molecule(Transform p,string name,Vector3 pos,float size,Material core,Material electron,Material bond){var g=new GameObject(name);g.transform.SetParent(p,false);g.transform.localPosition=pos;float d=size*.58f;Primitive("Núcleo",PrimitiveType.Sphere,g.transform,Vector3.zero,Vector3.one*d,core);Vector3[] atoms={new Vector3(size*.44f,0,0),new Vector3(-size*.22f,size*.31f,size*.2f),new Vector3(-size*.12f,-size*.23f,-size*.34f)};for(int i=0;i<atoms.Length;i++){var link=Primitive("Ligação",PrimitiveType.Cylinder,g.transform,atoms[i]*.5f,new Vector3(size*.07f,atoms[i].magnitude*.5f,size*.07f),bond);link.transform.localRotation=Quaternion.FromToRotation(Vector3.up,atoms[i].normalized);Primitive("Átomo",PrimitiveType.Sphere,g.transform,atoms[i],Vector3.one*(size*.22f),i==0?electron:core);}return g.transform;}
}
