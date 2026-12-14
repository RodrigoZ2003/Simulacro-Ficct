using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class IntegrarSimulacro
{
    const string Recursos = "Assets/FICCT";
    const float AlturaPiso = 3.6f;
    readonly Color fondo = new Color(.055f, .108f, .129f, .94f);
    readonly Color tinta = new Color(.91f, .95f, .94f, 1);
    readonly Color verde = new Color(.37f, .86f, .63f, 1);
    Transform edificio;
    Transform emergencia;
    Transform jugador;
    Transform hud;
    GestorEmergencia gestor;
    MisionesEvacuacion misiones;
    PuntoEncuentro encuentro;
    BloqueoRuta bloqueo;
    Camera camara;
    TMP_FontAsset fuente;
    Material piel;
    Material pelo;
    Material pantalon;
    Material metal;
    Material rojo;
    Material[] ropa;

    public static object Instalar() => new IntegrarSimulacro().Configurar();

    object Configurar()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Salir de Play Mode.");
        edificio = Buscar("/Edificio_FICCT");
        emergencia = Buscar("/Emergencia");
        jugador = Buscar("/Jugador");
        hud = Buscar("/HUD");
        if (edificio.Find("Piso04") == null) throw new InvalidOperationException("Se requieren los cinco niveles.");
        gestor = Buscar("/Emergencia/GestorEmergencia").GetComponent<GestorEmergencia>();
        camara = jugador.GetComponentInChildren<Camera>();
        fuente = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        metal = Mat("Metal");
        rojo = Mat("CoralOscuro");
        PrepararMateriales();

        var gestores = Reemplazar("Gestores", null);
        misiones = gestores.AddComponent<MisionesEvacuacion>();
        Transform sitio = Buscar("/Exterior/PuntoEncuentro");
        Transform zona = Reemplazar("Zona de llegada", sitio).transform;
        zona.gameObject.layer = 2;
        var caja = zona.gameObject.AddComponent<BoxCollider>();
        caja.center = new Vector3(0, 1.02f, 0);
        caja.size = new Vector3(7.08f, 2.12f, 4.86f);
        caja.isTrigger = true;
        var cuerpoZona = zona.gameObject.AddComponent<Rigidbody>();
        cuerpoZona.isKinematic = true;
        cuerpoZona.useGravity = false;
        encuentro = zona.gameObject.AddComponent<PuntoEncuentro>();
        Aplicar(encuentro, so => Ref(so, "gestor", gestor));
        Aplicar(misiones, so => Ref(so, "zona", encuentro));

        var personas = CrearPersonas(sitio);
        var interactuables = Reemplazar("Interactuables", null).transform;
        CrearPulsadores(interactuables);
        ExtintorJugador extintor = CrearExtintores(interactuables);
        FijarEquipos();
        InteraccionJugador interaccion = Obtener<InteraccionJugador>(jugador.gameObject);
        Aplicar(interaccion, so => { Ref(so, "gestor", gestor); Ref(so, "camara", camara); Ref(so, "extintor", extintor); });

        LucesAlarma luces = ConfigurarLuces();
        HumoAmbiente humo = emergencia.Find("HumoAmbiente").GetComponent<HumoAmbiente>();
        Aplicar(humo, so => { Float(so, "densidadMaxima", .019f); Float(so, "segundosHastaMaximo", 66); });
        bloqueo = CrearBloqueo();
        var propagacion = PrepararPropagacion(out Fuego pequeno, out Fuego grande);

        AudioSource alarma = Obtener<AudioSource>(gestor.gameObject);
        alarma.resource = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Alarma.wav");
        alarma.playOnAwake = false;
        alarma.loop = true;
        alarma.spatialBlend = 0;
        alarma.volume = .24f;
        SaludJugador salud = jugador.GetComponent<SaludJugador>();
        Aplicar(salud, so => Ref(so, "gestor", gestor));
        Aplicar(gestor, so =>
        {
            Float(so, "segundosAntesDeEmpezar", 20); Ref(so, "alarma", alarma); Ref(so, "salud", salud);
            Ref(so, "controlador", jugador.GetComponent<ControladorPrimeraPersona>()); Ref(so, "misiones", misiones);
            Refs(so, "personas", personas);
        });
        RehacerEvento(pequeno.Encender, grande.Encender, luces.Activar, humo.Activar, propagacion.Activar, bloqueo.Programar);
        ConstruirHud(salud, extintor, interaccion);
        int placas = IntegrarSenales();

        AssetDatabase.SaveAssets();
        var escena = edificio.gameObject.scene;
        EditorSceneManager.MarkSceneDirty(escena);
        return new { personas = personas.Length, normales = personas.Count(p => !p.RequiereRescate), placas,
            clip = alarma.resource != null, shader = AssetDatabase.LoadAssetAtPath<Material>(Recursos + "/Materiales/SenalEvacuacion.mat")?.shader.name };
    }

    static Transform Buscar(string ruta) => GameObject.Find(ruta)?.transform ??
        throw new InvalidOperationException("No se encontró " + ruta);
    static GameObject Nuevo(string nombre, Transform padre, Vector3 posicion = default)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = posicion;
        return go;
    }
    static GameObject Reemplazar(string nombre, Transform padre)
    {
        Transform anterior = padre == null ? GameObject.Find("/" + nombre)?.transform : padre.Find(nombre);
        if (anterior != null) Undo.DestroyObjectImmediate(anterior.gameObject);
        return Nuevo(nombre, padre);
    }
    static T Obtener<T>(GameObject objeto) where T : Component =>
        objeto.TryGetComponent(out T componente) ? componente : objeto.AddComponent<T>();
    static void Aplicar(Object objeto, Action<SerializedObject> asignar)
    {
        var so = new SerializedObject(objeto);
        asignar(so);
        so.ApplyModifiedProperties();
        PrefabUtility.RecordPrefabInstancePropertyModifications(objeto);
        EditorUtility.SetDirty(objeto);
    }
    static void Ref(SerializedObject so, string nombre, Object valor) => so.FindProperty(nombre).objectReferenceValue = valor;
    static void Float(SerializedObject so, string nombre, float valor) => so.FindProperty(nombre).floatValue = valor;
    static void Bool(SerializedObject so, string nombre, bool valor) => so.FindProperty(nombre).boolValue = valor;
    static void Vec(SerializedObject so, string nombre, Vector3 valor) => so.FindProperty(nombre).vector3Value = valor;
    static void Str(SerializedObject so, string nombre, string valor) => so.FindProperty(nombre).stringValue = valor;
    static void Refs<T>(SerializedObject so, string nombre, IReadOnlyList<T> valores) where T : Object
    {
        var lista = so.FindProperty(nombre);
        lista.arraySize = valores.Count;
        for (int i = 0; i < valores.Count; i++) lista.GetArrayElementAtIndex(i).objectReferenceValue = valores[i];
    }
    static Material Mat(string nombre) =>
        AssetDatabase.LoadAssetAtPath<Material>(Recursos + "/Materiales/" + nombre + ".mat");

    static Material CrearMaterial(string nombre, Color color, string shader = "Universal Render Pipeline/Lit")
    {
        string ruta = Recursos + "/Materiales/" + nombre + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(Shader.Find(shader));
            AssetDatabase.CreateAsset(m, ruta);
        }
        m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", .23f);
        EditorUtility.SetDirty(m);
        return m;
    }
    Color Hex(string hex) { ColorUtility.TryParseHtmlString(hex, out Color r); return r; }

    void PrepararMateriales()
    {
        piel = CrearMaterial("EstudiantePiel", Hex("#B9815A"));
        pelo = CrearMaterial("EstudianteCabello", Hex("#332A25"));
        pantalon = CrearMaterial("EstudiantePantalon", Hex("#2B4551"));
        ropa = new[] { "#496F89", "#8C4C61", "#59794C", "#C4975D", "#5E5790", "#C46940" }
            .Select((color, i) => CrearMaterial("EstudianteRopa" + i, Hex(color))).ToArray();
    }

    static GameObject Pieza(Transform p, string n, Vector3 pos, Vector3 medida, Material mat,
        PrimitiveType forma = PrimitiveType.Cube, bool colision = false)
    {
        var go = GameObject.CreatePrimitive(forma);
        go.name = n;
        go.transform.SetParent(p, false);
        go.transform.localPosition = pos;
        go.transform.localScale = medida;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!colision) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    GameObject PrefabPersona()
    {
        string ruta = Recursos + "/Prefabs/EstudianteFICCT.prefab";
        var previo = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        if (previo != null)
        {
            GameObject editable = PrefabUtility.LoadPrefabContents(ruta);
            try
            {
                foreach (Transform pieza in editable.GetComponentsInChildren<Transform>())
                {
                    float alto = pieza.name == "Camisa" ? .31f : pieza.name == "Pantalón" ? .34f :
                        pieza.name == "Brazo" ? .24f : 0;
                    if (alto > 0) pieza.localScale = new Vector3(pieza.localScale.x, alto, pieza.localScale.z);
                }
                return PrefabUtility.SaveAsPrefabAsset(editable, ruta);
            }
            finally { PrefabUtility.UnloadPrefabContents(editable); }
        }
        GameObject go = Nuevo("EstudianteFICCT", null);
        try
        {
            var cuerpo = Nuevo("Cuerpo", go.transform).transform;
            Pieza(cuerpo, "Camisa", new Vector3(0, 1.13f, 0), new Vector3(.47f, .31f, .27f), ropa[0], PrimitiveType.Capsule);
            Pieza(cuerpo, "Cabeza", new Vector3(0, 1.60f, .012f), new Vector3(.255f, .30f, .25f), piel, PrimitiveType.Sphere);
            Pieza(cuerpo, "Cabello", new Vector3(0, 1.69f, -.028f), new Vector3(.257f, .17f, .25f), pelo, PrimitiveType.Sphere);
            Pieza(cuerpo, "Mochila", new Vector3(0, 1.13f, -.155f), new Vector3(.34f, .46f, .16f), pantalon);
            foreach (int lado in new[] { -1, 1 })
            {
                Transform pierna = Nuevo(lado < 0 ? "Pierna izquierda" : "Pierna derecha",
                    cuerpo, new Vector3(lado * .108f, .78f, 0)).transform;
                Pieza(pierna, "Pantalón", new Vector3(0, -.34f, 0), new Vector3(.155f, .34f, .18f), pantalon, PrimitiveType.Capsule);
                Pieza(pierna, "Calzado", new Vector3(0, -.701f, .047f), new Vector3(.155f, .13f, .267f), metal, PrimitiveType.Cube);
                GameObject brazo = Pieza(cuerpo, "Brazo", new Vector3(lado * .256f, 1.126f, .003f),
                    new Vector3(.126f, .24f, .13f), ropa[0], PrimitiveType.Capsule);
                brazo.transform.localRotation = Quaternion.Euler(0, 0, lado * 12);
                Pieza(cuerpo, "Mano", new Vector3(lado * .303f, .864f, .01f), new Vector3(.10f, .142f, .111f), piel, PrimitiveType.Sphere);
                Pieza(cuerpo, "Ojo", new Vector3(lado * .05f, 1.607f, .129f), new Vector3(.027f, .027f, .016f), pelo, PrimitiveType.Sphere);
            }
            var col = go.AddComponent<CapsuleCollider>();
            col.isTrigger = true;
            col.center = Vector3.up * .88f;
            col.height = 1.76f;
            col.radius = .29f;
            var agente = go.AddComponent<NavMeshAgent>();
            agente.radius = .29f;
            agente.height = 1.78f;
            agente.speed = 1.35f;
            agente.acceleration = 10;
            agente.angularSpeed = 420;
            agente.stoppingDistance = .24f;
            var componente = go.AddComponent<PersonaEvacuando>();
            Aplicar(componente, so =>
            {
                Ref(so, "cuerpo", cuerpo);
                Ref(so, "piernaIzquierda", cuerpo.Find("Pierna izquierda"));
                Ref(so, "piernaDerecha", cuerpo.Find("Pierna derecha"));
            });
            return PrefabUtility.SaveAsPrefabAsset(go, ruta);
        }
        finally { Object.DestroyImmediate(go); }
    }

    PersonaEvacuando[] CrearPersonas(Transform sitio)
    {
        GameObject prefab = PrefabPersona();
        Transform grupo = Reemplazar("Personas", null).transform;
        Transform normales = Nuevo("NPCNormales", grupo).transform;
        Transform orientacion = Nuevo("NPCDesorientado", grupo).transform;
        Transform rescates = Nuevo("NPCRescatables", grupo).transform;
        string[] nombres = { "Valeria", "Mateo", "Lucía" };
        var lista = new PersonaEvacuando[23];
        for (int i = 0; i < lista.Length; i++)
        {
            bool rescate = i >= 20;
            bool orientar = i == 19;
            int j = i % 4;
            int piso = rescate ? (i == 20 ? 1 : i == 21 ? 2 : 4) : orientar ? 0 : i / 4;
            float y = piso * AlturaPiso;
            float x = new[] { -14.5f, -5.35f, 4.70f, 11.85f }[j];
            Vector3 posicion = new Vector3(x, y, .42f + (i % 3 - 1) * .56f);
            if (orientar) posicion = new Vector3(-19.6f, 0, 1.06f);
            if (rescate)
                posicion = new[] { new Vector3(-12.4f, y, -1.18f), new Vector3(6.3f, y, 1.23f),
                    new Vector3(11.8f, y, -1.10f) }[i - 20];
            if (!NavMesh.SamplePosition(posicion, out var muestra, 1.25f, NavMesh.AllAreas))
                throw new InvalidOperationException("Sin NavMesh para estudiante " + (i + 1));
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, rescate ? rescates : orientar ? orientacion : normales);
            string nombre = rescate ? nombres[i - 20] : orientar ? "Alex" : $"Estudiante {i + 1:00}";
            go.name = nombre;
            go.transform.SetPositionAndRotation(muestra.position, Quaternion.Euler(0, (i * 117) % 360, 0));
            Transform cuerpo = go.transform.Find("Cuerpo");
            cuerpo.localScale = Vector3.one * (.91f + (i % 5) * .045f);
            if (orientar || rescate) go.transform.rotation = Quaternion.identity;
            Material camiseta = ropa[rescate ? 5 : i % (ropa.Length - 1)];
            foreach (Renderer renderer in cuerpo.GetComponentsInChildren<Renderer>())
                if (renderer.name == "Camisa" || renderer.name == "Brazo") renderer.sharedMaterial = camiseta;
            if (rescate || orientar)
                TextoMundo(cuerpo, "Identificación", rescate ? "AYUDA · " + nombre.ToUpperInvariant() : "ORIENTACIÓN · ALEX",
                    new Vector3(0, 1.96f, -.06f), 180, 1.85f, 1.2f, Hex("#FFCF89"));
            var agente = go.GetComponent<NavMeshAgent>();
            agente.avoidancePriority = 22 + i * 7 % 61;
            var persona = go.GetComponent<PersonaEvacuando>();
            lista[i] = persona;
            Vector3[] puntos = RutaDiaria(piso, x, j, muestra.position);
            int n = rescate ? i - 20 : i + 3;
            Aplicar(persona, so =>
            {
                Ref(so, "puntoEncuentro", sitio); Ref(so, "jugador", jugador); Ref(so, "misiones", misiones); Ref(so, "gestor", gestor);
                Ref(so, "identificacion", cuerpo.Find("Identificación")?.gameObject);
                Str(so, "nombreEstudiante", nombre); Bool(so, "rescatable", rescate); Bool(so, "desorientado", orientar);
                Float(so, "velocidadNormal", 1.05f + (i % 6) * .13f);
                Float(so, "velocidadEmergencia", 2.05f + (i % 7) * .18f);
                Float(so, "pausaInicial", .22f + (i * 9 % 13) * .4f); Float(so, "pausaEnDestino", .65f + (i % 5) * .56f);
                Vec(so, "desplazamientoEncuentro", new Vector3((n % 6 - 2.5f) * .99f, 0, (n / 6 - 1.5f) * .99f));
                SerializedProperty ruta = so.FindProperty("recorrido");
                ruta.arraySize = puntos.Length;
                for (int k = 0; k < puntos.Length; k++) ruta.GetArrayElementAtIndex(k).vector3Value = puntos[k];
            });
        }
        return lista;
    }

    Vector3[] RutaDiaria(int piso, float x, int orden, Vector3 inicio)
    {
        float y = piso * AlturaPiso;
        Transform nivel = edificio.Find(piso == 0 ? "PlantaBaja/Aulas" : $"Piso{piso:00}/Aulas");
        Transform sala = piso == 0 ? nivel.Find("Biblioteca") :
            nivel.Find((piso == 4 ? "Laboratorio " : "Aula ") + piso + (orden * 2 + 1));
        float entradaX = piso == 0 ? -13.3f : sala.Cast<Transform>().First(t =>
            t.name == (piso == 4 ? "LAB " : "AULA ") + piso + (orden * 2 + 1)).position.x;
        return new[] { new Vector3(x - 2.9f, y, .6f), new Vector3(entradaX, y, -1.32f),
            new Vector3(entradaX + .05f, y, -3.38f), new Vector3(entradaX, y, -.24f), inicio };
    }

    void TextoMundo(Transform raiz, string nombre, string mensaje, Vector3 posicion, float giro,
        float ancho, float tamano, Color color)
    {
        var go = Nuevo(nombre, raiz, posicion);
        go.transform.localRotation = Quaternion.Euler(0, giro, 0);
        var tmp = go.AddComponent<TextMeshPro>();
        tmp.font = fuente;
        tmp.text = mensaje;
        tmp.color = color;
        tmp.fontSize = tamano;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.rectTransform.sizeDelta = new Vector2(ancho, .35f);
    }

    void CrearPulsadores(Transform objetos)
    {
        Transform grupo = Nuevo("PulsadoresAlarma", objetos).transform;
        for (int i = 0; i < AnclajesAlarma.Length; i++)
        {
            GameObject go = Nuevo("Pulsador " + (i + 1), grupo);
            BoxCollider col = go.AddComponent<BoxCollider>(); col.size = new Vector3(.36f, .41f, .16f);
            col.isTrigger = true;
            Pieza(go.transform, "Caja roja", Vector3.zero, new Vector3(.32f, .33f, .130f), rojo);
            Pieza(go.transform, "Marco blanco", new Vector3(0, -.025f, .069f), new Vector3(.24f, .139f, .025f), Mat("Crema"));
            Pieza(go.transform, "Pulsador", new Vector3(0, -.028f, .088f), new Vector3(.078f, .074f, .026f), rojo);
            TextoMundo(go.transform, "Rótulo", "ALARMA", new Vector3(0, .28f, .027f), 180, .8f, 1.18f, Hex("#FCAC8D"));
            Aplicar(go.AddComponent<PulsadorAlarma>(), so => { Ref(so, "gestor", gestor); Ref(so, "misiones", misiones); });
        }
    }

    ExtintorJugador CrearExtintores(Transform objetos)
    {
        Transform grupo = Nuevo("Extintores", objetos).transform;
        for (int i = 0; i < AnclajesExtintor.Length; i++)
        {
            GameObject ext = Nuevo("Extintor", grupo);
            DibujarExtintor(ext.transform);
            BoxCollider col = ext.AddComponent<BoxCollider>(); col.size = new Vector3(.47f, .76f, .37f);
            col.isTrigger = true;
            ext.AddComponent<ExtintorRecogible>();
            TextoMundo(ext.transform, "Identificación", "EXTINTOR", Vector3.up * .65f, 180, 1.2f, 1.25f, Hex("#EF927E"));
        }
        GameObject equipado = Reemplazar("Extintor equipado", camara.transform);
        equipado.transform.localPosition = new Vector3(.47f, -.40f, .90f);
        equipado.transform.localRotation = Quaternion.Euler(-14, -15, -16);
        equipado.transform.localScale = Vector3.one * .8f;
        DibujarExtintor(equipado.transform);
        var salida = Nuevo("Espuma", equipado.transform, new Vector3(0, .15f, .2f));
        salida.transform.localRotation = Quaternion.Euler(7, 0, 0);
        ParticleSystem espuma = Particulas(salida, "EspumaFICCT", new Color(.91f, .95f, .97f, .65f),
            115, .64f, 9.6f, .13f, 11);
        var extintor = Obtener<ExtintorJugador>(jugador.gameObject);
        Aplicar(extintor, so =>
        {
            Ref(so, "gestor", gestor); Ref(so, "camara", camara); Ref(so, "modelo", equipado); Ref(so, "espuma", espuma);
        });
        equipado.SetActive(false);
        return extintor;
    }

    // Coordenada horizontal y sentido de la normal del muro en cada nivel.
    static readonly (float x, int normal)[] AnclajesAlarma =
        { (-17.06f, 1), (12.10f, 1), (-6.35f, 1), (12.10f, -1), (6.17f, 1) };
    static readonly (float x, int normal)[] AnclajesExtintor =
        { (-15.08f, 1), (-5.61f, 1), (9.32f, 1), (-5.61f, 1), (9.32f, -1) };

    public static object FijarEquipos()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Salir de Play Mode.");
        Transform raiz = Buscar("/Interactuables");
        var pulsadores = raiz.Find("PulsadoresAlarma").GetComponentsInChildren<PulsadorAlarma>();
        var extintores = raiz.Find("Extintores").GetComponentsInChildren<ExtintorRecogible>();
        if (pulsadores.Length != AnclajesAlarma.Length || extintores.Length != AnclajesExtintor.Length)
            throw new InvalidOperationException("Se esperaba un equipo de cada tipo por nivel.");
        Physics.SyncTransforms();
        var muros = Buscar("/Edificio_FICCT").GetComponentsInChildren<BoxCollider>()
            .Where(c => c.name == "Muro de aula" || c.name == "Cabina cerrada").ToArray();
        var ubicaciones = new List<(Transform equipo, Vector3 cara, Vector3 normal, bool extintor)>();
        void Localizar(Transform equipo, (float x, int normal) anclaje, int nivel, bool extintor)
        {
            var normal = Vector3.forward * anclaje.normal;
            var centro = new Vector3(anclaje.x, AlturaPiso * nivel + (extintor ? 1.00f : 1.30f), 0);
            float ancho = extintor ? .56f : .356f;
            var muro = muros.Select(c => c.bounds).Single(b =>
                b.min.x <= centro.x - ancho / 2 && b.max.x >= centro.x + ancho / 2 &&
                b.min.y < centro.y - .36f && b.max.y > centro.y + .65f &&
                Mathf.Abs(b.center.z) < 2.6f && b.center.z * anclaje.normal < 0);
            centro.z = anclaje.normal > 0 ? muro.max.z : muro.min.z;
            ubicaciones.Add((equipo, centro, normal, extintor));
        }
        for (int i = 0; i < pulsadores.Length; i++)
        {
            Localizar(pulsadores[i].transform, AnclajesAlarma[i], i, false);
            Localizar(extintores[i].transform, AnclajesExtintor[i], i, true);
        }
        Undo.IncrementCurrentGroup();
        int grupo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Montar los equipos en los muros del pasillo");
        var soportes = Reemplazar("Soportes de pared", raiz).transform;
        var metal = Mat("Metal");
        var rojo = Mat("CoralOscuro");
        var borde = Mat("Marcas");
        foreach (var punto in ubicaciones)
        {
            Transform equipo = punto.equipo;
            bool ext = punto.extintor;
            var giro = Quaternion.LookRotation(punto.normal);
            var baseMural = Nuevo("Soporte " + equipo.name, soportes).transform;
            baseMural.SetPositionAndRotation(punto.cara, giro);
            Undo.RecordObject(equipo, "Alinear equipo");
            equipo.SetPositionAndRotation(punto.cara + punto.normal * (ext ? .16f : .085f), giro);
            if (ext)
            {
                Pieza(baseMural, "Carril metálico", new Vector3(0, .01f, .015f), new Vector3(.18f, .69f, .03f), metal);
                Pieza(baseMural, "Bandeja", new Vector3(0, -.318f, .155f), new Vector3(.31f, .034f, .31f), metal);
                Pieza(baseMural, "Labio frontal", new Vector3(0, -.286f, .298f), new Vector3(.31f, .046f, .024f), metal);
                foreach (float lado in new[] { -1f, 1f })
                    Pieza(baseMural, "Abrazadera", new Vector3(lado * .125f, .125f, .085f),
                        new Vector3(.022f, .042f, .17f), metal);
            }
            else Pieza(baseMural, "Base del pulsador", new Vector3(0, 0, .01f), new Vector3(.356f, .37f, .02f), metal);

            float y = ext ? .535f : .27f;
            float ancho = ext ? .56f : .356f;
            float alto = ext ? .17f : .13f;
            Pieza(baseMural, "Borde de placa", new Vector3(0, y, .009f), new Vector3(ancho, alto, .018f), borde);
            Pieza(baseMural, "Placa", new Vector3(0, y, .021f), new Vector3(ancho - .018f, alto - .018f, .006f), rojo);
            var texto = equipo.GetComponentInChildren<TextMeshPro>();
            Undo.RecordObjects(new Object[] { texto, texto.rectTransform }, "Ajustar rótulo");
            texto.transform.SetPositionAndRotation(baseMural.TransformPoint(0, y, .026f),
                giro * Quaternion.Euler(0, 180, 0));
            texto.rectTransform.sizeDelta = new Vector2(ancho - .04f, alto - .022f);
            texto.fontSize = ext ? .87f : .64f;
            texto.color = Color.white;
        }
        Undo.RegisterCreatedObjectUndo(soportes.gameObject, "Añadir soportes");
        EditorSceneManager.MarkSceneDirty(raiz.gameObject.scene);
        Undo.CollapseUndoOperations(grupo);
        Physics.SyncTransforms();
        return new { equipos = ubicaciones.Count, soportes = soportes.childCount };
    }

    void DibujarExtintor(Transform raiz)
    {
        Pieza(raiz, "Cilindro", new Vector3(0, -.025f, 0), new Vector3(.246f, .276f, .246f), rojo, PrimitiveType.Cylinder);
        Pieza(raiz, "Válvula", new Vector3(0, .267f, 0), new Vector3(.10f, .13f, .105f), metal);
        Pieza(raiz, "Manija", new Vector3(0, .339f, .018f), new Vector3(.23f, .041f, .09f), metal);
        Pieza(raiz, "Etiqueta", new Vector3(0, .008f, .119f), new Vector3(.142f, .18f, .022f), Mat("Crema"));
        Pieza(raiz, "Boquilla", new Vector3(.08f, .232f, .109f), new Vector3(.061f, .061f, .27f), metal);
    }

    ParticleSystem Particulas(GameObject go, string nombreMat, Color color, float tasa, float vida,
        float velocidad, float tamano, float apertura)
    {
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true; main.playOnAwake = false; main.startLifetime = vida; main.startSpeed = velocidad;
        main.startSize = new ParticleSystem.MinMaxCurve(tamano * .55f, tamano);
        main.startColor = color; main.maxParticles = 150; main.simulationSpace = ParticleSystemSimulationSpace.World;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = apertura; shape.radius = .09f;
        var emission = ps.emission; emission.rateOverTime = tasa;
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        Material material = AssetDatabase.LoadAssetAtPath<Material>(Recursos + "/Materiales/" + nombreMat + ".mat");
        if (material == null)
        {
            Material muestra = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_Humo.mat");
            material = new Material(muestra) { name = nombreMat };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
            AssetDatabase.CreateAsset(material, Recursos + "/Materiales/" + nombreMat + ".mat");
        }
        renderer.sharedMaterial = material;
        return ps;
    }

    LucesAlarma ConfigurarLuces()
    {
        Transform grupo = Reemplazar("LucesEmergencia", emergencia).transform;
        var luces = new List<Light>();
        for (int p = 0; p < 5; p++)
            foreach (float x in new[] { -19f, -8f, 4f, 17f })
            {
                Light luz = Nuevo($"Baliza {p}-{x}", grupo, new Vector3(x, p * AlturaPiso + 2.94f, .35f)).AddComponent<Light>();
                luz.type = LightType.Point;
                luz.range = x < -18 || x > 16 ? 9f : 8f;
                luz.color = x < -18 || x > 16 ? Hex("#FF4A34") : Hex("#FFE0AA");
                luz.shadows = LightShadows.None;
                luz.intensity = 4.8f;
                luz.enabled = false;
                luces.Add(luz);
            }
        Transform original = emergencia.Find("LucesAlarma");
        var alarmas = original.GetComponent<LucesAlarma>();
        foreach (var luz in original.GetComponentsInChildren<Light>()) luz.enabled = false;
        Aplicar(alarmas, so =>
        {
            Refs(so, "luces", luces);
            Refs(so, "lucesNormales", edificio.GetComponentsInChildren<Light>().Where(l => l.type == LightType.Point).ToArray());
            Refs(so, "difusoresNormales", edificio.GetComponentsInChildren<Renderer>().Where(r => r.name == "Difusor").ToArray());
            Ref(so, "difusorApagado", Mat("Perfil")); Float(so, "intensidadMaxima", 6.6f); Float(so, "velocidad", .81f);
        });
        return alarmas;
    }

    BloqueoRuta CrearBloqueo()
    {
        Transform grupo = Reemplazar("Bloqueos", emergencia).transform;
        GameObject escombros = Nuevo("Derrumbe ruta A", grupo, new Vector3(-20.025f, .48f, 3.61f));
        var col = escombros.AddComponent<BoxCollider>(); col.center = Vector3.up * .66f;
        col.size = new Vector3(1.68f, 1.98f, 2.65f);
        var nav = escombros.AddComponent<NavMeshObstacle>();
        nav.shape = NavMeshObstacleShape.Box; nav.center = col.center; nav.size = col.size;
        nav.carving = true; nav.carveOnlyStationary = false;
        for (int i = 0; i < 5; i++)
        {
            GameObject bloque = Pieza(escombros.transform, "Hormigón caído", new Vector3(i % 2 * .4f, .22f + i * .21f, (i - 2) * .31f),
                new Vector3(.91f, .45f, 1.35f), i % 2 == 0 ? Mat("Hormigon") : Mat("Grafito"));
            bloque.transform.localRotation = Quaternion.Euler(i * 6, i * 27, 16 * (i % 3));
        }
        escombros.SetActive(false);
        var ruta = grupo.gameObject.AddComponent<BloqueoRuta>();
        Aplicar(ruta, so => { Ref(so, "gestor", gestor); Ref(so, "escombros", escombros); Float(so, "demora", 25); });
        return ruta;
    }

    PropagacionEmergencia PrepararPropagacion(out Fuego pequeno, out Fuego grande)
    {
        Transform futuros = Reemplazar("Focos adicionales", emergencia).transform;
        pequeno = emergencia.Find("Fuego_1").GetComponent<Fuego>();
        grande = emergencia.Find("Fuego_2").GetComponent<Fuego>();
        Fuego futuro = Foco(futuros, "Fuego_3 · Piso 3", new Vector3(-10.85f, 10.85f, 6.70f));
        Fuego futuro2 = Foco(futuros, "Fuego_4 · Piso 1", new Vector3(14.2f, 3.64f, -6.89f));
        Fuego grandeInicial = grande;
        foreach (Fuego fuego in new[] { pequeno, grande, futuro, futuro2 })
        {
            Aplicar(fuego, so =>
            {
                Ref(so, "gestor", gestor);
                so.FindProperty("tamano").enumValueIndex = fuego == grandeInicial ? 1 : 0;
            });
            if (fuego.TryGetComponent(out NavMeshObstacle agente)) agente.enabled = false;
            if (fuego.TryGetComponent(out AudioSource audio)) { audio.playOnAwake = false; audio.spatialBlend = 1; audio.volume = .34f; }
        }
        Transform humos = Reemplazar("ZonasHumo", emergencia).transform;
        ZonaHumo inicial = HumoLocal(humos, "Biblioteca y pasillo", new Vector3(-7.1f, 0, .6f), new Vector3(5.4f, 2.4f, 2.8f));
        ZonaHumo arriba = HumoLocal(humos, "Piso 2", new Vector3(9.4f, 7.2f, .8f), new Vector3(5, 2.4f, 2.3f));
        ZonaHumo piso3 = HumoLocal(humos, "Piso 3", new Vector3(-10.5f, 10.8f, .8f), new Vector3(5.1f, 2.4f, 2.9f));
        ZonaHumo piso1 = HumoLocal(humos, "Piso 1", new Vector3(9.9f, 3.6f, .45f), new Vector3(4.9f, 2.4f, 2.75f));
        GameObject secuencia = Reemplazar("Propagacion", emergencia);
        var prop = secuencia.AddComponent<PropagacionEmergencia>();
        Aplicar(prop, so =>
        {
            Ref(so, "gestor", gestor);
            var etapas = so.FindProperty("etapas"); etapas.arraySize = 4;
            Etapa(etapas.GetArrayElementAtIndex(0), 3, null, inicial, 0, 0, false, "Incendio detectado cerca de la biblioteca");
            Etapa(etapas.GetArrayElementAtIndex(1), 13, emergencia.Find("Fuego_2").GetComponent<Fuego>(), arriba, 1.8f, 12, true, "El humo se extiende por el segundo piso");
            Etapa(etapas.GetArrayElementAtIndex(2), 23, futuro, piso3, 1.65f, 11, true, "Nuevo foco de incendio · piso 3");
            Etapa(etapas.GetArrayElementAtIndex(3), 38, futuro2, piso1, 1.2f, 9, false, "Nuevo foco de incendio · piso 1");
        });
        return prop;
    }

    Fuego Foco(Transform padre, string nombre, Vector3 pos)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Fuego.prefab");
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, padre);
        go.name = nombre; go.transform.localPosition = pos;
        return go.GetComponent<Fuego>();
    }

    ZonaHumo HumoLocal(Transform grupo, string nombre, Vector3 pos, Vector3 medidas)
    {
        GameObject go = Nuevo(nombre, grupo, pos);
        go.layer = 2;
        var trigger = go.AddComponent<BoxCollider>(); trigger.isTrigger = true; trigger.size = medidas;
        trigger.center = new Vector3(0, medidas.y / 2, 0);
        var rigidbody = go.AddComponent<Rigidbody>(); rigidbody.isKinematic = true; rigidbody.useGravity = false;
        var emisor = Nuevo("Humo visible", go.transform, new Vector3(0, 1.48f, 0));
        emisor.transform.localRotation = Quaternion.Euler(-65, 0, 0);
        var niebla = Particulas(emisor, "HumoLocalFICCT", new Color(.39f, .41f, .42f, .21f), 9, 5.7f, .52f, 1.42f, 62);
        var forma = niebla.shape; forma.radius = 1.1f;
        var zona = go.AddComponent<ZonaHumo>();
        Aplicar(zona, so => Ref(so, "particulas", niebla));
        return zona;
    }

    static void Etapa(SerializedProperty p, float s, Fuego f, ZonaHumo h, float intensidad,
        float duracion, bool grande, string aviso)
    {
        p.FindPropertyRelative("segundo").floatValue = s;
        p.FindPropertyRelative("fuego").objectReferenceValue = f;
        p.FindPropertyRelative("humo").objectReferenceValue = h;
        p.FindPropertyRelative("intensidad").floatValue = intensidad;
        p.FindPropertyRelative("duracionCrecimiento").floatValue = duracion;
        p.FindPropertyRelative("convertirEnGrande").boolValue = grande;
        p.FindPropertyRelative("aviso").stringValue = aviso;
    }

    void RehacerEvento(params UnityAction[] acciones)
    {
        var campo = typeof(GestorEmergencia).GetField("alIniciarEmergencia",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var evento = (UnityEvent)campo.GetValue(gestor);
        while (evento.GetPersistentEventCount() > 0) UnityEventTools.RemovePersistentListener(evento, 0);
        foreach (UnityAction accion in acciones) UnityEventTools.AddPersistentListener(evento, accion);
        EditorUtility.SetDirty(gestor);
    }

    int IntegrarSenales()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(Recursos + "/Materiales/SenalEvacuacion.mat");
        Transform nuevas = Reemplazar("Señalizacion dinámica", edificio).transform;
        var originales = edificio.GetComponentsInChildren<Renderer>()
            .Where(r => r.name.StartsWith("Placa SALIDA") || r.name.StartsWith("Placa ESCALERA")).ToList();
        for (int p = 0; p < 5; p++)
        {
            float y = 2.73f + p * AlturaPiso;
            foreach (int lado in new[] { -1, 1 })
            {
                string rotulo = lado < 0 ? "← ESCALERA A" : "ESCALERA B →";
                Vector3 posicion = new Vector3(lado * 3.6f, y, -2.108f);
                originales.Add(Pieza(nuevas, "Placa " + rotulo, posicion,
                    new Vector3(2.42f, .37f, .041f), Mat("Salida")).GetComponent<Renderer>());
                TextoMundo(nuevas, rotulo, rotulo, posicion + Vector3.forward * .024f, 180, 2.4f, 1.9f, tinta);
            }
        }
        foreach (Renderer placa in originales)
        {
            if (material != null) placa.sharedMaterial = material;
            bool perteneceA = placa.name.Contains("ESCALERA A");
            Aplicar(Obtener<SenalEvacuacion>(placa.gameObject), so =>
            {
                Ref(so, "placa", placa); Ref(so, "gestor", gestor); Ref(so, "ruta", perteneceA ? bloqueo : null);
            });
        }
        return originales.Count;
    }

    void ConstruirHud(SaludJugador salud, ExtintorJugador extintor, InteraccionJugador interaccion)
    {
        Transform previo = hud.Find("Interfaz simulacro");
        if (previo != null) Object.DestroyImmediate(previo.gameObject);
        RectTransform raiz = UI(hud, "Interfaz simulacro", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        RectTransform juego = UI(raiz, "Partida", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        RectTransform estado = Panel(juego, "Estado", new Vector2(.5f, 1), new Vector2(0, -42), new Vector2(450, 46), fondo);
        TMP_Text alerta = Etiqueta(estado, "Estado y cronómetro", "", 27, verde);
        TMP_Text vida = Etiqueta(UI(juego, "Vida actual", new Vector2(0, 1), new Vector2(188, -81), new Vector2(320, 26)),
            "Vida", "", 22, tinta, TextAlignmentOptions.Left);
        RectTransform objetivos = Panel(juego, "Objetivos", new Vector2(1, 1), new Vector2(-213, -119),
            new Vector2(386, 174), fondo);
        TMP_Text lista = Etiqueta(objetivos, "Lista", "", 22, tinta, TextAlignmentOptions.Left);
        lista.margin = new Vector4(19, 8, 9, 8);
        RectTransform equipo = Panel(juego, "Equipo", new Vector2(1, 0), new Vector2(-146, 50), new Vector2(240, 46), fondo);
        TMP_Text carga = Etiqueta(equipo, "Extintor", "", 21, verde);
        TMP_Text contexto = Etiqueta(UI(juego, "Contexto", new Vector2(.5f, .5f), new Vector2(0, -78), new Vector2(610, 51)),
            "Interacción E", "", 29, tinta);
        TMP_Text aviso = Etiqueta(UI(juego, "Aviso", new Vector2(.5f, 0), new Vector2(0, 121), new Vector2(940, 59)),
            "Notificación", "", 28, verde);
        Etiqueta(UI(juego, "Mira", new Vector2(.5f, .5f), Vector2.zero, new Vector2(28, 28)), "Punto", "+", 23, tinta);
        RectTransform intro = Panel(juego, "Introducción", new Vector2(.5f, 0), new Vector2(0, 109), new Vector2(980, 141), fondo);
        TMP_Text ayuda = Etiqueta(intro, "Objetivo y controles",
            "SIMULACRO DE INCENDIO  /  FICCT\nRescata a los estudiantes y evacúa al punto de encuentro.\nWASD · Mover   Ratón · Mirar   Shift · Correr   Ctrl · Agacharse\nE · Interactuar   Clic izq. · Usar extintor",
            26, tinta);
        ayuda.margin = new Vector4(20, 10, 20, 10);

        RectTransform resultado = UI(raiz, "Resultados", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image visera = resultado.gameObject.AddComponent<Image>(); visera.color = new Color(.025f, .046f, .055f, .984f);
        RectTransform tarjeta = Panel(resultado, "Informe", new Vector2(.5f, .5f), Vector2.zero, new Vector2(760, 590),
            new Color(.052f, .108f, .138f, 1));
        TMP_Text titulo = Etiqueta(UI(tarjeta, "Título", new Vector2(.5f, 1), new Vector2(0, -72), new Vector2(710, 80)),
            "Resultado", "", 47, verde);
        TMP_Text detalle = Etiqueta(UI(tarjeta, "Detalle", new Vector2(.5f, .5f), new Vector2(0, 12), new Vector2(605, 324)),
            "Misiones y tiempo", "", 28, tinta, TextAlignmentOptions.Left);
        RectTransform boton = Panel(tarjeta, "Reiniciar", new Vector2(.5f, 0), new Vector2(0, 65), new Vector2(300, 62), verde);
        Image botonImagen = boton.GetComponent<Image>(); botonImagen.raycastTarget = true;
        var reinicio = boton.gameObject.AddComponent<Button>(); reinicio.targetGraphic = botonImagen;
        Etiqueta(boton, "Etiqueta", "REINICIAR   /   R", 26, fondo);
        resultado.gameObject.SetActive(false);
        var interfaz = Obtener<HudSimulacro>(hud.gameObject);
        Aplicar(interfaz, so =>
        {
            Ref(so, "gestor", gestor); Ref(so, "misiones", misiones); Ref(so, "salud", salud);
            Ref(so, "extintor", extintor); Ref(so, "interaccion", interaccion);
            Ref(so, "estado", alerta); Ref(so, "vida", vida); Ref(so, "objetivos", lista);
            Ref(so, "equipo", carga); Ref(so, "contexto", contexto); Ref(so, "notificacion", aviso);
            Ref(so, "introduccion", intro.gameObject); Ref(so, "partida", juego.gameObject);
            Ref(so, "barraOriginal", hud.Find("BarraVida").gameObject);
            Ref(so, "resultados", resultado.gameObject); Ref(so, "tituloResultado", titulo);
            Ref(so, "detalleResultado", detalle); Ref(so, "reiniciar", reinicio);
        });
    }

    static RectTransform UI(Transform padre, string nombre, Vector2 a, Vector2 b, Vector2 offset, Vector2 tam)
    {
        var rect = new GameObject(nombre, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(padre, false); rect.anchorMin = a; rect.anchorMax = b;
        rect.anchoredPosition = offset; rect.sizeDelta = tam;
        return rect;
    }
    static RectTransform UI(Transform padre, string nombre, Vector2 ancla, Vector2 offset, Vector2 tam) =>
        UI(padre, nombre, ancla, ancla, offset, tam);
    static RectTransform Panel(Transform padre, string nombre, Vector2 ancla, Vector2 offset, Vector2 tam, Color color)
    {
        var rect = UI(padre, nombre, ancla, offset, tam);
        var imagen = rect.gameObject.AddComponent<Image>(); imagen.color = color; imagen.raycastTarget = false;
        return rect;
    }
    TMP_Text Etiqueta(Transform padre, string nombre, string texto, float tamano, Color color,
        TextAlignmentOptions alineacion = TextAlignmentOptions.Center)
    {
        var rect = UI(padre, nombre, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.font = fuente; tmp.text = texto; tmp.fontSize = tamano; tmp.alignment = alineacion;
        tmp.color = color; tmp.raycastTarget = false;
        return tmp;
    }
}
