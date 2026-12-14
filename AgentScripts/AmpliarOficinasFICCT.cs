using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public sealed class AmpliarOficinasFICCT
{
    const string Raiz = "Assets/FICCT";
    const float Oeste = -23.77f, Este = -17.25f, Frente = -2.25f, Fondo = -7.78f;
    const float Cota = .60f, Divisor = -20.49f, Bordillo = -5.04f;
    readonly List<Light> focos = new List<Light>();
    readonly List<Renderer> pantallas = new List<Renderer>();
    readonly Dictionary<string, Material> materiales = new Dictionary<string, Material>();
    TMP_FontAsset fuente;
    Mesh rampa;

    public static object Construir() => new AmpliarOficinasFICCT().Ejecutar();

    object Ejecutar()
    {
        var escena = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || escena.path != "Assets/Scenes/Escenario.unity")
            throw new InvalidOperationException("Abre Escenario en modo edición.");
        Transform edificio = GameObject.Find("/Edificio_FICCT").transform;
        Transform p2 = edificio.Find("Piso02"), p3 = edificio.Find("Piso03");
        if (p2.Find("Direcciones de carrera") != null || p3.Find("Decanato y Vicedecanato") != null)
            throw new InvalidOperationException("Las oficinas ya están en la escena.");
        fuente = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        rampa = CrearMallaDeApoyo();
        Undo.IncrementCurrentGroup();
        int undo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Añadir oficinas independientes de FICCT");

        Transform direcciones = Grupo(p2, "Direcciones de carrera");
        float[] limites = { Oeste, -21.62f, -19.45f, Este };
        string[] carreras = { "Informática", "Sistemas", "Redes y Telecomunicaciones" };
        string[] letreros = { "DIRECCIÓN · INFORMÁTICA", "DIRECCIÓN · SISTEMAS", "DIRECCIÓN · REDES\nY TELECOMUNICACIONES" };
        string[] cuadros = { "INGENIERÍA\nINFORMÁTICA", "INGENIERÍA\nDE SISTEMAS", "REDES Y\nTELECOMUNICACIONES" };
        for (int i = 0; i < carreras.Length; i++)
        {
            float centro = (limites[i] + limites[i + 1]) / 2;
            Transform t = Grupo(direcciones, "Dirección de " + carreras[i]);
            FachadaOficina(t, limites[i], limites[i + 1], centro, letreros[i]);
            if (i > 0) Tabique(t, limites[i], Fondo, Frente);
            Escritorio(t, centro - .05f, 0, -6.64f, 1.43f, "Madera");
            Visitante(t, centro + .64f, 0, -4.60f, -90);
            Visitante(t, centro + .64f, 0, -5.28f, -90);
            Estante(t, centro - .83f, 0, -6.02f, i != 1);
            Decoracion(t, cuadros[i], centro, (i > 0 ? limites[i] : Oeste) + .086f, -4.89f, i);
            Grupo(t, "Puesto de autoridad", new Vector3(centro - .22f, 0, -5.34f));
            Luminaria(t, centro, -5.02f);
        }

        Transform administracion = Grupo(p3, "Decanato y Vicedecanato");
        Transform decanato = Grupo(administracion, "Decanato");
        Transform vicedecanato = Grupo(administracion, "Vicedecanato");
        FachadaOficina(decanato, Oeste, Divisor, -22.50f, "DECANATO");
        FachadaOficina(vicedecanato, Divisor, Este, -18.74f, "VICEDECANATO");
        Tabique(administracion, Divisor, Fondo, Frente);

        Caja(vicedecanato, "Plataforma de trabajo", (Divisor + Este) / 2, Cota / 2, (Fondo + Bordillo) / 2,
            Este - Divisor, Cota, Bordillo - Fondo, "Terrazo", true);
        Transform acceso = Grupo(vicedecanato, "Acceso desde su propia oficina");
        Tramo(acceso, new Vector3(-18.74f, 0, -3.63f), 1.41f, 1.28f, 90);
        Pasamanos(vicedecanato, new Vector3(Divisor + .07f, Cota, Bordillo - .04f),
            new Vector3(-19.41f, Cota, Bordillo - .04f), "Protección del desnivel");
        Pasamanos(vicedecanato, new Vector3(-18.07f, Cota, Bordillo - .04f),
            new Vector3(Este - .10f, Cota, Bordillo - .04f), "Protección del desnivel");

        Escritorio(decanato, -22.64f, 0, -7.00f, 1.96f, "CoralOscuro");
        Visitante(decanato, -23.23f, 0, -5.63f, 180);
        Visitante(decanato, -22.80f, 0, -5.63f, 180);
        Estante(decanato, -23.31f, 0, -4.28f, true);
        Decoracion(decanato, "FACULTAD\nFICCT", -22.80f, Oeste + .085f, -5.45f, 3);
        Grupo(decanato, "Puesto de autoridad", new Vector3(-22.72f, 0, -4.95f));
        Luminaria(decanato, -22.8f, -5.38f);

        Escritorio(vicedecanato, -18.87f, Cota, -7.00f, 1.56f, "Madera");
        Visitante(vicedecanato, -17.80f, Cota, -5.89f, -90);
        Visitante(vicedecanato, -17.80f, 0, -3.16f, -90);
        Estante(vicedecanato, -17.60f, 0, -4.05f, false);
        Decoracion(vicedecanato, "GESTIÓN\nACADÉMICA", -18.75f, Este - .084f, -6.18f, 4);
        Grupo(vicedecanato, "Puesto de autoridad", new Vector3(-19.42f, Cota, -5.88f));
        Luminaria(vicedecanato, -18.8f, -5.30f);

        AgregarIluminacion();
        int respaldos = CompletarReversos(edificio);
        Physics.SyncTransforms();
        ActualizarNavMesh(edificio.GetComponentInChildren<NavMeshSurface>());
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(escena);
        Undo.CollapseUndoOperations(undo);
        return new { oficinasPiso02 = 3, oficinasPiso03 = 2, respaldos,
            navmesh = "Assets/FICCT/Navegacion_FICCT.asset" };
    }

    public static object RevisarPuestos() => new AmpliarOficinasFICCT().ActualizarActividad();

    object ActualizarActividad()
    {
        var escena = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || escena.path != "Assets/Scenes/Escenario.unity")
            throw new InvalidOperationException("Abre Escenario en modo edición.");
        Transform edificio = GameObject.Find("/Edificio_FICCT").transform;
        Transform administracion = edificio.Find("Piso03/Decanato y Vicedecanato");
        Transform personas = GameObject.Find("/Personas").transform;
        Transform autoridades = personas.Find("Autoridades");
        if (autoridades.GetChild(0).Find("Cuerpo/Postura sentada") != null)
            throw new InvalidOperationException("Las rutinas ya están instaladas.");
        Undo.IncrementCurrentGroup();
        int grupo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Separar oficinas y preparar clases y puestos");
        var paso = administracion.Find("Escalera interna Decanato – Vicedecanato");
        if (paso != null)
        {
            Undo.DestroyObjectImmediate(paso.gameObject);
            Undo.DestroyObjectImmediate(administracion.Find("Dintel de paso interno").gameObject);
            foreach (var pieza in administracion.Cast<Transform>().Where(t => t.name == "Tabique").ToArray())
                Undo.DestroyObjectImmediate(pieza.gameObject);
            Tabique(administracion, Divisor, Fondo, Frente);
        }
        var oficinas = edificio.Find("Piso02/Direcciones de carrera").Cast<Transform>()
            .Concat(new[] { administracion.Find("Decanato"), administracion.Find("Vicedecanato") }).ToArray();
        var alumnos = personas.Find("Actividad en aulas").GetComponentsInChildren<PersonaEvacuando>()
            .Where(p => p.Rol == RolPersona.Estudiante).ToArray();
        foreach (var oficina in oficinas)
        {
            Transform escritorio = oficina.Find("Escritorio de trabajo");
            var silla = oficina.Find("Silla giratoria");
            Undo.RecordObject(silla, "Alinear silla con monitor");
            silla.SetPositionAndRotation(escritorio.position + new Vector3(.05f, 0, .665f), Quaternion.Euler(0, 180, 0));
            ActualizarPC(escritorio, false);
        }
        foreach (Transform mesa in edificio.Find("Piso04/Mobiliario/Laboratorio 43"))
            if (mesa.name == "EstacionComputo") ActualizarPC(mesa, true);

        foreach (var alumno in alumnos)
        {
            var so = new SerializedObject(alumno);
            var asiento = alumno.transform.TransformPoint(so.FindProperty("desplazamientoSentado").vector3Value);
            int piso = Mathf.RoundToInt(alumno.transform.position.y / 3.6f);
            var sala = edificio.Find($"Piso{piso:00}/Mobiliario/{alumno.transform.parent.name}");
            Transform silla = sala.Cast<Transform>().Where(t => t.name == "Silla")
                .OrderBy(t => (t.position - asiento).sqrMagnitude).First();
            PrepararPose(alumno, silla);
            if (piso != 4)
            {
                var mesa = sala.Cast<Transform>().Where(t => t.name == "Pupitre")
                    .OrderBy(t => (t.position - silla.position).sqrMagnitude).First();
                var cuaderno = Grupo(mesa, "Cuaderno abierto", new Vector3(0, .782f, -.095f));
                Caja(cuaderno, "Cubierta", 0, 0, 0, .38f, .012f, .25f, "Mural");
                foreach (int lado in new[] { -1, 1 })
                    Caja(cuaderno, "Página", lado * .09f, .009f, 0, .171f, .007f, .232f, "Marcas");
                Caja(cuaderno, "Lápiz", .21f, .005f, 0, .012f, .012f, .165f, "Coral");
            }
        }
        Physics.SyncTransforms();
        var surface = edificio.GetComponentInChildren<NavMeshSurface>();
        ActualizarNavMesh(surface);
        var roles = new[] { RolPersona.DirectorInformatica, RolPersona.DirectorSistemas, RolPersona.DirectorRedes,
            RolPersona.Decano, RolPersona.Vicedecano };
        var todos = personas.GetComponentsInChildren<PersonaEvacuando>();
        for (int i = 0; i < oficinas.Length; i++)
        {
            var persona = todos.Single(p => p.Rol == roles[i]);
            Transform silla = oficinas[i].Find("Silla giratoria");
            Transform puesto = oficinas[i].Find("Puesto de autoridad");
            Vector3 pie = EnMalla(puesto.position);
            Undo.RecordObject(persona.transform, "Situar autoridad");
            persona.transform.SetPositionAndRotation(pie, silla.rotation);
            PrefabUtility.RecordPrefabInstancePropertyModifications(persona.transform);
            PrepararPose(persona, silla);
            if (persona.Rol == RolPersona.DirectorRedes || persona.Rol == RolPersona.Vicedecano)
            {
                bool redes = persona.Rol == RolPersona.DirectorRedes;
                var alumno = todos.Single(p => p.name == (redes ? "Estudiante 09" : "Estudiante 13"));
                Vector3 lugar = new Vector3(redes ? -15.7f : -14.7f, oficinas[i].position.y, .80f);
                Rutina(persona, redes ? 3 : 6, alumno, EnMalla(lugar));
                Rutina(alumno, redes ? 2 : 4, persona, EnMalla(lugar + Vector3.right * 1.13f));
            }
            else if (persona.Rol == RolPersona.DirectorSistemas)
            {
                Rutina(persona, 9, null, EnMalla(new Vector3(-20.55f, pie.y, -.56f)),
                    EnMalla(new Vector3(-17.63f, pie.y, -.42f)), pie);
            }
            else Rutina(persona, 0, null);
        }
        EditorUtility.SetDirty(surface.navMeshData);
        AssetDatabase.SaveAssetIfDirty(surface.navMeshData);
        EditorSceneManager.MarkSceneDirty(escena);
        Undo.CollapseUndoOperations(grupo);
        return new { estudiantes = alumnos.Length, oficinas = oficinas.Length, parejas = 2 };
    }

    public static object AmbientarClases()
    {
        var escena = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || escena.path != "Assets/Scenes/Escenario.unity")
            throw new InvalidOperationException("Abre Escenario en modo edición.");
        var editor = new AmpliarOficinasFICCT();
        editor.fuente = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        var temas = new Dictionary<string, string>
        {
            ["Aula 12"] = "LÓGICA   |   De Morgan\n\nNOT (A AND B)  =  NOT A OR NOT B",
            ["Aula 13"] = "ALGORITMOS   |   Búsqueda binaria\n\n[ 2,  4,  7,  9,  12,  16,  21 ]\nmedio = (inicio + fin) / 2",
            ["Aula 22"] = "BASES DE DATOS\n\nALUMNO   1  ---  N   INSCRIPCIÓN\nMATERIA   1  ---  N   INSCRIPCIÓN",
            ["Aula 24"] = "ESTRUCTURAS DE DATOS\n\nPila   (LIFO)      push / pop\nCola   (FIFO)      enqueue / dequeue",
            ["Aula 33"] = "INGENIERÍA DE SOFTWARE\n\nRequisitos   >   Diseño   >   Código\nPruebas y revisión",
            ["Aula 34"] = "ANÁLISIS DE SISTEMAS\n\nEntrada    >    Proceso    >    Salida",
            ["Laboratorio 43"] = "PRÁCTICA   |   Consultas SQL\n\nSELECT nombre FROM alumnos\nORDER BY nombre"
        };
        int pizarras = 0;
        foreach (var p in GameObject.Find("/Edificio_FICCT").GetComponentsInChildren<Transform>())
        {
            if (p.name != "Pizarra" || !temas.TryGetValue(p.parent.name, out string tema) ||
                p.parent.Find("Apuntes de clase") != null) continue;
            var apuntes = Grupo(p.parent, "Apuntes de clase", p.localPosition + Vector3.right * .041f);
            editor.Texto(apuntes, tema, Vector3.zero, Quaternion.Euler(0, -90, 0), 2.68f, .95f, 1.64f);
            pizarras++;
        }
        foreach (var persona in GameObject.Find("/Personas").GetComponentsInChildren<PersonaEvacuando>())
        {
            var cuerpo = persona.transform.Find("Cuerpo");
            if (cuerpo.Find("Cuello") == null)
                PiezaPose(cuerpo.Find("Cabeza"), cuerpo, "Cuello", Vector3.up * 1.437f,
                    new Vector3(.139f, .166f, .138f), 0);
            if (cuerpo.Find("Cintura") == null)
            {
                var cintura = PiezaPose(cuerpo.Find("Cabeza"), cuerpo, "Cintura", Vector3.up * .809f,
                    new Vector3(.374f, .19f, .237f), 0);
                cintura.GetComponent<Renderer>().sharedMaterial =
                    cuerpo.Find("Pierna izquierda/Pantalón").GetComponent<Renderer>().sharedMaterial;
            }
        }
        EditorSceneManager.MarkSceneDirty(escena);
        return new { pizarras };
    }

    static Vector3 EnMalla(Vector3 punto)
    {
        if (NavMesh.SamplePosition(punto, out var hit, .55f, NavMesh.AllAreas)) return hit.position;
        throw new InvalidOperationException("Se necesita un punto transitable junto a " + punto);
    }

    static void Rutina(PersonaEvacuando persona, float demora, PersonaEvacuando pareja, params Vector3[] puntos)
    {
        var so = new SerializedObject(persona);
        so.FindProperty("pausaInicial").floatValue = demora;
        so.FindProperty("pausaEnDestino").floatValue = 2.25f;
        so.FindProperty("interlocutor").objectReferenceValue = pareja;
        var ruta = so.FindProperty("recorrido");
        ruta.arraySize = puntos.Length;
        for (int i = 0; i < puntos.Length; i++) ruta.GetArrayElementAtIndex(i).vector3Value = puntos[i];
        so.ApplyModifiedProperties();
    }

    static void PrepararPose(PersonaEvacuando persona, Transform silla)
    {
        var so = new SerializedObject(persona);
        so.FindProperty("silla").objectReferenceValue = silla;
        so.FindProperty("sentadoAntesAlarma").boolValue = true;
        so.ApplyModifiedProperties();
        Transform cuerpo = persona.transform.Find("Cuerpo");
        Transform pose = Grupo(cuerpo, "Postura sentada");
        Transform pierna = cuerpo.Find("Pierna izquierda");
        float escala = cuerpo.localScale.y;
        float suelo = .78f - .574f / escala;
        float mesa = .78f + .265f / escala;
        foreach (int lado in new[] { -1, 1 })
        {
            float x = .107f * lado;
            PiezaPose(pierna.Find("Pantalón"), pose, "Muslo", new Vector3(x, .78f, .16f),
                new Vector3(.156f, .231f, .155f), 90);
            PiezaPose(pierna.Find("Pantalón"), pose, "Pantorrilla", new Vector3(x, (suelo + .886f) / 2, .317f),
                new Vector3(.143f, (.78f - suelo) * .47f, .148f), 0);
            PiezaPose(pierna.Find("Calzado"), pose, "Zapato", new Vector3(x, suelo + .069f, .374f),
                new Vector3(.154f, .126f, .248f), 0);
            PiezaPose(cuerpo.Find("Brazo"), pose, "Manga", new Vector3(lado * .255f, 1.15f, .058f),
                new Vector3(.134f, .184f, .136f), -24);
            var antebrazo = PiezaPose(cuerpo.Find("Brazo"), pose, "Antebrazo", new Vector3(lado * .207f, mesa, .257f),
                new Vector3(.116f, .17f, .109f), -90);
            antebrazo.localRotation = Quaternion.Euler(-90, -lado * 30, 0);
            PiezaPose(cuerpo.Find("Mano"), pose, lado < 0 ? "Mano izquierda" : "Mano derecha",
                new Vector3(lado * .124f, mesa, .417f), new Vector3(.105f, .096f, .137f), 0);
        }
        pose.gameObject.SetActive(false);
    }

    static Transform PiezaPose(Transform original, Transform padre, string nombre, Vector3 centro, Vector3 escala, float giro)
    {
        var pieza = Grupo(padre, nombre, centro);
        pieza.localScale = escala;
        pieza.localRotation = Quaternion.Euler(giro, 0, 0);
        pieza.gameObject.AddComponent<MeshFilter>().sharedMesh = original.GetComponent<MeshFilter>().sharedMesh;
        pieza.gameObject.AddComponent<MeshRenderer>().sharedMaterial = original.GetComponent<MeshRenderer>().sharedMaterial;
        return pieza;
    }

    void ActualizarPC(Transform mesa, bool laboratorio)
    {
        var teclado = mesa.Find("Teclado");
        var pantalla = mesa.Find(laboratorio ? "Pantalla" : "Panel de pantalla");
        var equipo = Grupo(mesa, "Equipo informático");
        if (laboratorio) equipo.localRotation = Quaternion.Euler(0, 180, 0);
        else
        {
            foreach (string nombre in new[] { "Pantalla", "Panel de pantalla", "Soporte", "Teclado" })
            {
                Transform parte = mesa.Find(nombre);
                Undo.RecordObject(parte, "Centrar periféricos");
                parte.localPosition += new Vector3(.05f - parte.localPosition.x, 0, nombre == "Teclado" ? .021f : -.11f);
            }
            equipo.localPosition = new Vector3(.05f, 0, 0);
            Caja(equipo, "Base monitor", 0, .791f, -.057f, .235f, .024f, .166f, "Grafito");
            Caja(equipo, "Unidad compacta", .42f, .929f, -.093f, .139f, .30f, .289f, "Grafito");
            Caja(equipo, "Indicador", .42f, 1.01f, .054f, .037f, .009f, .006f, "Salida");
        }
        var interfaz = Grupo(equipo, "Panel académico", equipo.InverseTransformPoint(pantalla.position));
        interfaz.localPosition += Vector3.forward * .009f;
        if (laboratorio) interfaz.localScale = Vector3.one * .85f;
        Caja(interfaz, "Fondo", 0, 0, 0, .5f, .277f, .003f, "Mural");
        Caja(interfaz, "Cabecera", 0, .11f, .003f, .476f, .034f, .002f, "CristalAzul");
        Caja(interfaz, "Menú", .189f, -.019f, .003f, .081f, .199f, .002f, "Perfil");
        Caja(interfaz, "Informe", -.046f, -.017f, .003f, .355f, .197f, .002f, "Marcas");
        for (int i = 0; i < 5; i++)
        {
            float alto = .038f + i * .018f;
            Caja(interfaz, "Gráfico", .097f - i * .033f, -.088f + alto / 2, .006f,
                .022f, alto, .002f, i == 3 ? "Coral" : "CristalAzul");
            Caja(interfaz, "Fila", -.135f, .034f - i * .026f, .006f, .116f, .009f, .002f, "Perfil");
        }
        var centro = equipo.InverseTransformPoint(teclado.position);
        for (int i = 0; i < 4; i++)
            Caja(equipo, "Fila de teclas", centro.x, centro.y + .012f, centro.z - .039f + i * .025f,
                .315f, .008f, .016f, "Grafito");
        Caja(equipo, "Ratón", -.254f, .804f, centro.z, .065f, .044f, .108f, "Grafito");
    }

    void FachadaOficina(Transform t, float desde, float hasta, float cx, string titulo)
    {
        const float medio = .60f;
        Caja(t, "Paño izquierdo", (desde + cx - medio) / 2, 1.67f, Frente,
            cx - medio - desde, 3.34f, .142f, "Enlucido", true);
        Caja(t, "Paño derecho", (hasta + cx + medio) / 2, 1.67f, Frente,
            hasta - cx - medio, 3.34f, .142f, "Enlucido", true);
        Caja(t, "Dintel", cx, 2.77f, Frente, 1.20f, 1.14f, .142f, "Enlucido", true);
        foreach (float x in new[] { cx - .583f, cx + .583f })
            Caja(t, "Jamba", x, 1.087f, Frente, .043f, 2.174f, .186f, "Metal", true);
        Caja(t, "Cabecera de marco", cx, 2.19f, Frente, 1.22f, .041f, .184f, "Metal");
        Caja(t, "Puerta abierta", cx - .565f, 1.067f, Frente - .46f, .039f, 2.13f, .88f, "Madera", true);
        Caja(t, "Manilla", cx - .533f, 1.035f, Frente - .79f, .086f, .042f, .13f, "Perfil");
        Rotulo(t, titulo, new Vector3(cx, 2.406f, Frente + .093f), 180, 1.86f, .272f, 1.30f);
        Caja(t, "Umbral", cx, .007f, Frente, 1.12f, .010f, .26f, "Hormigon");
    }

    void Tabique(Transform t, float x, float z0, float z1) =>
        Caja(t, "Tabique", x, 1.67f, (z0 + z1) / 2, .133f, 3.34f, z1 - z0, "Enlucido", true);

    void Escritorio(Transform sala, float x, float y, float z, float w, string acabado)
    {
        Transform t = Grupo(sala, "Escritorio de trabajo", new Vector3(x, y, z));
        Caja(t, "Tablero", 0, .735f, 0, w, .087f, .65f, acabado);
        Caja(t, "Caja de mobiliario", 0, .36f, 0, w, .72f, .65f, acabado, true).GetComponent<MeshRenderer>().enabled = false;
        foreach (float lado in new[] { -1f, 1f })
            Caja(t, "Pedestal de escritorio", lado * (w / 2 - .12f), .354f, .01f, .19f, .70f, .55f, "Metal");
        Caja(t, "Pantalla", .12f, 1.055f, .045f, .56f, .34f, .053f, "Grafito");
        Caja(t, "Panel de pantalla", .12f, 1.055f, .075f, .51f, .288f, .012f, "CristalAzul");
        Caja(t, "Soporte", .12f, .869f, .04f, .058f, .17f, .065f, "Metal");
        Caja(t, "Teclado", .10f, .791f, .209f, .35f, .016f, .109f, "Perfil");
        Caja(t, "Carpeta", -w * .32f, .801f, .092f, .22f, .035f, .27f, "Marcas");
        Transform silla = Grupo(sala, "Silla giratoria", new Vector3(x, y, z - .61f));
        Caja(silla, "Asiento", 0, .464f, 0, .44f, .071f, .44f, "Grafito", true);
        Caja(silla, "Respaldo alto", 0, .755f, -.182f, .44f, .51f, .065f, "Grafito");
        Caja(silla, "Columna", 0, .23f, -.015f, .082f, .414f, .081f, "Metal");
        Caja(silla, "Base longitudinal", 0, .061f, 0, .43f, .058f, .082f, "Metal");
        Caja(silla, "Base transversal", 0, .061f, 0, .082f, .058f, .42f, "Metal");
    }

    static void Visitante(Transform t, float x, float y, float z, float angulo)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Raiz + "/Prefabs/Silla.prefab");
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, t);
        Undo.RegisterCreatedObjectUndo(go, "Añadir silla de visita");
        go.transform.SetLocalPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0, angulo, 0));
    }

    void Estante(Transform t, float x, float y, float z, bool abierto)
    {
        Caja(t, abierto ? "Estantería" : "Archivador", x, y + .778f, z, .31f, 1.55f, .64f, "Madera", true);
        for (int i = 0; i < 3; i++)
        {
            Caja(t, abierto ? "Entrepaño" : "Tirador de archivador", x + .17f, y + .39f + i * .43f, z,
                .057f, .043f, abierto ? .59f : .24f, "Perfil");
            if (abierto)
                foreach (float dia in new[] { -.185f, -.065f, .103f, .183f })
                    Caja(t, "Carpeta de archivo", x + .17f, y + .53f + i * .43f, z + dia,
                        .08f, .22f, .077f, dia > 0 ? "Salida" : "CoralOscuro");
        }
    }

    void Decoracion(Transform t, string contenido, float centro, float x, float z, int variante)
    {
        float giro = x > centro ? 90 : -90;
        Rotulo(t, contenido, new Vector3(x, 1.89f, z), giro, 1.41f, .61f, 1.39f,
            variante == 3 ? "CoralOscuro" : "Mural");
    }

    void Rotulo(Transform t, string mensaje, Vector3 pos, float giro, float ancho, float alto,
        float tam, string material = "Metal")
    {
        Transform panel = Grupo(t, mensaje.Replace('\n', ' '), pos);
        panel.localRotation = Quaternion.Euler(0, giro, 0);
        Caja(panel, "Placa", 0, 0, 0, ancho, alto, .038f, material);
        Texto(panel, mensaje, new Vector3(0, 0, -.026f), Quaternion.identity, ancho - .065f, alto - .018f, tam);
    }

    void Texto(Transform padre, string mensaje, Vector3 p, Quaternion q, float ancho, float alto, float tam)
    {
        Transform t = Grupo(padre, "Texto", p);
        t.localRotation = q;
        var texto = t.gameObject.AddComponent<TextMeshPro>();
        texto.font = fuente; texto.text = mensaje; texto.fontStyle = FontStyles.Bold;
        texto.alignment = TextAlignmentOptions.Center; texto.fontSize = tam;
        texto.color = new Color(.97f, .96f, .90f);
        texto.textWrappingMode = TextWrappingModes.NoWrap;
        texto.rectTransform.sizeDelta = new Vector2(ancho, alto);
        texto.renderer.shadowCastingMode = ShadowCastingMode.Off;
        Vector2 requerido = texto.GetPreferredValues();
        if (requerido.x > ancho || requerido.y > alto)
            texto.fontSize *= Mathf.Min(ancho / requerido.x, alto / requerido.y);
    }

    void Luminaria(Transform t, float x, float z)
    {
        Caja(t, "Carcasa", x, 3.16f, z, 1.33f, .084f, .29f, "Metal");
        pantallas.Add(Caja(t, "Difusor", x, 3.106f, z, 1.24f, .026f, .21f, "Luz").GetComponent<Renderer>());
        Light foco = Grupo(t, "Luz interior de oficina", new Vector3(x, 2.91f, z)).gameObject.AddComponent<Light>();
        foco.type = LightType.Point; foco.intensity = 3.6f; foco.range = 5.3f;
        foco.color = new Color(1, .968f, .904f); foco.shadows = LightShadows.None;
        focos.Add(foco);
    }

    void AgregarIluminacion()
    {
        var alarma = new SerializedObject(Object.FindAnyObjectByType<LucesAlarma>());
        Anexar(alarma.FindProperty("lucesNormales"), focos);
        Anexar(alarma.FindProperty("difusoresNormales"), pantallas);
        alarma.ApplyModifiedProperties();
    }

    static void Anexar<T>(SerializedProperty lista, List<T> valores) where T : Object
    {
        int i = lista.arraySize;
        lista.arraySize += valores.Count;
        foreach (var valor in valores) lista.GetArrayElementAtIndex(i++).objectReferenceValue = valor;
    }

    void Tramo(Transform padre, Vector3 origen, float largo, float ancho, float giro)
    {
        Transform tramo = Grupo(padre, "Cuatro peldaños y apoyo de navegación", origen);
        tramo.localRotation = Quaternion.Euler(0, giro, 0);
        Transform col = Grupo(tramo, "Colisión continua");
        col.localScale = new Vector3(largo, Cota, ancho);
        col.gameObject.AddComponent<MeshCollider>().sharedMesh = rampa;
        float huella = largo / 4f;
        for (int i = 0; i < 4; i++)
        {
            float alto = (i + 1) * Cota / 4f;
            Caja(tramo, "Peldaño de terrazo", (i + .5f) * huella, alto - .08f, 0, huella, .16f, ancho, "Terrazo");
            Caja(tramo, "Nariz antideslizante", i * huella + .026f, alto + .002f, 0, .051f, .011f,
                ancho - .13f, "Perfil");
        }
        foreach (float z in new[] { -ancho / 2 + .016f, ancho / 2 - .016f })
            Pasamanos(tramo, new Vector3(.04f, 0, z), new Vector3(largo - .03f, Cota, z), "Pasamanos");
    }

    void Pasamanos(Transform padre, Vector3 a, Vector3 b, string nombre)
    {
        Vector3 dir = b - a, centro = (a + b) / 2 + Vector3.up * .90f;
        Transform barra = Caja(padre, nombre, centro.x, centro.y, centro.z, dir.magnitude, .051f, .051f, "Metal", true);
        barra.localRotation = Quaternion.FromToRotation(Vector3.right, dir);
        for (int i = 0; i < 3; i++)
        {
            Vector3 p = Vector3.Lerp(a, b, i * .5f);
            Caja(padre, "Montante", p.x, p.y + .45f, p.z, .039f, .90f, .039f, "Perfil");
        }
    }

    int CompletarReversos(Transform edificio)
    {
        int cantidad = 0;
        foreach (var senal in edificio.GetComponentsInChildren<SenalEvacuacion>())
        {
            Transform placa = senal.transform;
            bool suspendida = placa.parent.Cast<Transform>().Any(s => s.name.StartsWith(placa.name + " · soporte"));
            if (!suspendida) continue;
            var respaldo = Grupo(placa.parent, "Reverso " + placa.name);
            respaldo.SetPositionAndRotation(placa.position + placa.forward * (.024f), placa.rotation);
            Caja(respaldo, "Carcasa completa", 0, 0, 0, placa.lossyScale.x + .005f,
                placa.lossyScale.y + .005f, .012f, "Metal");
            if (placa.name.StartsWith("Placa ESCALERA "))
            {
                string nombre = placa.name.Substring(6).Replace("NIVEL", "PISO");
                Texto(respaldo, nombre, new Vector3(0, 0, .013f), Quaternion.Euler(0, 180, 0),
                    placa.lossyScale.x - .09f, placa.lossyScale.y - .035f, 1.38f);
            }
            cantidad++;
        }
        return cantidad;
    }

    static void ActualizarNavMesh(NavMeshSurface superficie)
    {
        NavMeshData guardada = superficie.navMeshData;
        superficie.BuildNavMesh();
        NavMeshData nueva = superficie.navMeshData;
        if (guardada == null || nueva == null || nueva == guardada)
            throw new InvalidOperationException("La NavMesh no se pudo actualizar.");
        superficie.RemoveData();
        Undo.RegisterCompleteObjectUndo(guardada, "Conservar referencia de navegación");
        EditorUtility.CopySerialized(nueva, guardada);
        Object.DestroyImmediate(nueva);
        superficie.navMeshData = guardada;
        superficie.AddData();
        EditorUtility.SetDirty(guardada);
    }

    static Mesh CrearMallaDeApoyo()
    {
        const string ruta = Raiz + "/Oficinas_TramoCorto.asset";
        var previo = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
        if (previo != null) return previo;
        var mesh = new Mesh { name = "Oficinas_TramoCorto" };
        mesh.vertices = new[] { new Vector3(0, 0, -.5f), new Vector3(0, 0, .5f),
            new Vector3(1, 1, .5f), new Vector3(1, 1, -.5f), new Vector3(0, -.18f, -.5f),
            new Vector3(0, -.18f, .5f), new Vector3(1, .82f, .5f), new Vector3(1, .82f, -.5f) };
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3, 4, 6, 5, 4, 7, 6, 0, 3, 7, 0, 7, 4,
            1, 5, 6, 1, 6, 2, 0, 4, 5, 0, 5, 1, 3, 2, 6, 3, 6, 7 };
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, ruta);
        return mesh;
    }

    static Transform Grupo(Transform padre, string nombre, Vector3 pos = default)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        Undo.RegisterCreatedObjectUndo(go, "Crear " + nombre);
        return go.transform;
    }

    Transform Caja(Transform padre, string nombre, float x, float y, float z, float ancho, float alto, float fondo,
        string material, bool colision = false)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.localPosition = new Vector3(x, y, z);
        go.transform.localScale = new Vector3(ancho, alto, fondo);
        if (!materiales.TryGetValue(material, out var mat))
        {
            mat = AssetDatabase.LoadAssetAtPath<Material>(Raiz + "/Materiales/" + material + ".mat");
            materiales[material] = mat != null ? mat : throw new InvalidOperationException("Material " + material);
        }
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!colision) Object.DestroyImmediate(go.GetComponent<Collider>());
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
        Undo.RegisterCreatedObjectUndo(go, "Crear " + nombre);
        return go.transform;
    }
}
