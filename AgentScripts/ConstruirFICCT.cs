using System;
using System.Collections.Generic;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Se ejecuta en el editor con Unity Pipeline, fuera de los ensamblados del juego.
public sealed class ConstruirFICCT
{
    const string Carpeta = "Assets/FICCT";
    const string Escena = "Assets/Scenes/Escenario.unity";
    const float Altura = 3.6f;
    const int Niveles = 5;
    const float Frente = -7.95f;
    const float Fondo = 7.95f;
    const float Entrada = -24f;
    const float Salida = 15.05f;
    const float InicioHueco = 2.37f;
    const float FinHueco = 7.71f;
    const float LargoTramo = 4.4f;
    const float AnchoTramo = 2.22f;
    static readonly float[] Nucleos = { -19.2f, 19.2f };
    static readonly float[] Carriles = { 3.61f, 6.32f };
    readonly Dictionary<string, Material> materiales = new Dictionary<string, Material>();
    readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();
    TMP_FontAsset fuente;
    Mesh rampa;
    GameObject edificio;
    GameObject exterior;
    int aulas;
    int laboratorios;

    public static object Generar() => new ConstruirFICCT().Construir();

    object Construir()
    {
        Scene escena = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || escena.path != Escena)
            throw new InvalidOperationException("Abre Escenario en modo edición.");

        GameObject jugador = Raiz(escena, "Jugador");
        GameObject emergencia = Raiz(escena, "Emergencia");
        GameObject hud = Raiz(escena, "HUD");
        GameObject sol = Raiz(escena, "Directional Light");
        if (jugador == null || emergencia == null || hud == null || sol == null)
            throw new InvalidOperationException("Faltan raíces de la escena original.");

