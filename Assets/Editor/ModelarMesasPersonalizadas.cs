using System.Collections.Generic;
using QuestBilliards.Fisica;
using QuestBilliards.ReglasJuego;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Modelado procedural propio: ninguna malla de las mesas nuevas se descarga de terceros.
public static class ModelarMesasPersonalizadas
{
    private const string Raiz = "Assets/Models/MesasPersonalizadas";
    private const string Carpeta = Raiz + "/Materiales";
    private static string carpetaForma;
    private static string CarpetaMallas => Raiz + "/" + carpetaForma + "/Mallas";
    private static string Prefabs => Raiz + "/" + carpetaForma + "/Prefabs";
    private static Material pano, madera, banda, negro, metal;
    private static PhysicsMaterial rebote;

    [MenuItem("Billar/Modelar mesa redonda y estrella")]
    public static void Crear()
    {
        if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Sal de Play antes de regenerar modelos.");
        var anterior = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var temporal = UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Additive);
        UnityEngine.SceneManagement.SceneManager.SetActiveScene(temporal);
        try { CrearModelos(); }
        finally
        {
            UnityEditor.SceneManagement.EditorSceneManager.CloseScene(temporal, true);
            UnityEngine.SceneManagement.SceneManager.SetActiveScene(anterior);
        }
    }

    private static void CrearModelos()
    {
        System.IO.Directory.CreateDirectory(Carpeta);
        foreach (string forma in new[] { "Redonda", "Estrella" })
        {
            carpetaForma = forma;
            System.IO.Directory.CreateDirectory(Prefabs);
            System.IO.Directory.CreateDirectory(CarpetaMallas);
        }
        AssetDatabase.Refresh();
        pano = Material("Pano", new Color(0.035f, 0.25f, 0.17f));
        madera = Material("Madera", new Color(0.19f, 0.065f, 0.025f));
        banda = Material("Bandas", new Color(0.025f, 0.13f, 0.095f));
        negro = Material("InteriorTronera", new Color(0.012f, 0.013f, 0.012f));
        metal = Material("Laton", new Color(0.65f, 0.44f, 0.13f));
        rebote = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(Carpeta + "/Rebote.physicsMaterial");
        if (rebote == null)
        {
            rebote = new PhysicsMaterial("Rebote") { bounciness = 0.82f, dynamicFriction = 0.08f, staticFriction = 0.08f,
                bounceCombine = PhysicsMaterialCombine.Maximum, frictionCombine = PhysicsMaterialCombine.Minimum };
            AssetDatabase.CreateAsset(rebote, Carpeta + "/Rebote.physicsMaterial");
        }
        for (int dificultad = 0; dificultad < 3; dificultad++)
        {
            Construir(false, (BilliardsDifficulty)dificultad);
            Construir(true, (BilliardsDifficulty)dificultad);
        }
        AssetDatabase.SaveAssets();
    }

    private static Material Material(string nombre, Color color)
    {
        string ruta = Carpeta + "/" + nombre + ".mat";
        var existente = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (existente != null) return existente;
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.name = nombre; material.color = color;
        material.SetFloat("_Smoothness", nombre == "Laton" ? 0.65f : 0.15f);
        AssetDatabase.CreateAsset(material, ruta);
        return material;
    }

    private static void Construir(bool estrella, BilliardsDifficulty dificultad)
    {
        carpetaForma = estrella ? "Estrella" : "Redonda";
        string nombre = (estrella ? "MesaEstrella_" : "MesaRedonda_") + dificultad;
        var root = new GameObject(nombre);
        var mesa = root.AddComponent<MesaNivel>();
        float radio = PocketDifficultyController.RadiusFor(dificultad);
        var contorno = new List<Vector3>();
        if (!estrella)
            for (int i = 0; i < 128; i++)
            { float a = i * Mathf.PI * 2 / 128; contorno.Add(new Vector3(Mathf.Cos(a) * 0.92f, 0, Mathf.Sin(a) * 0.92f)); }
        else for (int i = 0; i < 10; i++)
        {
            float a = Mathf.PI * 0.5f + i * Mathf.PI / 5;
            float r = i % 2 == 0 ? 1.15f : 0.62f;
            contorno.Add(new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r));
        }
        var centros = new List<Vector3>();
        if (!estrella)
            for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2; centros.Add(new Vector3(Mathf.Cos(a) * 0.89f, 0, Mathf.Sin(a) * 0.89f)); }
        else for (int i = 0; i < 10; i += 2) centros.Add(contorno[i].normalized * 1.105f);

        var superficie = new GameObject("PanoPlano"); superficie.transform.SetParent(root.transform, false);
        var malla = Superficie(contorno, centros, radio);
        malla = GuardarMalla(malla, nombre + "_Pano");
        superficie.AddComponent<MeshFilter>().sharedMesh = malla;
        superficie.AddComponent<MeshRenderer>().sharedMaterial = pano;
        mesa.superficie = superficie.AddComponent<MeshCollider>(); mesa.superficie.sharedMesh = malla;
        var friccion = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(Carpeta + "/Pano.physicsMaterial");
        if (friccion == null)
        {
            friccion = new PhysicsMaterial("Pano") { dynamicFriction = 0.10f, staticFriction = 0.15f, bounciness = 0,
                frictionCombine = PhysicsMaterialCombine.Average, bounceCombine = PhysicsMaterialCombine.Minimum };
            AssetDatabase.CreateAsset(friccion, Carpeta + "/Pano.physicsMaterial");
        }
        mesa.superficie.sharedMaterial = friccion;

        var baseMesa = new GameObject("BaseModelada"); baseMesa.transform.SetParent(root.transform, false);
        var baseMesh = GuardarMalla(Prisma(contorno, 0.42f, 0.48f), nombre + "_Base");
        baseMesa.AddComponent<MeshFilter>().sharedMesh = baseMesh;
        baseMesa.AddComponent<MeshRenderer>().sharedMaterial = madera;
        baseMesa.AddComponent<MeshCollider>().sharedMesh = baseMesh;

        var solidos = new List<Collider>();
        for (int i = 0; i < contorno.Count; i++)
        {
            Vector3 desde = contorno[i], hasta = contorno[(i + 1) % contorno.Count];
            Vector3 tangente = (hasta - desde).normalized;
            Vector3 exterior = new Vector3(tangente.z, 0, -tangente.x);
            float longitud = Vector3.Distance(desde, hasta);
            // Faldón debajo del paño: mantiene la forma exterior sin tapar las bocas.
            Pieza(root.transform, "Faldon", (desde + hasta) * 0.5f + exterior * 0.045f + Vector3.up * 0.625f,
                new Vector3(0.09f, 0.27f, longitud + 0.006f), Quaternion.LookRotation(tangente), madera);
            int segmentos = Mathf.CeilToInt(longitud / 0.018f);
            int inicio = -1;
            for (int s = 0; s <= segmentos; s++)
            {
                Vector3 punto = Vector3.Lerp(desde, hasta, (s + 0.5f) / segmentos);
                bool libre = s < segmentos && !centros.Exists(c => Vector3.Distance(c, punto) < radio + 0.035f);
                if (libre && inicio < 0) inicio = s;
                if ((!libre || s == segmentos) && inicio >= 0)
                {
                    float a = (float)inicio / segmentos, b = (float)s / segmentos;
                    Vector3 centro = Vector3.Lerp(desde, hasta, (a + b) * 0.5f);
                    solidos.Add(Pieza(root.transform, "Banda", centro + exterior * 0.035f + Vector3.up * 0.805f,
                        new Vector3(0.07f, 0.08f, (b - a) * longitud), Quaternion.LookRotation(tangente), banda));
                    Pieza(root.transform, "MarcoLaton", centro + exterior * 0.087f + Vector3.up * 0.795f,
                        new Vector3(0.035f, 0.035f, (b - a) * longitud), Quaternion.LookRotation(tangente), metal);
                    inicio = -1;
                }
            }
        }
        var troneras = new List<PocketTrigger>();
        foreach (var c in centros)
        {
            var go = new GameObject("Tronera_" + (troneras.Count + 1)); go.transform.SetParent(root.transform, false);
            go.transform.localPosition = c + Vector3.up * 0.78f;
            var sensor = go.AddComponent<SphereCollider>(); sensor.radius = radio; sensor.isTrigger = true;
            var tronera = go.AddComponent<PocketTrigger>(); tronera.openingRadius = radio; tronera.surfaceHeight = 0.78f;
            troneras.Add(tronera);
            // Cubeta negra visible bajo la abertura, con fondo físico y paredes inferiores.
            var cubeta = GameObject.CreatePrimitive(PrimitiveType.Cylinder); cubeta.name = "FondoTronera";
            cubeta.transform.SetParent(root.transform, false); cubeta.transform.localPosition = c + Vector3.up * 0.49f;
            cubeta.transform.localScale = new Vector3((radio + 0.014f) * 2, 0.018f, (radio + 0.014f) * 2);
            cubeta.GetComponent<Renderer>().sharedMaterial = negro;
            for (int j = 0; j < 16; j++)
            {
                float angulo = j * Mathf.PI * 2 / 16;
                Vector3 radial = new Vector3(Mathf.Cos(angulo), 0, Mathf.Sin(angulo));
                Pieza(root.transform, "ParedTronera", c + radial * (radio + 0.012f) + Vector3.up * 0.62f,
                    new Vector3(0.012f, 0.22f, 2 * (radio + 0.012f) * Mathf.Tan(Mathf.PI / 16) + 0.003f), Quaternion.LookRotation(Vector3.Cross(radial, Vector3.up)), negro);
            }
        }
        mesa.troneras = troneras.ToArray();
        if (!estrella)
        {
            foreach (var p in new[] { new Vector3(-0.40f, 0.84f, 0.18f), new Vector3(0.40f, 0.84f, 0.18f), new Vector3(0, 0.84f, 0.61f) })
            {
                var obstaculo = GameObject.CreatePrimitive(PrimitiveType.Cylinder); obstaculo.name = "ObstaculoFijo";
                obstaculo.transform.SetParent(root.transform, false); obstaculo.transform.localPosition = p;
                obstaculo.transform.localScale = new Vector3(0.14f, 0.06f, 0.14f);
                obstaculo.GetComponent<Renderer>().sharedMaterial = metal;
                obstaculo.GetComponent<Collider>().sharedMaterial = rebote; solidos.Add(obstaculo.GetComponent<Collider>());
            }
        }
        mesa.bandasYObstaculos = solidos.ToArray();
        int patas = estrella ? 5 : 4;
        for (int i = 0; i < patas; i++)
        {
            Vector3 p = !estrella ? new Vector3(Mathf.Cos(i * Mathf.PI / 2 + Mathf.PI / 4) * 0.53f, 0, Mathf.Sin(i * Mathf.PI / 2 + Mathf.PI / 4) * 0.53f) : contorno[i * 2].normalized * 0.73f;
            Pieza(root.transform, "Pata", p + Vector3.up * 0.21f, new Vector3(0.13f, 0.42f, 0.13f), Quaternion.identity, madera);
        }
        var grupos = new Dictionary<string, Transform>();
        var piezas = new List<Transform>();
        foreach (Transform pieza in root.transform) piezas.Add(pieza);
        foreach (var pieza in piezas)
        {
            string grupo = pieza.name == "Banda" || pieza.name == "MarcoLaton" ? "BandasYMarco" :
                pieza.name.StartsWith("Tronera_") || pieza.name.Contains("Tronera") ? "Troneras" :
                pieza.name == "Pata" ? "Patas" : pieza.name == "ObstaculoFijo" ? "Obstaculos" : "CuerpoYPano";
            if (!grupos.TryGetValue(grupo, out var padre))
            {
                padre = new GameObject(grupo).transform; padre.SetParent(root.transform, false); grupos.Add(grupo, padre);
            }
            pieza.SetParent(padre, true);
        }
        PrefabUtility.SaveAsPrefabAsset(root, Prefabs + "/" + nombre + ".prefab");
        Object.DestroyImmediate(root);
    }

    private static BoxCollider Pieza(Transform root, string nombre, Vector3 p, Vector3 escala, Quaternion rotacion, Material material)
    {
        var pieza = GameObject.CreatePrimitive(PrimitiveType.Cube); pieza.name = nombre;
        pieza.transform.SetParent(root, false); pieza.transform.localPosition = p; pieza.transform.localRotation = rotacion; pieza.transform.localScale = escala;
        pieza.GetComponent<Renderer>().sharedMaterial = material;
        var collider = pieza.GetComponent<BoxCollider>(); collider.sharedMaterial = rebote; return collider;
    }

    private static bool Dentro(List<Vector3> poligono, Vector3 p)
    {
        // Cruce de rayos: también admite los entrantes del contorno cóncavo de la estrella.
        bool dentro = false;
        for (int i = 0, j = poligono.Count - 1; i < poligono.Count; j = i++)
        {
            var a = poligono[i]; var b = poligono[j];
            if ((a.z > p.z) != (b.z > p.z) && p.x < (b.x - a.x) * (p.z - a.z) / (b.z - a.z) + a.x)
                dentro = !dentro;
        }
        return dentro;
    }

    // Paño horizontal recortado tanto por el contorno como por cada boca de tronera.
    private static Mesh Superficie(List<Vector3> poligono, List<Vector3> huecos, float radio)
    {
        var vertices = new List<Vector3>(); var indices = new List<int>(); var uv = new List<Vector2>();
        const float paso = 0.012f;
        for (float x = -1.2f; x < 1.2f; x += paso) for (float z = -1.2f; z < 1.2f; z += paso)
        {
            var puntos = new[] { new Vector3(x, 0.78f, z), new Vector3(x, 0.78f, z + paso), new Vector3(x + paso, 0.78f, z), new Vector3(x + paso, 0.78f, z + paso) };
            bool valido = true;
            foreach (var p in puntos) if (!Dentro(poligono, p)) { valido = false; break; }
            if (!valido) continue;
            foreach (var c in huecos)
            {
                float dx = c.x - Mathf.Clamp(c.x, x, x + paso), dz = c.z - Mathf.Clamp(c.z, z, z + paso);
                if (dx * dx + dz * dz < radio * radio) { valido = false; break; }
            }
            if (!valido) continue;
            int n = vertices.Count; vertices.AddRange(puntos);
            foreach (var p in puntos) uv.Add(new Vector2(p.x, p.z));
            indices.AddRange(new[] { n, n + 1, n + 2, n + 2, n + 1, n + 3 });
        }
        var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
        mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.SetTriangles(indices, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
    }

    private static Mesh Prisma(List<Vector3> contorno, float abajo, float arriba)
    {
        var v = new List<Vector3>(); var t = new List<int>();
        for (int i = 0; i < contorno.Count; i++)
        {
            Vector3 a = contorno[i], b = contorno[(i + 1) % contorno.Count]; int n = v.Count;
            v.AddRange(new[] { a + Vector3.up * abajo, b + Vector3.up * abajo, a + Vector3.up * arriba, b + Vector3.up * arriba,
                Vector3.up * arriba, Vector3.up * abajo });
            t.AddRange(new[] { n, n + 2, n + 1, n + 2, n + 3, n + 1, n + 4, n + 3, n + 2, n + 5, n, n + 1 });
        }
        var m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
    }

    private static Mesh GuardarMalla(Mesh m, string nombre)
    {
        m.name = nombre;
        string ruta = CarpetaMallas + "/" + nombre + ".asset";
        var anterior = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
        if (anterior != null) { EditorUtility.CopySerialized(m, anterior); Object.DestroyImmediate(m); }
        else AssetDatabase.CreateAsset(m, ruta);
        return anterior != null ? anterior : m;
    }
}
