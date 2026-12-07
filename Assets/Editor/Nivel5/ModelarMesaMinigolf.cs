using System.Collections.Generic;
using QuestBilliards.Fisica;
using QuestBilliards.ReglasJuego;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Recursos originales construidos con mallas y primitivas de Unity.
public static class ModelarMesaMinigolf
{
    private const string Raiz = "Assets/Models/Nivel5Minigolf";
    private static Material pano, madera, banda, laton, obstaculo, negro, rojo;
    private static PhysicsMaterial contactoPano, contactoBanda;

    [MenuItem("Billar/Modelar nivel 5 Minigolf")]
    public static void Crear()
    {
        if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Sal de Play antes de modelar.");
        foreach (string carpeta in new[] {"Mallas", "Materiales", "Prefabs"}) System.IO.Directory.CreateDirectory(Raiz + "/" + carpeta);
        AssetDatabase.Refresh();
        var anterior = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var temporal = UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Additive);
        UnityEngine.SceneManagement.SceneManager.SetActiveScene(temporal);
        try
        {
            pano = Material("Pano", new Color(0.035f, 0.25f, 0.17f));
            madera = Material("Madera", new Color(0.19f, 0.065f, 0.025f));
            banda = Material("Bandas", new Color(0.025f, 0.13f, 0.095f));
            laton = Material("Laton", new Color(0.65f, 0.44f, 0.13f));
            obstaculo = Material("Obstaculos", new Color(0.18f, 0.24f, 0.29f));
            negro = Material("InteriorHueco", new Color(0.009f, 0.012f, 0.01f));
            rojo = Material("ObjetivoCerrado", new Color(0.55f, 0.08f, 0.07f));
            contactoPano = Contacto("Pano", 0.10f, 0.15f, 0f, PhysicsMaterialCombine.Minimum);
            contactoBanda = Contacto("Rebote", 0.08f, 0.08f, 0.82f, PhysicsMaterialCombine.Maximum);
            for (int i = 0; i < 3; i++) Construir((BilliardsDifficulty)i);
            AssetDatabase.SaveAssets();
        }
        finally
        {
            UnityEditor.SceneManagement.EditorSceneManager.CloseScene(temporal, true);
            UnityEngine.SceneManagement.SceneManager.SetActiveScene(anterior);
        }
    }

    private static void Construir(BilliardsDifficulty dificultad)
    {
        string nombre = "MesaMinigolf_" + dificultad;
        var root = new GameObject(nombre);
        var mesa = root.AddComponent<MesaNivel>();
        var reto = root.AddComponent<RetoMinigolf>();
        var cuerpo = Grupo(root.transform, "CuerpoYPano");
        var bandas = Grupo(root.transform, "BandasYMarco");
        var obstaculos = Grupo(root.transform, "Obstaculos");
        var patas = Grupo(root.transform, "Patas");
        var hueco = Grupo(root.transform, "HuecoCentral");
        float radio = PocketDifficultyController.RadiusFor(dificultad);
        var surface = Malla(cuerpo, "PanoPlano", Guardar(Pano(radio), nombre + "_Pano"), pano, contactoPano);
        mesa.superficie = surface.GetComponent<MeshCollider>();
        Cubo(cuerpo, "Base", new Vector3(0,0.60f,0), new Vector3(1.57f,0.28f,2.41f), madera);
        var solidos = new List<Collider>();
        for (int signo = -1; signo <= 1; signo += 2)
        {
            solidos.Add(Cubo(bandas,"BandaLateral",new Vector3(signo*0.74f,0.81f,0),new Vector3(0.08f,0.08f,2.4f),banda));
            solidos.Add(Cubo(bandas,"BandaFondo",new Vector3(0,0.81f,signo*1.16f),new Vector3(1.4f,0.08f,0.08f),banda));
            Cubo(bandas,"MarcoLateral",new Vector3(signo*0.79f,0.80f,0),new Vector3(0.025f,0.035f,2.42f),laton);
            Cubo(bandas,"MarcoFondo",new Vector3(0,0.80f,signo*1.21f),new Vector3(1.6f,0.035f,0.025f),laton);
            for (int z = -1; z <= 1; z += 2)
                Cubo(patas,"Pata",new Vector3(signo*0.58f,0.23f,z*0.98f),new Vector3(0.14f,0.46f,0.14f),madera);
        }

        // Las barreras dejan pasos de más de un diámetro de bola en ambos laterales.
        solidos.Add(Cubo(obstaculos,"BloqueCuadrado",new Vector3(0.36f,0.88f,-0.10f),new Vector3(0.25f,0.20f,0.25f),obstaculo));
        solidos.Add(Cubo(obstaculos,"BarreraZigzagA",new Vector3(-0.11f,0.85f,-0.42f),new Vector3(0.52f,0.14f,0.13f),obstaculo));
        solidos.Add(Cubo(obstaculos,"BarreraZigzagB",new Vector3(-0.32f,0.85f,0.38f),new Vector3(0.13f,0.14f,0.52f),obstaculo));
        Cubo(obstaculos,"RemateBloque",new Vector3(0.36f,0.984f,-0.10f),new Vector3(0.26f,0.008f,0.26f),laton);
        foreach (float x in new[] {-0.40f,0.40f})
        {
            var poste = GameObject.CreatePrimitive(PrimitiveType.Cylinder); poste.name="PosteRebote";
            poste.transform.SetParent(obstaculos,false);poste.transform.localPosition=new Vector3(x,0.85f,0.82f);
            poste.transform.localScale=new Vector3(0.12f,0.07f,0.12f);poste.GetComponent<Renderer>().sharedMaterial=laton;
            poste.GetComponent<Collider>().sharedMaterial=contactoBanda;solidos.Add(poste.GetComponent<Collider>());
        }

        var sensor = new GameObject("SensorObjetivo");sensor.transform.SetParent(hueco,false);sensor.transform.localPosition=Vector3.up*0.78f;
        var trigger=sensor.AddComponent<SphereCollider>();trigger.isTrigger=true;trigger.radius=radio;
        var pocket=sensor.AddComponent<PocketTrigger>();pocket.openingRadius=radio;pocket.surfaceHeight=0.78f;pocket.Bloqueada=true;
        mesa.troneras=new[]{pocket};reto.objetivo=pocket;
        Malla(hueco,"FondoHueco",Guardar(Disco(radio+0.015f,0.49f,0.51f),nombre+"_Fondo"),negro,contactoPano);
        var tapa=Malla(hueco,"TapaObjetivoTresImpactos",Guardar(Disco(radio+0.018f,0.768f,0.78f),nombre+"_Tapa"),rojo,contactoPano);
        tapa.AddComponent<SuperficieRodadura>();reto.tapaObjetivo=tapa;
        Malla(hueco,"AroObjetivo",Guardar(Aro(radio+0.012f),nombre+"_Aro"),laton,null,false);
        for (int i=0;i<20;i++)
        {
            float a=i*Mathf.PI*2/20;var radial=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            var pared=Cubo(hueco,"ParedInteriorHueco",radial*(radio+0.012f)+Vector3.up*0.63f,
                new Vector3(0.012f,0.24f,2*(radio+0.012f)*Mathf.Tan(Mathf.PI/20)+0.002f),negro);
            pared.transform.localRotation=Quaternion.LookRotation(Vector3.Cross(radial,Vector3.up));
        }
        solidos.Add(Cubo(hueco,"MastilBandera",new Vector3(0.16f,0.94f,0),new Vector3(0.012f,0.32f,0.012f),laton));
        var flag=new Mesh();flag.vertices=new[]{new Vector3(0.166f,1.10f,0),new Vector3(0.36f,1.04f,0),new Vector3(0.166f,0.99f,0)};
        flag.vertices=new[]{new Vector3(0.166f,1.10f,0),new Vector3(0.36f,1.04f,0),new Vector3(0.166f,0.99f,0),new Vector3(0.166f,1.10f,0),new Vector3(0.36f,1.04f,0),new Vector3(0.166f,0.99f,0)};flag.triangles=new[]{0,1,2,3,5,4};flag.RecalculateNormals();flag.RecalculateBounds();
        Malla(hueco,"Bandera",Guardar(flag,nombre+"_Bandera"),rojo,null,false);
        mesa.bandasYObstaculos=solidos.ToArray();
        PrefabUtility.SaveAsPrefabAsset(root,Raiz+"/Prefabs/"+nombre+".prefab");
        Object.DestroyImmediate(root);
    }

    private static Transform Grupo(Transform parent,string nombre)
    {var t=new GameObject(nombre).transform;t.SetParent(parent,false);return t;}
    private static BoxCollider Cubo(Transform parent,string nombre,Vector3 pos,Vector3 escala,Material mat)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=nombre;go.transform.SetParent(parent,false);
        go.transform.localPosition=pos;go.transform.localScale=escala;go.GetComponent<Renderer>().sharedMaterial=mat;
        var collider=go.GetComponent<BoxCollider>();collider.sharedMaterial=contactoBanda;return collider;
    }
    private static GameObject Malla(Transform parent,string nombre,Mesh mesh,Material mat,PhysicsMaterial fisica,bool colision=true)
    {
        var go=new GameObject(nombre);go.transform.SetParent(parent,false);
        go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=mat;
        if(colision){var c=go.AddComponent<MeshCollider>();c.sharedMesh=mesh;c.sharedMaterial=fisica;}
        return go;
    }
    private static Material Material(string nombre,Color color)
    {
        string path=Raiz+"/Materiales/"+nombre+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(mat==null){mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=nombre,color=color};mat.SetFloat("_Smoothness",0.18f);AssetDatabase.CreateAsset(mat,path);}
        return mat;
    }
    private static PhysicsMaterial Contacto(string nombre,float dinamica,float estatica,float rebote,PhysicsMaterialCombine combinacion)
    {
        string path=Raiz+"/Materiales/"+nombre+".physicsMaterial";var mat=AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
        if(mat==null){mat=new PhysicsMaterial(nombre){dynamicFriction=dinamica,staticFriction=estatica,bounciness=rebote,
            bounceCombine=combinacion,frictionCombine=PhysicsMaterialCombine.Average};AssetDatabase.CreateAsset(mat,path);}
        return mat;
    }
    private static Mesh Pano(float radio)
    {
        var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();
        const int nx=140,nz=224;
        for(int x=0;x<nx;x++)for(int z=0;z<nz;z++)
        {
            float x0=-0.70f+x*0.01f,x1=x0+0.01f,z0=-1.12f+z*0.01f,z1=z0+0.01f;
            float dx=Mathf.Clamp(0,x0,x1),dz=Mathf.Clamp(0,z0,z1);
            if(dx*dx+dz*dz<radio*radio)continue;
            int n=v.Count;v.AddRange(new[]{new Vector3(x0,0.78f,z0),new Vector3(x0,0.78f,z1),new Vector3(x1,0.78f,z0),new Vector3(x1,0.78f,z1)});
            uv.AddRange(new[]{new Vector2(x0,z0),new Vector2(x0,z1),new Vector2(x1,z0),new Vector2(x1,z1)});
            t.AddRange(new[]{n,n+1,n+2,n+2,n+1,n+3});
        }
        var mesh=new Mesh{indexFormat=IndexFormat.UInt32};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
    }
    private static Mesh Disco(float radio,float abajo,float arriba)
    {
        var v=new List<Vector3>();var t=new List<int>();
        for(int i=0;i<48;i++)
        {
            float a=i*Mathf.PI*2/48,b=(i+1)*Mathf.PI*2/48;
            var p=new Vector3(Mathf.Cos(a)*radio,0,Mathf.Sin(a)*radio);var q=new Vector3(Mathf.Cos(b)*radio,0,Mathf.Sin(b)*radio);int n=v.Count;
            v.AddRange(new[]{p+Vector3.up*abajo,q+Vector3.up*abajo,p+Vector3.up*arriba,q+Vector3.up*arriba,Vector3.up*arriba,Vector3.up*abajo});
            t.AddRange(new[]{n,n+2,n+1,n+2,n+3,n+1,n+4,n+3,n+2,n+5,n,n+1});
        }
        var mesh=new Mesh();mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
    }
    private static Mesh Aro(float radio)
    {
        var v=new List<Vector3>();var t=new List<int>();
        for(int i=0;i<=64;i++)for(int j=0;j<=8;j++)
        {
            float a=i*Mathf.PI*2/64,b=j*Mathf.PI*2/8,r=radio+Mathf.Cos(b)*0.006f;
            v.Add(new Vector3(Mathf.Cos(a)*r,0.785f+Mathf.Sin(b)*0.006f,Mathf.Sin(a)*r));
            if(i<64&&j<8){int n=i*9+j;t.AddRange(new[]{n,n+1,n+9,n+1,n+10,n+9});}
        }
        var mesh=new Mesh();mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
    }
    private static Mesh Guardar(Mesh mesh,string nombre)
    {
        string path=Raiz+"/Mallas/"+nombre+".asset";mesh.name=nombre;var anterior=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(anterior==null){AssetDatabase.CreateAsset(mesh,path);return mesh;}
        EditorUtility.CopySerialized(mesh,anterior);Object.DestroyImmediate(mesh);return anterior;
    }
}