        PrepararRecursos();
        edificio = Grupo("Edificio_FICCT", null, Vector3.zero);
        exterior = Grupo("Exterior", null, Vector3.zero);
        try
        {
            ConstruirFachadas();
            for (int piso = 0; piso < Niveles; piso++)
                ConstruirNivel(piso);
            ConstruirEscaleras();
            ConstruirTecho();
            ConstruirExterior();
        }
        catch
        {
            Object.DestroyImmediate(edificio);
            Object.DestroyImmediate(exterior);
            throw;
        }

        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            if (raiz != edificio && raiz != exterior &&
                (raiz.name == "Edificio" || raiz.name == "Edificio_FICCT" || raiz.name == "Exterior"))
                Undo.DestroyObjectImmediate(raiz);
        }
        Transform prueba = hud.transform.Find("PruebaMCP");
        if (prueba != null)
            Undo.DestroyObjectImmediate(prueba.gameObject);

        Integrar(jugador, emergencia, sol);
        NavMeshSurface superficie = HornearNavegacion();
        Undo.RegisterCreatedObjectUndo(edificio, "Generar edificio FICCT");
        Undo.RegisterCreatedObjectUndo(exterior, "Generar exterior FICCT");
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(escena);

        return new
        {
            pisos = Niveles, aulas, laboratorios, escaleras = Nucleos.Length, salidas = 2,
            prefabs = prefabs.Count, materiales = materiales.Count,
            navegacion = AssetDatabase.GetAssetPath(superficie.navMeshData)
        };
    }

    static GameObject Raiz(Scene escena, string nombre) =>
        Array.Find(escena.GetRootGameObjects(), objeto => objeto.name == nombre);

    void PrepararRecursos()
    {
        CarpetaAsset("Assets", "FICCT");
        CarpetaAsset(Carpeta, "Materiales");
        CarpetaAsset(Carpeta, "Prefabs");
        fuente = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (fuente == null)
            throw new InvalidOperationException("Falta la fuente LiberationSans del proyecto.");

        Material("Crema", "#E4DBCA", .28f, grano: .055f);
        Material("Enlucido", "#EEE8D8", .25f);
        Material("Coral", "#D65360", .36f, grano: .045f);
        Material("CoralOscuro", "#A93A4B", .36f);
        Material("Perfil", "#60747A", .5f, .33f);
        Material("CristalAzul", "#699DA8", .86f, .27f);
        Material("Reflejo", "#94C3CA", .8f, .14f);
        Material("Hormigon", "#ACA7A0", .24f, grano: .1f);
        Material("Terrazo", "#B8B1A4", .49f, grano: .25f);
        Material("Pavimento", "#C4B49C", .25f, grano: .11f);
        Material("Ladrillo", "#AE6856", .3f, grano: .14f);
        Material("Asfalto", "#666B6E", .16f, grano: .13f);
        Material("Arena", "#7E7253", .1f, grano: .14f);
        Material("Cesped", "#657541", .2f, grano: .19f);
        Material("Follaje", "#40623B", .17f);
        Material("FollajeClaro", "#688447", .17f);
        Material("FollajeOscuro", "#314F39", .17f);
        Material("Tronco", "#624836", .23f);
        Material("Madera", "#B38255", .43f, grano: .065f);
        Material("Metal", "#374A50", .45f, .31f);
        Material("Pizarra", "#315550", .32f);
        Material("Apagado", "#20333C", .75f);
        Material("Luz", "#F4E7CC", .42f, emision: 1.2f);
        Material("Salida", "#24674F", .37f, emision: .19f);
        Material("Marcas", "#EEDB9C", .3f);
        Material("Ceramica", "#C5C8C7", .45f, grano: .07f);
        Material("Grafito", "#536069", .34f, .12f);
        Material("Mural", "#164356", .33f);

        rampa = AssetDatabase.LoadAssetAtPath<Mesh>(Carpeta + "/TramoEscalera.asset");
        if (rampa == null)
        {
            float a = AnchoTramo / 2;
            rampa = new Mesh { name = "TramoEscalera" };
            rampa.vertices = new[]
            {
                new Vector3(0, 0, -a), new Vector3(0, 0, a),
                new Vector3(LargoTramo, Altura / 2, a), new Vector3(LargoTramo, Altura / 2, -a),
                new Vector3(0, -.18f, -a), new Vector3(0, -.18f, a),
                new Vector3(LargoTramo, Altura / 2 - .18f, a),
                new Vector3(LargoTramo, Altura / 2 - .18f, -a)
            };
            rampa.triangles = new[]
            {
                0, 1, 2, 0, 2, 3, 4, 6, 5, 4, 7, 6,
                0, 3, 7, 0, 7, 4, 1, 5, 6, 1, 6, 2,
                0, 4, 5, 0, 5, 1, 3, 2, 6, 3, 6, 7
            };
            rampa.RecalculateNormals();
            rampa.RecalculateBounds();
            AssetDatabase.CreateAsset(rampa, Carpeta + "/TramoEscalera.asset");
        }
        CrearMobiliario();
    }

    static void CarpetaAsset(string ruta, string nombre)
    {
        if (!AssetDatabase.IsValidFolder(ruta + "/" + nombre))
            AssetDatabase.CreateFolder(ruta, nombre);
    }

    void Material(string nombre, string hex, float brillo, float metal = 0, float grano = 0, float emision = 0)
    {
        string path = Carpeta + "/Materiales/" + nombre + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = nombre };
            AssetDatabase.CreateAsset(mat, path);
        }
        ColorUtility.TryParseHtmlString(hex, out Color color);
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Metallic", metal);
        mat.SetFloat("_Smoothness", brillo);
        if (grano > 0)
        {
            string texturaPath = Carpeta + "/Materiales/" + nombre + "_Grano.asset";
            Texture2D textura = AssetDatabase.LoadAssetAtPath<Texture2D>(texturaPath);
            if (textura == null)
            {
                const int lado = 64;
                textura = new Texture2D(lado, lado, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Repeat };
                var aleatorio = new System.Random(961);
                for (int y = 0; y < lado; y++)
                    for (int x = 0; x < lado; x++)
                    {
                        float fina = (float)aleatorio.NextDouble();
                        float valor = 1 - grano * (.26f * fina + .74f * Mathf.PerlinNoise(x / 7f, y / 7f));
                        if (nombre == "Terrazo" && fina > .95f)
                            valor -= .19f;
                        textura.SetPixel(x, y, new Color(valor, valor, valor));
                    }
                textura.Apply(true, false);
                AssetDatabase.CreateAsset(textura, texturaPath);
            }
            mat.SetTexture("_BaseMap", textura);
            mat.SetTextureScale("_BaseMap", new Vector2(6, 6));
        }
        if (emision > 0)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * emision);
        }
        EditorUtility.SetDirty(mat);
        materiales[nombre] = mat;
    }

    static GameObject Grupo(string nombre, Transform padre, Vector3 posicion)
    {
        var objeto = new GameObject(nombre);
        objeto.transform.SetParent(padre, false);
        objeto.transform.localPosition = posicion;
        return objeto;
    }

    GameObject Pieza(Transform padre, string nombre, Vector3 posicion, Vector3 medidas, string material,
        bool colision = true, PrimitiveType forma = PrimitiveType.Cube)
    {
        GameObject objeto = GameObject.CreatePrimitive(forma);
        objeto.name = nombre;
        objeto.transform.SetParent(padre, false);
        objeto.transform.localPosition = posicion;
        objeto.transform.localScale = medidas;
        MarcarEstatico(objeto);
        objeto.GetComponent<Renderer>().sharedMaterial = materiales[material];
        if (!colision)
            Object.DestroyImmediate(objeto.GetComponent<Collider>());
        return objeto;
    }

    static void MarcarEstatico(GameObject objeto) =>
        GameObjectUtility.SetStaticEditorFlags(objeto,
            StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);

    GameObject Caja(Transform padre, string nombre, float x, float y, float z, float w, float h, float d,
        string material, bool colision = true) =>
        Pieza(padre, nombre, new Vector3(x, y, z), new Vector3(w, h, d), material, colision);

    GameObject Franja(Transform padre, string nombre, float x0, float x1, float y, float z0, float z1,
        string material, float espesor = .25f, bool colision = true) =>
        Caja(padre, nombre, (x0 + x1) / 2, y - espesor / 2, (z0 + z1) / 2,
            x1 - x0, espesor, z1 - z0, material, colision);

    void Texto(Transform padre, string nombre, string mensaje, Vector3 posicion, float angulo,
        float ancho, float alto, float tamano, string hex)
    {
        var objeto = Grupo(nombre, padre, posicion);
        objeto.transform.localRotation = Quaternion.Euler(0, angulo, 0);
        var texto = objeto.AddComponent<TextMeshPro>();
        texto.font = fuente;
        texto.fontSharedMaterial = fuente.material;
        texto.rectTransform.sizeDelta = new Vector2(ancho, alto);
        texto.fontSize = tamano;
        texto.fontStyle = FontStyles.Bold;
        texto.textWrappingMode = TextWrappingModes.NoWrap;
        texto.alignment = TextAlignmentOptions.Center;
        ColorUtility.TryParseHtmlString(hex, out Color tinta);
        texto.color = tinta;
        texto.text = mensaje;
        texto.renderer.shadowCastingMode = ShadowCastingMode.Off;
        texto.renderer.receiveShadows = false;
    }

    void Letrero(Transform padre, string mensaje, float x, float y, float z, float ancho,
        bool miraAlNorte = false, string soporte = "Metal")
    {
        Caja(padre, "Placa " + mensaje, x, y, z, ancho, .32f, .042f, soporte, false);
        Texto(padre, mensaje, mensaje, new Vector3(x, y, z + (miraAlNorte ? .025f : -.025f)),
            miraAlNorte ? 180 : 0, ancho, .31f, 2.0f, "#FFF6DA");
    }

    void ConstruirFachadas()
    {
        Transform fachada = Grupo("EstructuraExterior", edificio.transform, Vector3.zero).transform;
        foreach (float z in new[] { Frente, Fondo })
        {
            bool principal = z < 0;
            Transform lado = Grupo(principal ? "Fachada principal" : "Fachada al patio", fachada, Vector3.zero).transform;
            for (int i = 0; i < 12; i++)
            {
                float x = -22 + 4 * i;
                for (int p = 1; p < Niveles; p++)
                    Ventanal(lado, x, p * Altura, z, 4, principal ? -1 : 1, i == 2 || i == 9);
                if (i > 0)
                {
                    float columna = -24 + i * 4;
                    float acceso = principal ? Entrada : Salida;
                    if (Mathf.Abs(columna - acceso) > 2.4f)
                        Caja(lado, "Columna planta baja", columna, 1.65f, z, .42f, 3.3f, .55f, "Crema");
                    Caja(lado, "Nervio vertical de fachada", columna, 10.72f, z + (principal ? -.115f : .115f),
                        .31f, 14.24f, .51f, "Crema", false);
                }
            }
            Caja(lado, "Viga de galería", 0, 3.31f, z, 48, .52f, .56f, "Crema");
            Caja(lado, "Faja coral", 0, 17.99f, z, 48.45f, .48f, .68f, "Coral");
            foreach (float x in new[] { -24f, 24f })
                Caja(lado, "Pórtico coral", x, 8.94f, z, .58f, 17.88f, .72f, "Coral");

            if (!principal)
                PlantaBajaFachada(lado, Salida, 7.77f, 1);
        }

        foreach (float x in new[] { -24f, 24f })
        {
            float orientacion = x < 0 ? 90 : -90;
            Transform testero = Grupo(x < 0 ? "Testero oeste" : "Testero este",
                fachada, new Vector3(x, 0, 0)).transform;
            testero.localRotation = Quaternion.Euler(0, orientacion, 0);
            for (int p = x < 0 ? 2 : 0; p < Niveles; p++)
                for (int i = 0; i < 4; i++)
                    Ventanal(testero, -6 + i * 4, p * Altura, 0, 4, -1, i == 1 || i == 2);
            Caja(testero, "Marco coral superior", 0, 17.99f, 0, 16.2f, .56f, .72f, "Coral");
            for (int i = 0; i < 4; i++)
                Caja(testero, "Separación vertical", -6 + i * 4 - 1.96f, x < 0 ? 12.46f : 8.98f, -.02f,
                    .22f, x < 0 ? 10.35f : 17f, .82f, "Crema");
        }

        Transform ingreso = Grupo("Entrada corta · doble altura", fachada, new Vector3(Entrada, 0, 0)).transform;
        ingreso.localRotation = Quaternion.Euler(0, 90, 0);
        foreach (float lado in new[] { -4.75f, 4.75f })
            Caja(ingreso, "Pilar gris del acceso", lado, 3.57f, 0, .71f, 7.14f, .68f, "Grafito");
        Caja(ingreso, "Viga del acceso", 0, 7.12f, 0, 15.95f, .41f, .73f, "Crema");
        Caja(ingreso, "Placa institucional", 0, 6.88f, -.44f, 7.1f, .75f, .12f, "CoralOscuro", false);
        Texto(ingreso, "Identificación FICCT", "FICCT", new Vector3(0, 6.99f, -.511f), 0, 6.9f, .51f, 4.1f, "#FFF4DB");
        Texto(ingreso, "Identificación académica", "INGENIERÍA INFORMÁTICA · SISTEMAS · TELECOMUNICACIONES",
            new Vector3(0, 6.69f, -.511f), 0, 6.9f, .18f, 1.16f, "#FFF4DB");
    }

    void PlantaBajaFachada(Transform pared, float puerta, float z, int cara)
    {
        const float anchoPuerta = 3.4f;
        foreach (Vector2 franja in new[] { new Vector2(-23.88f, puerta - anchoPuerta / 2),
                                          new Vector2(puerta + anchoPuerta / 2, 23.88f) })
        {
            int modulos = Mathf.Max(1, Mathf.RoundToInt((franja.y - franja.x) / 4));
            float ancho = (franja.y - franja.x) / modulos;
            for (int i = 0; i < modulos; i++)
                Ventanal(pared, franja.x + (i + .5f) * ancho, 0, z, ancho, cara, false);
        }
        Caja(pared, "Dintel acceso", puerta, 2.95f, z, anchoPuerta + .18f, 1.1f, .35f, "Crema");
    }

    void Ventanal(Transform raiz, float x, float y, float z, float ancho, int cara, bool rejilla)
    {
        Caja(raiz, "Antepecho", x, y + .54f, z, ancho + .02f, 1.1f, .27f, "Crema");
        Caja(raiz, "Dintel", x, y + 3.14f, z, ancho + .02f, .93f, .3f, "Crema");
        Caja(raiz, "Pilastra", x - ancho / 2 + .13f, y + 1.9f, z,
            .27f, 2.0f, .43f, "Crema");
        Caja(raiz, "Alféizar", x, y + 1.08f, z + cara * .12f, ancho - .26f, .09f, .47f, "Crema", false);
        float panel = ancho - .3f;
        Caja(raiz, "Vano vidriado", x + .06f, y + 1.9f, z, panel, 1.73f, .16f, "CristalAzul");
        Caja(raiz, "Reflejo superior", x + .06f, y + 2.50f, z + cara * .087f,
            panel, .36f, .009f, "Reflejo", false);
        Caja(raiz, "Travesaño", x + .06f, y + 2.32f, z + cara * .101f,
            panel, .048f, .048f, "Perfil", false);
        for (int i = 0; i < 4; i++)
            Caja(raiz, "Montante de ventana", x + .06f + panel * (i / 3f - .5f),
                y + 1.91f, z + cara * .107f, .048f, 1.71f, .055f, "Perfil", false);
        if (rejilla)
        {
            float rx = x + panel * .35f;
            Caja(raiz, "Cuerpo de rejilla", rx, y + 1.88f, z + cara * .129f,
                .46f, 1.6f, .07f, "Perfil", false);
            for (int i = 0; i < 10; i++)
                Caja(raiz, "Lama de ventilación", rx, y + 1.20f + .15f * i, z + cara * .176f,
                    .45f, .043f, .096f, "Crema", false);
        }
    }

    void ConstruirNivel(int piso)
    {
        float y = piso * Altura;
        string titulo = piso == 0 ? "PlantaBaja" : $"Piso{piso:00}";
        Transform nivel = Grupo(titulo, edificio.transform, Vector3.up * y).transform;
        Transform estructura = Grupo("Estructura", nivel, Vector3.zero).transform;
        if (piso == 1)
        {
            Franja(estructura, "Losa con vacío del acceso", -17.3f, 24, 0, -8, InicioHueco, "Ceramica");
            Franja(estructura, "Balcón", -24, -17.3f, 0, .80f, InicioHueco, "Ceramica");
            Franja(estructura, "Borde sur del vacío", -24, -17.3f, 0, -8, -6.42f, "Ceramica");
            Franja(estructura, "Zona de descanso del balcón", -21.1f, -17.3f, 0, -6.42f, -3.5f, "Ceramica");
        }
        else
            Franja(estructura, "Losa delantera", -24, 24, 0, -8, InicioHueco, "Ceramica");
        if (piso == 0)
            Franja(estructura, "Losa posterior", -24, 24, 0, InicioHueco, 8, "Ceramica");
        else
        {
            float inicio = -24;
            foreach (float c in Nucleos)
            {
                Franja(estructura, "Losa con hueco de escalera", inicio, c - 2.2f, 0, InicioHueco, 8, "Ceramica");
                inicio = c + 3.65f;
                Franja(estructura, "Borde junto a fachada", c - 2.2f, inicio, 0, FinHueco, 8, "Ceramica");
            }
            Franja(estructura, "Losa lateral", inicio, 24, 0, InicioHueco, 8, "Ceramica");
        }
        Franja(estructura, "Banda de circulación", piso == 1 ? -17.3f : -23.6f, 23.6f, .003f,
            -1.95f, 2.34f, "Ceramica", .006f, false);
        for (int i = piso == 1 ? 2 : 0; i < 12; i++)
            Caja(estructura, "Junta transversal", -22 + 4 * i, .006f, .2f, .021f, .008f, 4.25f, "Hormigon", false);

        Transform salas = Grupo("Aulas", nivel, Vector3.zero).transform;
        Transform muebles = Grupo("Mobiliario", nivel, Vector3.zero).transform;
        Transform luces = Grupo("Iluminacion", nivel, Vector3.zero).transform;
        if (piso == 0)
            ConstruirIngreso(salas, muebles, luces);
        else
        {
            float[] sur = { -17.18f, -6, 3.5f, 12.45f, 23.75f };
            float[] norte = { -15.35f, -6, 3.5f, 12.45f };
            for (int i = 0; i < 4; i++)
            {
                Sala(salas, muebles, luces, piso, i * 2 + 1, sur[i], sur[i + 1], true, piso == 4);
                if (i < 3)
                    Sala(salas, muebles, luces, piso, i * 2 + 2, norte[i], norte[i + 1], false, piso == 4);
            }
            if (piso == 1)
            {
                Balcon(nivel);
                Instancia("BancoExterior", muebles, new Vector3(13.90f, 0, 3.56f), 180);
                Bano(nivel, "HOMBRES", 13.34f, 5.18f);
                Bano(nivel, "MUJERES", 13.34f, 6.94f);
            }
        }

        foreach (float x in new[] { -20f, -13f, -6f, 0f, 6f, 13f, 20f })
            Luminaria(luces, x, 3.24f, .02f, 6.1f, 9f);
        foreach (float c in Nucleos)
            Letrero(estructura, $"ESCALERA {(c < 0 ? "A" : "B")} · NIVEL {piso}",
                c - 3.42f, 2.61f, 2.36f, 2.86f, soporte: "Salida");
    }

    void Sala(Transform salas, Transform muebles, Transform luces, int piso, int numero,
        float x0, float x1, bool delantera, bool laboratorio)
    {
        string codigo = $"{piso}{numero}";
        string nombre = laboratorio ? "Laboratorio " + codigo : "Aula " + codigo;
        if (laboratorio) laboratorios++;
        else aulas++;
        Transform sala = Grupo(nombre, salas, Vector3.zero).transform;
        Transform mobiliario = Grupo(nombre, muebles, Vector3.zero).transform;
        float signo = delantera ? -1 : 1;
        float z = signo * 2.25f;
        float zExterior = delantera && piso == 0 ? -7.22f : signo * 7.82f;
        float ancho = x1 - x0;
        float x = (x0 + x1) / 2;
        float entrada = x1 - 1.65f;
        MuroConPuerta(sala, x0, x1, entrada, z);
        float profundidad = Mathf.Abs(zExterior - z);
        if (delantera ? x0 > -23.7f : true)
            Caja(sala, "Tabique izquierdo", x0, 1.68f, (z + zExterior) / 2,
                .15f, 3.36f, profundidad, "Enlucido");
        if (!delantera && x1 == 12.45f)
            Caja(sala, "Tabique lateral", x1, 1.68f, (z + zExterior) / 2,
                .15f, 3.36f, profundidad, "Enlucido");
        Letrero(sala, laboratorio ? "LAB " + codigo : "AULA " + codigo, entrada, 2.62f,
            z - signo * .123f, 1.75f, delantera);
        Franja(sala, "Umbral", entrada - .89f, entrada + .89f, .009f, z - .24f, z + .24f,
            "Marcas", .009f, false);
        Caja(mobiliario, "Pizarra", x0 + .108f, 1.63f, z + signo * 2.45f, .07f, 1.12f, 2.91f, "Pizarra", false);
        Caja(mobiliario, "Bandeja pizarra", x0 + .166f, 1.052f, z + signo * 2.45f,
            .17f, .06f, 2.93f, "Metal", false);
        Instancia("Escritorio", mobiliario, new Vector3(x0 + 1.45f, 0, z + signo * 2.85f), 90);
        int columnas = Mathf.Clamp(Mathf.FloorToInt((ancho - 4.8f) / 1.65f), 2, 5);
        for (int i = 0; i < columnas; i++)
            for (int j = 0; j < 2; j++)
            {
                float dx = x0 + 3.45f + i * 1.58f;
                float dz = z + signo * (1.52f + j * 2.32f);
                float avance = Mathf.Sign(x1 - x0);
                Instancia(laboratorio ? "EstacionComputo" : "Pupitre", mobiliario, new Vector3(dx, 0, dz), -90);
                Instancia("Silla", mobiliario, new Vector3(dx + avance * .65f, 0, dz), -90);
            }
        Luminaria(luces, x - ancho * .24f, 3.2f, z + signo * 2.45f, 5.4f, 11f);
        Luminaria(luces, x + ancho * .24f, 3.2f, z + signo * 2.45f, 5.4f, 11f);
    }

    void MuroConPuerta(Transform pared, float x0, float x1, float puerta, float z)
    {
        const float mitad = .96f;
        Caja(pared, "Muro de aula", (x0 + puerta - mitad) / 2, 1.68f, z,
            puerta - mitad - x0, 3.36f, .16f, "Enlucido");
        Caja(pared, "Muro de aula", (puerta + mitad + x1) / 2, 1.68f, z,
            x1 - puerta - mitad, 3.36f, .16f, "Enlucido");
        Caja(pared, "Dintel", puerta, 2.9f, z, 1.92f, .92f, .16f, "Enlucido");
        foreach (float lado in new[] { -1f, 1f })
            Caja(pared, "Jamba de puerta", puerta + lado * .938f, 1.16f, z,
                .044f, 2.32f, .21f, "Metal");
        Caja(pared, "Marco superior", puerta, 2.39f, z, 1.92f, .06f, .21f, "Metal");
        Caja(pared, "Hoja abierta", puerta - .924f, 1.09f, z + Mathf.Sign(z) * .64f,
            .045f, 2.18f, 1.24f, "Madera");
    }

    void ConstruirIngreso(Transform salas, Transform muebles, Transform luces)
    {
        Transform vest = Grupo("Vestíbulo", salas, Vector3.zero).transform;
        foreach (float z in new[] { -6.24f, 5.68f })
        {
            Caja(vest, "Pared de mural", -21.4f, 1.69f, z, 4.74f, 3.38f, .18f, "Crema");
            Caja(vest, "Mural de informática", -21.62f, 1.78f, z + (z < 0 ? .10f : -.10f),
                3.7f, 2.96f, .037f, "Mural", false);
            Texto(vest, "Mural técnico", z < 0 ? "INGENIERÍA\nINFORMÁTICA\n\n01  10  11" : "INGENIERÍA\nDE SISTEMAS\n\n< / >",
                new Vector3(-21.62f, 1.78f, z + (z < 0 ? .124f : -.124f)), z < 0 ? 180 : 0,
                3.5f, 2.95f, 3.6f, "#E9DDBB");
        }
        Instancia("BancoExterior", muebles, new Vector3(-21.8f, 0, -5.65f), 180);
        Instancia("BancoExterior", muebles, new Vector3(-21.8f, 0, 4.98f), 0);
        Luminaria(luces, -21.3f, 6.75f, -1.9f, 9f, 15f);
        Luminaria(luces, -18.1f, 6.75f, 1.6f, 8f, 11f);

        Transform ascensores = Grupo("Ascensores", edificio.transform, Vector3.zero).transform;
        for (int i = 0; i < 2; i++)
        {
            float z = -3.95f + i * 1.77f;
            Transform cabina = Grupo("Ascensor " + (i + 1), ascensores, new Vector3(-17.16f, 0, z)).transform;
            cabina.localRotation = Quaternion.Euler(0, 90, 0);
            Caja(cabina, "Cabina cerrada", 0, 1.25f, .1f, 1.64f, 2.5f, .38f, "Grafito");
            Caja(cabina, "Puerta de acero", 0, 1.07f, -.107f, 1.33f, 2.08f, .07f, "Perfil", false);
            Caja(cabina, "Junta central", 0, 1.07f, -.147f, .022f, 2.07f, .01f, "Metal", false);
            Letrero(cabina, "ASCENSOR " + (i + 1), 0, 2.28f, -.14f, 1.34f);
        }

        Transform biblioteca = Grupo("Biblioteca", salas, Vector3.zero).transform;
        MuroConPuerta(biblioteca, -15.80f, 8.10f, -13.3f, -2.24f);
        MuroConPuerta(biblioteca, -15.80f, 8.10f, 5.7f, -5.32f);
        foreach (float x in new[] { -15.8f, 8.1f })
            Caja(biblioteca, "Tabique de biblioteca", x, 1.66f, -3.78f, .15f, 3.32f, 3.08f, "Enlucido");
        Letrero(biblioteca, "BIBLIOTECA", -13.3f, 2.59f, -2.111f, 2.31f, true);
        Letrero(biblioteca, "BIBLIOTECA", 5.7f, 2.59f, -5.45f, 2.31f);
        for (int i = 0; i < 7; i++)
        {
            float x = -11.7f + i * 2.35f;
            Caja(biblioteca, "Cuerpo de estantería", x, .94f, -4.98f, 1.62f, 1.86f, .38f, "Madera");
            for (int fila = 0; fila < 4; fila++)
            {
                Caja(biblioteca, "Estante", x, .37f + fila * .39f, -4.76f, 1.62f, .05f, .21f, "Metal", false);
                for (int libro = 0; libro < 7; libro++)
                    Caja(biblioteca, "Libro", x - .59f + libro * .188f, .53f + fila * .39f, -4.763f,
                        .12f, .26f, .125f, libro % 2 == 0 ? "Mural" : "CoralOscuro", false);
            }
            if (i % 2 == 0)
            {
                Instancia("Escritorio", muebles, new Vector3(x + .38f, 0, -3.69f), 0);
                Instancia("Silla", muebles, new Vector3(x + .38f, 0, -3.03f), 180);
                Luminaria(luces, x, 3.19f, -3.65f, 5f, 8f);
            }
        }
        Transform ala = Grupo("Pasillo derecho abierto", salas, Vector3.zero).transform;
        Franja(ala, "Galería al parqueo", -22.5f, 23.7f, .006f, -7.6f, -5.41f, "Ceramica", .009f, false);
        Letrero(ala, "BIBLIOTECA · GALERÍA", -11.5f, 2.63f, -5.49f, 2.72f);
        foreach (float x in new[] { -12f, -3f, 6f, 17f })
            Pieza(muebles, "Basurero", new Vector3(x, .34f, -5.62f), new Vector3(.33f, .34f, .33f),
                "Metal", true, PrimitiveType.Cylinder);
    }

    void Balcon(Transform nivel)
    {
        Transform balcon = Grupo("Balcón frontal", nivel, Vector3.zero).transform;
        foreach ((Vector3 a, Vector3 b) in new[]
        {
            (new Vector3(-23.9f, 0, .82f), new Vector3(-17.33f, 0, .82f)),
            (new Vector3(-17.35f, 0, .82f), new Vector3(-17.35f, 0, -3.47f)),
            (new Vector3(-17.33f, 0, -3.50f), new Vector3(-21.05f, 0, -3.50f)),
            (new Vector3(-21.07f, 0, -3.50f), new Vector3(-21.07f, 0, -6.38f)),
            (new Vector3(-21.07f, 0, -6.4f), new Vector3(-23.9f, 0, -6.4f)),
            (new Vector3(-23.95f, 0, .82f), new Vector3(-23.95f, 0, 5.65f)),
            (new Vector3(-23.95f, 0, -6.4f), new Vector3(-23.95f, 0, -7.75f))
        })
            Baranda(balcon, a, b, "Madera");
        Instancia("BancoExterior", balcon, new Vector3(-19.76f, 0, -5.91f), 0);
        Instancia("Escritorio", balcon, new Vector3(-19.62f, 0, -4.75f), 0);
        Instancia("Silla", balcon, new Vector3(-19.62f, 0, -5.34f), 0);
        Letrero(balcon, "BALCÓN", -20.3f, 2.39f, 2.15f, 1.75f);
    }

    void Bano(Transform nivel, string nombre, float x, float z)
    {
        Transform bano = Grupo("Baño " + nombre, nivel, new Vector3(x, 0, z)).transform;
        Caja(bano, "Tabique de sanitario", 1.67f, 1.6f, 0, .13f, 3.2f, 1.76f, "Enlucido");
        Caja(bano, "Tabique divisorio", .45f, 1.6f, .88f, 2.46f, 3.2f, .12f, "Enlucido");
        Caja(bano, "Entrada abierta", 1.07f, 1.5f, -.88f, 1.2f, 3f, .12f, "Enlucido");
        Caja(bano, "Lavabo", .96f, .93f, .51f, .68f, .21f, .47f, "Crema");
        Caja(bano, "Sanitario", .96f, .33f, -.19f, .51f, .54f, .66f, "Crema");
        Letrero(bano, nombre, -.10f, 2.31f, -.94f, 1.08f);
    }

    void CrearMobiliario()
    {
        GuardarPrefab("Pupitre", t => Mesa(t, .98f, .62f));
        GuardarPrefab("Escritorio", t => Mesa(t, 1.52f, .75f));
        GuardarPrefab("Silla", t =>
        {
            Caja(t, "Colisión", 0, .47f, -.03f, .43f, .94f, .44f, "Metal").GetComponent<Renderer>().enabled = false;
            Caja(t, "Asiento", 0, .46f, 0, .43f, .075f, .42f, "Madera", false);
            Caja(t, "Respaldo", 0, .745f, -.193f, .41f, .31f, .064f, "Madera", false);
            Patas(t, .34f, .34f, .45f);
            foreach (float x in new[] { -.15f, .15f })
                Caja(t, "Soporte respaldo", x, .63f, -.18f, .035f, .43f, .035f, "Metal", false);
        });
        GuardarPrefab("EstacionComputo", t =>
        {
            Mesa(t, 1.0f, .71f);
            Caja(t, "Base monitor", 0, .78f, .14f, .26f, .034f, .18f, "Metal", false);
            Caja(t, "Pedestal", 0, .91f, .18f, .056f, .23f, .05f, "Metal", false);
            Caja(t, "Monitor", 0, 1.045f, .17f, .52f, .29f, .06f, "Metal", false);
            Caja(t, "Pantalla", 0, 1.05f, .133f, .47f, .244f, .012f, "Apagado", false);
            Caja(t, "Teclado", 0, .765f, -.15f, .34f, .025f, .13f, "Metal", false);
            Caja(t, "Gabinete", -.35f, .953f, .14f, .15f, .38f, .28f, "Metal", false);
        });
        GuardarPrefab("BancoExterior", t =>
        {
            Caja(t, "Asiento", 0, .47f, 0, 1.84f, .12f, .49f, "Madera");
            Caja(t, "Respaldo", 0, .79f, .22f, 1.84f, .39f, .12f, "Madera");
            Patas(t, 1.47f, .36f, .45f);
        });
    }

    void Mesa(Transform t, float ancho, float fondo)
    {
        Caja(t, "Colisión", 0, .37f, 0, ancho, .74f, fondo, "Metal").GetComponent<Renderer>().enabled = false;
        Caja(t, "Tablero", 0, .73f, 0, ancho, .075f, fondo, "Madera", false);
        Caja(t, "Travesaño bajo tablero", 0, .61f, .08f, ancho - .12f, .09f, .055f, "Metal", false);
        Patas(t, ancho - .16f, fondo - .13f, .72f);
    }

    void Patas(Transform padre, float ancho, float fondo, float alto)
    {
        foreach (float x in new[] { -ancho / 2, ancho / 2 })
            foreach (float z in new[] { -fondo / 2, fondo / 2 })
                Caja(padre, "Pata", x, alto / 2, z, .043f, alto, .043f, "Metal", false);
    }

    void GuardarPrefab(string nombre, Action<Transform> construir)
    {
        string ruta = Carpeta + "/Prefabs/" + nombre + ".prefab";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        if (prefab == null)
        {
            GameObject temporal = Grupo(nombre, null, Vector3.zero);
            try
            {
                construir(temporal.transform);
                prefab = PrefabUtility.SaveAsPrefabAsset(temporal, ruta);
            }
            finally { Object.DestroyImmediate(temporal); }
        }
        prefabs.Add(nombre, prefab);
    }

    void Instancia(string nombre, Transform padre, Vector3 posicion, float giro)
    {
        var objeto = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[nombre], padre);
        objeto.transform.SetLocalPositionAndRotation(posicion, Quaternion.Euler(0, giro, 0));
    }

    static Light FuenteLuz(Transform padre, string nombre, Vector3 posicion, float alcance, float intensidad)
    {
        Light luz = Grupo(nombre, padre, posicion).AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = new Color(1, .91f, .76f);
        luz.intensity = intensidad;
        luz.range = alcance;
        luz.shadows = LightShadows.None;
        return luz;
    }

    void Luminaria(Transform padre, float x, float y, float z, float alcance, float intensidad)
    {
        Caja(padre, "Cuerpo luminaria", x, y, z, 1.51f, .12f, .31f, "Metal", false);
        Caja(padre, "Difusor", x, y - .063f, z, 1.39f, .028f, .25f, "Luz", false);
        FuenteLuz(padre, "Luz interior sin sombras", new Vector3(x, y - .28f, z), alcance, intensidad);
    }

    void ConstruirEscaleras()
    {
        Transform escaleras = Grupo("Escaleras", edificio.transform, Vector3.zero).transform;
        foreach (float c in Nucleos)
        {
            Transform nucleo = Grupo(c < 0 ? "Nucleo_A_Oeste" : "Nucleo_B_Este",
                escaleras, new Vector3(c, 0, 0)).transform;
            for (int piso = 0; piso < Niveles - 1; piso++)
            {
                float y = piso * Altura;
                Transform modulo = Grupo($"Tramos {piso}–{piso + 1}", nucleo, Vector3.up * y).transform;
                Tramo(modulo, "Ida", -2.2f, Carriles[0], 0, 0);
                Tramo(modulo, "Vuelta", 2.2f, Carriles[1], Altura / 2, 180);
                Franja(modulo, "Descanso intermedio", 2.2f, 3.65f, Altura / 2,
                    InicioHueco, FinHueco, "Terrazo", .25f);
                Baranda(modulo, new Vector3(3.58f, Altura / 2, 2.49f),
                    new Vector3(3.58f, Altura / 2, 7.59f));
                Baranda(modulo, new Vector3(2.19f, Altura / 2, 4.72f),
                    new Vector3(2.19f, Altura / 2, 5.20f));
                FuenteLuz(modulo, "Luz de descanso", new Vector3(2.8f, 2.83f, 4.97f), 5.1f, 9f);
            }
            for (int piso = 1; piso < Niveles; piso++)
            {
                float y = piso * Altura;
                Baranda(nucleo, new Vector3(-2.19f, y, InicioHueco), new Vector3(3.65f, y, InicioHueco));
                Baranda(nucleo, new Vector3(3.64f, y, InicioHueco), new Vector3(3.64f, y, FinHueco));
                Baranda(nucleo, new Vector3(-2.20f, y, 4.74f), new Vector3(-2.20f, y, 5.20f));
                if (piso == Niveles - 1)
                    Baranda(nucleo, new Vector3(-2.20f, y, 2.37f), new Vector3(-2.20f, y, 4.77f));
            }
        }
    }

    void Tramo(Transform padre, string nombre, float x, float z, float y, float giro)
    {
        Transform tramo = Grupo(nombre, padre, new Vector3(x, y, z)).transform;
        tramo.localRotation = Quaternion.Euler(0, giro, 0);
        tramo.gameObject.AddComponent<MeshCollider>().sharedMesh = rampa;
        const int escalones = 10;
        float huella = LargoTramo / escalones;
        float alzada = Altura / 2 / escalones;
        for (int i = 0; i < escalones; i++)
        {
            float cx = (i + .5f) * huella;
            float cy = (i + 1) * alzada;
            Caja(tramo, "Peldaño", cx, cy - .13f, 0, huella + .006f, .26f, AnchoTramo, "Hormigon", false);
            Caja(tramo, "Borde antideslizante", cx - huella * .35f, cy + .006f, 0,
                .057f, .011f, AnchoTramo - .12f, "Marcas", false);
        }
        foreach (float lado in new[] { -1f, 1f })
        {
            float baranda = lado * (AnchoTramo / 2 - .025f);
            Baranda(tramo, new Vector3(.07f, .03f, baranda),
                new Vector3(LargoTramo - .07f, Altura / 2 - .03f, baranda));
        }
    }

    void Baranda(Transform padre, Vector3 a, Vector3 b, string materialPasamanos = "Metal")
    {
        Vector3 delta = b - a;
        GameObject pasamanos = Pieza(padre, "Pasamanos", (a + b) / 2 + Vector3.up * 1.03f,
            new Vector3(delta.magnitude, .075f, .07f), materialPasamanos);
        pasamanos.transform.localRotation = Quaternion.FromToRotation(Vector3.right, delta);
        GameObject travesano = Pieza(padre, "Travesaño", (a + b) / 2 + Vector3.up * .56f,
            new Vector3(delta.magnitude, .04f, .04f), "Metal", false);
        travesano.transform.localRotation = pasamanos.transform.localRotation;
        int divisiones = Mathf.Max(1, Mathf.CeilToInt(delta.magnitude / 1.05f));
        for (int i = 0; i <= divisiones; i++)
            Pieza(padre, "Montante baranda", Vector3.Lerp(a, b, (float)i / divisiones) + Vector3.up * .53f,
                new Vector3(.052f, 1.06f, .052f), "Perfil", false);
    }

    void ConstruirTecho()
    {
        Transform techo = Grupo("Techo", edificio.transform, Vector3.zero).transform;
        Franja(techo, "Cubierta", -24.18f, 24.18f, 18.03f, -8.14f, 8.14f, "Hormigon", .35f);
        foreach (float z in new[] { -8.16f, 8.16f })
            Caja(techo, "Pretil longitudinal", 0, 18.24f, z, 48.5f, .49f, .24f, "Coral");
        foreach (float x in new[] { -24.14f, 24.14f })
            Caja(techo, "Pretil de testero", x, 18.24f, 0, .26f, .49f, 16.4f, "Coral");
        foreach (float x in new[] { -15f, 15f })
            Caja(techo, "Caseta técnica", x, 18.58f, 3.7f, 3.1f, 1.1f, 2.8f, "Crema");
    }

    void ConstruirExterior()
    {
        Transform patio = Grupo("Patio", exterior.transform, Vector3.zero).transform;
        Transform verde = Grupo("Vegetacion", exterior.transform, Vector3.zero).transform;
        Transform caminos = Grupo("Caminos", exterior.transform, Vector3.zero).transform;
        Transform encuentro = Grupo("PuntoEncuentro", exterior.transform, new Vector3(-30, 0, .45f)).transform;
        Franja(patio, "Terreno", -38, 38, -.025f, -26, 31, "Cesped", .4f);
        Franja(patio, "Patio posterior", -23, 23, 0, 9, 24, "Pavimento");
        Franja(caminos, "Explanada de ingreso", -28, 28, 0, -16, -7.8f, "Pavimento");
        Franja(caminos, "Explanada frontal", -36, -23.8f, 0, -16, 24, "Ladrillo");
        Franja(caminos, "Camino peatonal este", 23.8f, 30, 0, -16, 24, "Pavimento");
        Franja(caminos, "Umbral al patio", -24, 24, 0, 7.82f, 9.20f, "Pavimento");
        Franja(caminos, "Cruce posterior", -30, 30, .002f, 22.5f, 25.0f, "Ladrillo");
        Franja(caminos, "Paseo frontal", -35, 35, .003f, -18.95f, -15.5f, "Ladrillo");
        Franja(caminos, "Borde vial", -38, 38, -.02f, -26, -19.0f, "Asfalto");
        for (int i = 0; i < 7; i++)
            Franja(caminos, "Marca peatonal", Entrada - 1.7f, Entrada + 1.7f, -.008f,
                -25.3f + .84f * i, -24.9f + .84f * i, "Marcas", .01f, false);

        foreach (Vector2 centro in new[] { new Vector2(-35, -9), new Vector2(-35, 8), new Vector2(33, -8),
            new Vector2(33, 9), new Vector2(-25, 27.2f), new Vector2(25, 27.2f),
            new Vector2(-20, -13.6f), new Vector2(10, -13.6f), new Vector2(18, 17) })
        {
            bool patioTrasero = centro.y > 9 && Mathf.Abs(centro.x) < 23;
            Jardinera(verde, centro.x, centro.y, patioTrasero ? 4.6f : 3.3f, 2.7f);
        }

        var random = new System.Random(52);
        Vector2[] arboles =
        {
            new Vector2(-33,-12), new Vector2(-33,-3), new Vector2(-34,8), new Vector2(-33,16),
            new Vector2(33,-10), new Vector2(34,1), new Vector2(33,11), new Vector2(34,20),
            new Vector2(-25,27), new Vector2(-15,27), new Vector2(15,27), new Vector2(25,27),
            new Vector2(-20,-13.6f), new Vector2(10,-13.6f), new Vector2(18,17)
        };
        for (int i = 0; i < arboles.Length; i++)
            Arbol(verde, arboles[i], i, random);

        foreach (float x in new[] { -20f, -12f, 11f, 21f })
            Instancia("BancoExterior", patio, new Vector3(x, 0, 23.65f), 180);
        foreach (float x in new[] { -29.4f, 29.4f })
            foreach (float z in new[] { -14f, -.5f, 12f, 22f })
                Farola(caminos, x, z);

        Transform parqueo = Grupo("Parqueo lateral", exterior.transform, Vector3.zero).transform;
        Franja(parqueo, "Estacionamiento", -12, 24, .013f, -16.9f, -11.4f, "Asfalto", .024f, false);
        for (int i = 0; i <= 10; i++)
        {
            float x = -11.5f + i * 3.43f;
            Caja(parqueo, "División", x, .027f, -14.15f, .057f, .012f, 5.03f, "Marcas", false);
            if (i == 1 || i == 3 || i == 6 || i == 8)
                Vehiculo(parqueo, x + 1.7f, -14.32f, i == 3 || i == 8 ? "CoralOscuro" : "CristalAzul");
        }

        Franja(encuentro, "Demarcación verde", -3.65f, 3.65f, .018f, -2.6f, 2.6f, "Salida", .024f, false);
        foreach (float x in new[] { -3.48f, 3.48f })
            Caja(encuentro, "Borde blanco", x, .03f, 0, .085f, .012f, 5.03f, "Enlucido", false);
        foreach (float z in new[] { -2.47f, 2.47f })
            Caja(encuentro, "Borde blanco", 0, .03f, z, 6.95f, .012f, .085f, "Enlucido", false);
        Texto(encuentro, "Marca suelo", "PUNTO DE ENCUENTRO", new Vector3(0, .041f, 0),
            0, 6.55f, 1.32f, 4.6f, "#FCEBC9");
        encuentro.Find("Marca suelo").localRotation = Quaternion.Euler(90, 0, 0);
        foreach (float x in new[] { -1.32f, 1.32f })
            Caja(encuentro, "Poste", x, 1.02f, 2.66f, .085f, 2.05f, .085f, "Metal");
        Caja(encuentro, "Cartel", 0, 1.86f, 2.66f, 2.88f, .5f, .09f, "Salida");
        Texto(encuentro, "Identificación", "PUNTO DE ENCUENTRO", new Vector3(0, 1.86f, 2.607f),
            0, 2.75f, .38f, 1.75f, "#FFF6DB");

        Transform salidas = Grupo("Salidas", edificio.transform, Vector3.zero).transform;
        Grupo("SalidaPrincipal", salidas, new Vector3(Entrada - .7f, 0, .45f));
        Grupo("SalidaEmergencia", salidas, new Vector3(Salida, 0, 8.41f));
        Transform principal = Grupo("Señal principal", salidas, new Vector3(Entrada + 1.12f, 0, .45f)).transform;
        principal.localRotation = Quaternion.Euler(0, -90, 0);
        Letrero(principal, "SALIDA PRINCIPAL", 0, 3.18f, 0, 3.16f, soporte: "Salida");
        Letrero(salidas, "SALIDA DE EMERGENCIA", Salida, 2.61f, 7.55f, 3.05f, soporte: "Salida");
        Letrero(salidas, "PATIO · PUNTO DE ENCUENTRO", Salida, 2.58f, 8.03f, 3.58f, true, "Salida");
        Letrero(salidas, "SALIDA AL PATIO", Salida, 2.58f, 2.62f, 2.72f, soporte: "Salida");
        for (int i = 0; i < 6; i++)
            Franja(caminos, "Banda del recorrido", Salida - .14f, Salida + .14f, .012f,
                9.5f + 1.4f * i, 10.26f + 1.4f * i, "Salida", .008f, false);
        for (int i = 0; i < 22; i++)
            Franja(caminos, "Franja de salida alternativa", -29.84f, -29.55f,
                .032f, 4 + i * .85f, 4.46f + i * .85f, "Salida", .008f, false);
    }

    void Vehiculo(Transform parqueo, float x, float z, string color)
    {
        Transform auto = Grupo("Automóvil", parqueo, new Vector3(x, 0, z)).transform;
        Caja(auto, "Carrocería", 0, .58f, 0, 1.76f, .57f, 4.10f, color);
        Caja(auto, "Cabina", 0, 1.04f, -.24f, 1.48f, .45f, 2.10f, "Apagado");
        Caja(auto, "Techo", 0, 1.29f, -.21f, 1.43f, .12f, 1.59f, color, false);
        foreach (float ruedaX in new[] { -.84f, .84f })
            foreach (float ruedaZ in new[] { -1.19f, 1.28f })
            {
                GameObject rueda = Pieza(auto, "Rueda", new Vector3(ruedaX, .30f, ruedaZ),
                    new Vector3(.57f, .105f, .57f), "Metal", false, PrimitiveType.Cylinder);
                rueda.transform.localRotation = Quaternion.Euler(0, 0, 90);
            }
    }

    void Jardinera(Transform padre, float x, float z, float ancho, float fondo)
    {
        Caja(padre, "Jardinera de hormigón", x, .12f, z, ancho, .24f, fondo, "Hormigon");
        Caja(padre, "Tierra", x, .243f, z, ancho - .2f, .034f, fondo - .2f, "Arena", false);
        for (int i = 0; i < 4; i++)
            Pieza(padre, "Seto", new Vector3(x + (i - 1.5f) * ancho * .19f, .44f, z + fondo * .28f),
                new Vector3(ancho * .31f, .48f, .68f), i % 2 == 0 ? "Follaje" : "FollajeClaro", false, PrimitiveType.Sphere);
    }

    void Arbol(Transform padre, Vector2 centro, int id, System.Random random)
    {
        Transform arbol = Grupo($"Árbol {id + 1:00}", padre, new Vector3(centro.x, 0, centro.y)).transform;
        float altura = 3.15f + (float)random.NextDouble() * 1.2f;
        Pieza(arbol, "Tronco", Vector3.up * altura * .50f, new Vector3(.36f, altura * .5f, .36f),
            "Tronco", true, PrimitiveType.Cylinder);
        for (int i = 0; i < 3; i++)
        {
            float ang = i * Mathf.PI * 2 / 3f + id;
            Vector3 direction = new Vector3(Mathf.Cos(ang) * 1.12f, 1.6f, Mathf.Sin(ang) * 1.12f);
            GameObject rama = Pieza(arbol, "Rama", new Vector3(0, altura * .62f, 0) + direction / 2,
                new Vector3(.17f, direction.magnitude / 2, .17f), "Tronco", false, PrimitiveType.Cylinder);
            rama.transform.localRotation = Quaternion.FromToRotation(Vector3.up, direction);
        }
        for (int i = 0; i < 7; i++)
        {
            float ang = i * 2.39996f + id;
            float radio = i < 5 ? 1.08f : .57f;
            float tam = 2.25f + (float)random.NextDouble() * .78f;
            string follaje = i % 3 == 0 ? "FollajeClaro" : i % 3 == 1 ? "Follaje" : "FollajeOscuro";
            Pieza(arbol, "Copa", new Vector3(Mathf.Cos(ang) * radio, altura + (i < 5 ? .2f : 1f),
                Mathf.Sin(ang) * radio), new Vector3(tam, tam * .73f, tam), follaje, false, PrimitiveType.Sphere);
        }
    }

    void Farola(Transform padre, float x, float z)
    {
        Pieza(padre, "Farola", new Vector3(x, 1.78f, z), new Vector3(.10f, 1.78f, .10f), "Metal",
            true, PrimitiveType.Cylinder);
        Caja(padre, "Cuerpo de farola", x, 3.54f, z, .48f, .15f, .48f, "Metal", false);
        Caja(padre, "Difusor de farola", x, 3.46f, z, .43f, .034f, .43f, "Luz", false);
    }

    static void Integrar(GameObject jugador, GameObject emergencia, GameObject sol)
    {
        Undo.RecordObject(jugador.transform, "Ubicar jugador");
        jugador.transform.SetPositionAndRotation(new Vector3(-22.18f, .04f, -.35f), Quaternion.Euler(0, 90, 0));
        MonoBehaviour limite = (MonoBehaviour)jugador.GetComponent("LimiteEscenario");
        var datos = new SerializedObject(limite);
        datos.FindProperty("limites").boundsValue = new Bounds(new Vector3(0, 7.4f, 2), new Vector3(75, 24, 57));
        datos.ApplyModifiedProperties();

        Ubicar(emergencia.transform.Find("Fuego_1"), new Vector3(-14.5f, .04f, -3.98f));
        Ubicar(emergencia.transform.Find("Fuego_2"), new Vector3(11.64f, 2 * Altura + .04f, 6.72f));
        Ubicar(emergencia.transform.Find("LucesAlarma/LuzAlarma_1"), new Vector3(-16.8f, 2.97f, .15f));
        Ubicar(emergencia.transform.Find("LucesAlarma/LuzAlarma_2"), new Vector3(15.3f, 2 * Altura + 2.97f, .15f));
        Undo.RecordObject(sol.transform, "Orientar luz natural");
        sol.transform.rotation = Quaternion.Euler(42, 25, 0);
        Light luz = sol.GetComponent<Light>();
        Undo.RecordObject(luz, "Iluminación exterior");
        luz.color = new Color(1, .94f, .84f);
        luz.intensity = 1.26f;
        RenderSettings.ambientIntensity = 1.05f;
    }

    static void Ubicar(Transform objeto, Vector3 posicion)
    {
        if (objeto == null) return;
        Undo.RecordObject(objeto, "Adaptar ubicación de emergencia");
        objeto.position = posicion;
        PrefabUtility.RecordPrefabInstancePropertyModifications(objeto);
    }

    NavMeshSurface HornearNavegacion()
    {
        var obj = Grupo("Navegacion_FICCT", edificio.transform, Vector3.zero);
        var superficie = obj.AddComponent<NavMeshSurface>();
        superficie.collectObjects = CollectObjects.Volume;
        superficie.center = new Vector3(0, 7.5f, 2);
        superficie.size = new Vector3(76, 20, 57);
        superficie.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        superficie.overrideVoxelSize = true;
        superficie.voxelSize = .12f;
        superficie.BuildNavMesh();
        NavMeshData data = superficie.navMeshData;
        if (data == null)
            throw new InvalidOperationException("No se generó una malla de navegación.");
        superficie.RemoveData();
        string ruta = Carpeta + "/Navegacion_FICCT.asset";
        NavMeshData anterior = AssetDatabase.LoadAssetAtPath<NavMeshData>(ruta);
        if (anterior != null)
        {
            EditorUtility.CopySerialized(data, anterior);
            Object.DestroyImmediate(data);
            superficie.navMeshData = anterior;
        }
        else
            AssetDatabase.CreateAsset(data, ruta);
        superficie.AddData();
        return superficie;
    }
}
