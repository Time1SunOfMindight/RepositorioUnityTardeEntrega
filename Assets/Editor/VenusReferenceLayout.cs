using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class VenusReferenceLayout
{
    const string Folder = "Assets/02 - CENARIOS/Venus/LayoutReferencia";
    static Transform root;
    static Material stone, sides, dark, trim, copper;
    struct Island
    {
        public Vector3 center;
        public float width, depth, top;
        public Island(float x, float z, float w, float d, float y) { center = new Vector3(x, y, z); width = w; depth = d; top = y; }
    }
    [MenuItem("Tools/Venus/Montar fase conforme referencia")]
    public static void Build()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.name != "FaseVenus") throw new InvalidOperationException("Abra FaseVenus.");
        if (scene.GetRootGameObjects().Any(g => g.name == "Venus - Layout da referencia")) throw new InvalidOperationException("Layout ja criado.");
        var hub = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshRenderer>()).Single(r => r.name.StartsWith("BLOC", StringComparison.Ordinal));
        var scenario = hub.transform.parent;
        var factory = scenario.GetComponentsInChildren<MeshRenderer>().Single(r => r.name.StartsWith("Factory:"));
        var fortress = scenario.GetComponentsInChildren<MeshRenderer>().Single(r => r.name.StartsWith("Masmorra:"));
        var mine = scenario.GetComponentsInChildren<MeshRenderer>().Single(r => r.name == "tunnel");
        var towers = scene.GetRootGameObjects().Single(g => g.name == "Torres atualizadas");
        var centralTower = towers.transform.Find("Torre central - novo modelo");
        if (!centralTower) throw new InvalidOperationException("Torre central nao encontrada.");
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/02 - CENARIOS/Venus", "LayoutReferencia");
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Montar layout de Venus conforme referencia");
        root = new GameObject("Venus - Layout da referencia").transform;
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Criar layout Venus");
        stone = Mat("Rocha - superficie", new Color(.52f, .34f, .20f));
        sides = Mat("Rocha - laterais", new Color(.29f, .18f, .105f));
        dark = Mat("Estruturas - grafite", new Color(.105f, .13f, .145f));
        trim = Mat("Estruturas - concreto claro", new Color(.53f, .57f, .53f));
        copper = Mat("Detalhes - cobre", new Color(.63f, .31f, .10f));
        var center = new Island(0, 0, 40, 36, 5);
        var mineIsland = new Island(-47, 35, 35, 31, 5);
        var powerIsland = new Island(47, 35, 35, 31, 5);
        var labIsland = new Island(-47, -34, 35, 32, 5);
        var fortIsland = new Island(47, -34, 35, 32, 5);
        var entry = new Island(0, -58, 24, 27, 2);
        Platform("01 - Torre central", center, 5);
        Platform("02 - Mina", mineIsland, 5);
        Platform("03 - Usina", powerIsland, 5);
        var labRoot = Platform("04 - Laboratorio", labIsland, 5);
        Platform("05 - Fortaleza", fortIsland, 5);
        var entryRoot = Platform("00 - Inicio", entry, 3);
        Bridge("Ponte - Mina", center, mineIsland);
        Bridge("Ponte - Usina", center, powerIsland);
        Bridge("Ponte - Laboratorio", center, labIsland);
        Bridge("Ponte - Fortaleza", center, fortIsland);
        Entrance(center, entry);
        Place(centralTower, new Vector3(0, 5, 2), 13, 34, true);
        foreach (var renderer in centralTower.GetComponentsInChildren<MeshRenderer>())
        {
            Undo.RecordObject(renderer, "Material legivel da torre central");
            renderer.sharedMaterials = renderer.sharedMaterials.Select(m => dark).ToArray();
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }
        Place(factory.transform, new Vector3(47, 5, 37), 24, 22, false);
        Place(fortress.transform, new Vector3(47, 5, -35), 25, 18, false);
        Place(mine.transform, new Vector3(-47, 5, 39), 15, 10, false);
        Mining(mineIsland);
        Laboratory(labRoot, labIsland);
        Flag(entryRoot, new Vector3(4, 2, -57));
        // Old platforms and bridges remain recoverable through Undo and the backup.
        foreach (Transform child in scenario)
        {
            string n = child.name;
            if (n.StartsWith("BLOC") || n.StartsWith("bloquinhos_legais") || n == "pCube1" || n == "pCube2" || n == "pCube3") Deactivate(child.gameObject);
        }
        foreach (Transform child in towers.transform) if (child != centralTower) Deactivate(child.gameObject);
        var oldBridges = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Pontes - Gameplay Venus");
        if (oldBridges) Deactivate(oldBridges);
        var ground = scenario.Find("pPlane1");
        if (ground) { Undo.RecordObject(ground, "Rebaixar terreno de fundo"); ground.position += Vector3.down * 9; PrefabUtility.RecordPrefabInstancePropertyModifications(ground); }
        var player = scene.GetRootGameObjects().FirstOrDefault(g => g.name.StartsWith("Player /"));
        if (player)
        {
            Undo.RecordObject(player.transform, "Inicio do jogador");
            var controller = player.GetComponentInChildren<CharacterController>();
            bool wasEnabled = controller && controller.enabled;
            if (controller) controller.enabled = false;
            var playerRenderers = player.GetComponentsInChildren<Renderer>();
            float feet = playerRenderers.Length > 0 ? playerRenderers.Min(r => r.bounds.min.y) : player.transform.position.y;
            float pivotHeight = player.transform.position.y - feet;
            player.transform.position = new Vector3(-2, 2.15f + Mathf.Max(0, pivotHeight), -61);
            player.transform.rotation = Quaternion.identity;
            if (controller) controller.enabled = wasEnabled;
        }
        var portal = scene.GetRootGameObjects().FirstOrDefault(g => g.name.StartsWith("Portal /"));
        if (portal)
        {
            Undo.RecordObject(portal.transform, "Portal na area de inicio");
            var rr = portal.GetComponentsInChildren<Renderer>();
            float lowest = rr.Length > 0 ? rr.Min(r => r.bounds.min.y) : portal.transform.position.y;
            float offset = portal.transform.position.y - lowest;
            portal.transform.position = new Vector3(-7, 2.1f + Mathf.Max(0, offset), -63);
        }
        Physics.SyncTransforms();
        Undo.CollapseUndoOperations(group);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = root.gameObject;
        if (SceneView.lastActiveSceneView)
            SceneView.lastActiveSceneView.LookAt(new Vector3(0, 4, -8), Quaternion.Euler(48, 0, 0), 95, true);
        Debug.Log("Layout referencia Venus salvo: centro + Mina/Usina/Laboratorio/Fortaleza, quatro pontes de 8 m, escada de acesso e inicio frontal.");
    }
    static void Deactivate(GameObject obj) { Undo.RecordObject(obj, "Desativar layout anterior"); obj.SetActive(false); PrefabUtility.RecordPrefabInstancePropertyModifications(obj); }
    static Material Mat(string name, Color color)
    {
        string path = Folder + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", color); m.SetFloat("_Smoothness", .12f); EditorUtility.SetDirty(m); return m;
    }
    static Vector2[] Outline(float width, float depth)
    {
        float x = width / 2, z = depth / 2, cut = Mathf.Min(width, depth) * .22f;
        return new[] { new Vector2(-x+cut,-z), new Vector2(x-cut,-z), new Vector2(x,-z+cut), new Vector2(x,z-cut), new Vector2(x-cut,z), new Vector2(-x+cut,z), new Vector2(-x,z-cut), new Vector2(-x,-z+cut) };
    }
    static Transform Platform(string name, Island island, float thickness)
    {
        var obj = new GameObject(name); obj.transform.SetParent(root, false); obj.transform.position = island.center;
        var polygon = Outline(island.width, island.depth);
        var vertices = new Vector3[18]; vertices[0] = Vector3.zero; vertices[9] = Vector3.down * thickness;
        for (int i = 0; i < 8; i++) { vertices[i+1] = new Vector3(polygon[i].x,0,polygon[i].y); vertices[i+10] = vertices[i+1] + Vector3.down*thickness; }
        var top = new System.Collections.Generic.List<int>(); var side = new System.Collections.Generic.List<int>();
        for (int i = 0; i < 8; i++)
        {
            int a=i+1, b=(i+1)%8+1;
            top.AddRange(new[] {0,b,a});
            side.AddRange(new[] {a,b,b+9,a,b+9,a+9,9,a+9,b+9});
        }
        var mesh = new Mesh {name=name}; mesh.vertices=vertices; mesh.subMeshCount=2; mesh.SetTriangles(top,0); mesh.SetTriangles(side,1);
        mesh.uv=vertices.Select(v=>new Vector2(v.x*.15f,v.z*.15f)).ToArray(); mesh.RecalculateNormals(); mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, Folder + "/" + name + ".asset");
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        obj.AddComponent<MeshRenderer>().sharedMaterials=new[] {stone,sides};
        obj.AddComponent<MeshCollider>().sharedMesh=mesh;
        obj.isStatic=true; return obj.transform;
    }
    static float Cross(Vector2 a, Vector2 b) { return a.x*b.y-a.y*b.x; }
    static Vector3 Edge(Island island, Vector3 dir)
    {
        var d=new Vector2(dir.x,dir.z).normalized; var poly=Outline(island.width,island.depth); float closest=float.PositiveInfinity;
        for(int i=0;i<8;i++) {var a=poly[i]; var e=poly[(i+1)%8]-a; float den=Cross(d,e); if(Mathf.Abs(den)<.0001f) continue; float t=Cross(a,e)/den, u=Cross(a,d)/den; if(t>0 && u>=0 && u<=1) closest=Mathf.Min(closest,t);}
        return island.center+new Vector3(d.x,0,d.y)*(closest-.7f);
    }
    static void Bridge(string name, Island a, Island b)
    {
        var dir=(b.center-a.center).normalized; Vector3 from=Edge(a,dir), to=Edge(b,-dir);
        var bridge=new GameObject(name).transform; bridge.SetParent(root,false); bridge.position=(from+to)*.5f; bridge.rotation=Quaternion.LookRotation(to-from);
        float length=Vector3.Distance(from,to);
        Box(bridge,"Passagem 8m",new Vector3(0,-.55f,0),new Vector3(8,1.1f,length),stone);
        for(int sign=-1;sign<=1;sign+=2)
        {
            Box(bridge,"Borda de seguranca",new Vector3(sign*3.85f,.28f,0),new Vector3(.3f,.56f,length),sides);
            Box(bridge,"Faixa de cobre",new Vector3(sign*3.45f,.015f,0),new Vector3(.14f,.03f,length),copper);
        }
    }
    static void Entrance(Island center, Island entry)
    {
        float start=entry.center.z+entry.depth*.5f-.5f, end=-center.depth*.5f+.5f;
        int count=15; float run=(end-start)/count;
        var stairs=new GameObject("Escadaria - Inicio para Torre").transform; stairs.SetParent(root,false);
        for(int i=0;i<count;i++) {float y=Mathf.Lerp(entry.top,center.top,(i+1f)/count); Box(stairs,"Degrau "+(i+1),new Vector3(0,(entry.top+y)*.5f-.15f,start+(i+.5f)*run),new Vector3(9,y-entry.top+.3f,run+.04f),stone);}
        // A continuous invisible ramp lets the character traverse the visual steps smoothly.
        var ramp=new GameObject("Colisao continua da escada"); ramp.transform.SetParent(stairs,false);
        float dz=end-start, dy=center.top-entry.top;
        ramp.transform.position=new Vector3(0,(entry.top+center.top)*.5f-.12f,(start+end)*.5f);
        ramp.transform.rotation=Quaternion.LookRotation(new Vector3(0,dy,dz));
        ramp.AddComponent<BoxCollider>().size=new Vector3(8.9f,.22f,new Vector2(dy,dz).magnitude+.3f);
        for(int sign=-1;sign<=1;sign+=2)
        { var rail=Box(stairs,"Mureta da escadaria",new Vector3(sign*4.65f,(entry.top+center.top)*.5f+.4f,(start+end)*.5f),new Vector3(.3f,1.2f,new Vector2(dy,dz).magnitude),sides); rail.rotation=ramp.transform.rotation; }
    }
    static void Place(Transform obj, Vector3 basePoint, float maxWidth, float maxHeight, bool exactHeight)
    {
        Undo.RecordObject(obj,"Reposicionar estrutura para referencia");
        var renderers=obj.GetComponentsInChildren<MeshRenderer>(); var before=BoundsOf(renderers);
        float factor=exactHeight?maxHeight/before.size.y:Mathf.Min(maxWidth/Mathf.Max(before.size.x,before.size.z),maxHeight/before.size.y);
        obj.localScale*=factor;
        var after=BoundsOf(renderers); obj.position+=new Vector3(basePoint.x-after.center.x,basePoint.y-after.min.y,basePoint.z-after.center.z);
        PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
    }
    static Bounds BoundsOf(MeshRenderer[] renderers)
    {
        Bounds result=default; bool first=true;
        foreach(var r in renderers)
        {var filter=r.GetComponent<MeshFilter>(); if(!filter || !filter.sharedMesh) continue; var b=filter.sharedMesh.bounds;
            for(int x=-1;x<=1;x+=2) for(int y=-1;y<=1;y+=2) for(int z=-1;z<=1;z+=2) {var p=r.transform.TransformPoint(b.center+Vector3.Scale(b.extents,new Vector3(x,y,z))); if(first){result=new Bounds(p,Vector3.zero);first=false;}else result.Encapsulate(p);}}
        return result;
    }
    static Transform Box(Transform parent,string name,Vector3 position,Vector3 scale,Material material)
    {var obj=GameObject.CreatePrimitive(PrimitiveType.Cube); obj.name=name; obj.transform.SetParent(parent,false);obj.transform.localPosition=position;obj.transform.localScale=scale;obj.GetComponent<MeshRenderer>().sharedMaterial=material;obj.isStatic=true;return obj.transform;}
    static Transform Cylinder(Transform parent,string name,Vector3 position,Vector3 scale,Material material)
    {var obj=GameObject.CreatePrimitive(PrimitiveType.Cylinder);obj.name=name;obj.transform.SetParent(parent,false);obj.transform.localPosition=position;obj.transform.localScale=scale;obj.GetComponent<MeshRenderer>().sharedMaterial=material;obj.isStatic=true;return obj.transform;}
    static void Mining(Island island)
    {
        var mine=new GameObject("Mina - instalacoes").transform;mine.SetParent(root,false);mine.position=island.center;
        Box(mine,"Deposito de minerio",new Vector3(-8,3,4),new Vector3(7,6,7),dark);
        Box(mine,"Torre de extracao",new Vector3(7,5,6),new Vector3(5,10,5),trim);
        Box(mine,"Caixa de minerio",new Vector3(-9,1.2f,-6),new Vector3(3,2.4f,3),copper);
        Box(mine,"Caixa de ferramentas",new Vector3(8,1.1f,-5),new Vector3(3,2.2f,3),dark);
    }
    static void Laboratory(Transform parent,Island island)
    {
        Cylinder(parent,"Laboratorio - corpo circular",new Vector3(0,2.2f,0),new Vector3(17,2.2f,17),trim);
        Cylinder(parent,"Laboratorio - cobertura",new Vector3(0,4.6f,0),new Vector3(18,.25f,18),dark);
        Cylinder(parent,"Laboratorio - anel cobre",new Vector3(0,3.4f,0),new Vector3(17.2f,.22f,17.2f),copper);
        for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2) Box(parent,"Pilar do laboratorio",new Vector3(x*7.7f,3,z*7.7f),new Vector3(1.5f,6,1.5f),dark);
        Box(parent,"Entrada do laboratorio",new Vector3(7.8f,1.7f,0),new Vector3(1,3.4f,3.5f),dark);
        Cylinder(parent,"Tanque auxiliar",new Vector3(-9,2.8f,9),new Vector3(3.3f,2.8f,3.3f),copper);
        Box(parent,"Modulo de pesquisa",new Vector3(0,1.7f,11),new Vector3(5,3.4f,3),dark);
    }
    static void Flag(Transform parent,Vector3 position)
    {
        var mark=new GameObject("Inicio - bandeira").transform;mark.SetParent(root,false);mark.position=position;
        Cylinder(mark,"Mastro",new Vector3(0,2,0),new Vector3(.12f,2,.12f),trim);
        Box(mark,"Bandeira",new Vector3(1.1f,3.4f,0),new Vector3(2.2f,1.2f,.08f),copper);
        var spawn=new GameObject("Ponto inicial do jogador");spawn.transform.SetParent(parent,false);spawn.transform.position=new Vector3(-2,2.15f,-61);
    }
}
