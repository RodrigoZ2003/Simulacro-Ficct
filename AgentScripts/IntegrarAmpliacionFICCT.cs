using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class IntegrarAmpliacionFICCT
{
    const string Recursos = "Assets/FICCT";
    static readonly Color Tinta = new Color(.9f, .95f, .94f);
    static readonly Color Verde = new Color(.42f, .88f, .66f);
    readonly List<Vector3> ocupados = new List<Vector3>();
    readonly Dictionary<string, Material> materiales = new Dictionary<string, Material>();
    Transform edificio, personas, jugador, punto;
    GameObject prefab;
    GestorEmergencia gestor;
    MisionesEvacuacion misiones;
    TMP_FontAsset fuente;

    public static object Instalar() => new IntegrarAmpliacionFICCT().Ejecutar();

    object Ejecutar()
    {
        Scene escena = SceneManager.GetActiveScene();
        if (escena.path != "Assets/Scenes/Escenario.unity" || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Abre Escenario en modo edición.");
        edificio = GameObject.Find("/Edificio_FICCT").transform;
        personas = GameObject.Find("/Personas").transform;
        if (personas.Find("Actividad en aulas") != null || personas.Find("Autoridades") != null)
            throw new InvalidOperationException("La ampliación de personas ya está integrada.");
        jugador = GameObject.Find("/Jugador").transform;
        punto = GameObject.Find("/Exterior/PuntoEncuentro").transform;
        gestor = Object.FindAnyObjectByType<GestorEmergencia>();
        misiones = Object.FindAnyObjectByType<MisionesEvacuacion>();
        prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Recursos + "/Prefabs/EstudianteFICCT.prefab");
        fuente = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

        var originales = personas.GetComponentsInChildren<PersonaEvacuando>().ToList();
        var reutilizables = new Queue<PersonaEvacuando>(personas.Find("NPCNormales")
            .GetComponentsInChildren<PersonaEvacuando>().OrderBy(p => p.name).Take(5));
        var clases = new[] {
            ("Piso01", "Aula 12", "Gabriel León", false), ("Piso01", "Aula 13", "Elisa Mendoza", true),
            ("Piso02", "Aula 22", "Camila Siles", false), ("Piso02", "Aula 24", "Tomás Aruquipa", false),
            ("Piso03", "Aula 33", "Daniel Ríos", true), ("Piso03", "Aula 34", "Ana Cabrera", false),
            ("Piso04", "Laboratorio 43", "Iván Robles", false)
        };
        var autoridades = new[] {
            ("Piso02/Direcciones de carrera/Dirección de Informática", "Adriana · Directora de Informática", RolPersona.DirectorInformatica),
            ("Piso02/Direcciones de carrera/Dirección de Sistemas", "Marcos · Director de Sistemas", RolPersona.DirectorSistemas),
            ("Piso02/Direcciones de carrera/Dirección de Redes y Telecomunicaciones", "Sofía · Directora de Redes", RolPersona.DirectorRedes),
            ("Piso03/Decanato y Vicedecanato/Vicedecanato", "Nicolás · Vicedecano", RolPersona.Vicedecano),
            ("Piso03/Decanato y Vicedecanato/Decanato", "Héctor · Decano", RolPersona.Decano)
        };

        // Tomar todas las posiciones antes de editar los NPC o sus referencias.
        var planesClase = clases.Select(clase =>
        {
            Transform muebles = edificio.Find($"{clase.Item1}/Mobiliario/{clase.Item2}");
            Transform pizarra = muebles.Find("Pizarra");
            Vector3 origenDocente = pizarra.position;
            origenDocente.x += 1.03f;
            origenDocente.z -= Mathf.Sign(origenDocente.z) * 1.18f;
            origenDocente.y = muebles.position.y;
            Vector3 docente = Reservar(origenDocente, .62f);
            var asientos = muebles.Cast<Transform>().Where(t => t.name == "Silla")
                .OrderBy(t => t.position.x).ThenBy(t => t.position.z).Take(4)
                .Select(silla => (silla, posicion: Asiento(silla))).ToArray();
            if (asientos.Length != 4) throw new InvalidOperationException("Faltan cuatro sillas en " + clase.Item2);
            return (clase, docente, asientos);
        }).ToArray();
        var planesAutoridad = autoridades.Select(datos =>
        {
            Transform puesto = edificio.Find(datos.Item1 + "/Puesto de autoridad");
            return (datos, pos: Reservar(puesto.position, .68f));
        }).ToArray();

        Undo.IncrementCurrentGroup();
        int grupoUndo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Añadir clases, autoridades y HUD de puntuación");
        var poblacion = new List<PersonaEvacuando>(originales);
        Transform gruposClase = Grupo(personas, "Actividad en aulas");
        int siguienteEstudiante = 24;
        int indiceDocente = 0;
        foreach (var plan in planesClase)
        {
            var datos = plan.clase;
            Transform t = Grupo(gruposClase, datos.Item2);
            var docente = NuevoNpc(t, datos.Item3 + " · Docente");
            var poseDocente = Quaternion.Euler(0, 90, 0);
            var ruta = new[] { plan.docente + Vector3.right * .26f, plan.docente };
            Configurar(docente, "docente-" + datos.Item2.Substring(datos.Item2.LastIndexOf(' ') + 1),
                RolPersona.Docente, datos.Item4, plan.docente, poseDocente, Vector3.zero, false, ruta);
            VestirFormal(docente, RolPersona.Docente, indiceDocente++);
            if (datos.Item4) Identificar(docente, "RESCATE · DOCENTE");
            poblacion.Add(docente);
            foreach (var asiento in plan.asientos)
            {
                PersonaEvacuando estudiante;
                if (reutilizables.TryDequeue(out estudiante))
                    Undo.SetTransformParent(estudiante.transform, t, "Sentar estudiante existente");
                else
                {
                    estudiante = NuevoNpc(t, $"Estudiante {siguienteEstudiante++:00}");
                    poblacion.Add(estudiante);
                    ColorCasual(estudiante, siguienteEstudiante % 5);
                }
                var q = asiento.silla.rotation;
                var cuerpo = estudiante.transform.Find("Cuerpo");
                float descenso = .478f - .78f * cuerpo.localScale.y;
                Vector3 pose = Quaternion.Inverse(q) * (asiento.silla.position + Vector3.up * descenso - asiento.posicion);
                Configurar(estudiante, "", RolPersona.Estudiante, false, asiento.posicion, q, pose, true, Array.Empty<Vector3>());
            }
        }

        Transform grupoAutoridades = Grupo(personas, "Autoridades");
        int indiceAutoridad = 0;
        foreach (var plan in planesAutoridad)
        {
            RolPersona rol = plan.datos.Item3;
            var autoridad = NuevoNpc(grupoAutoridades, plan.datos.Item2);
            Vector3 dentro = plan.pos;
            Vector3 movimiento = dentro + Vector3.forward * .26f;
            Configurar(autoridad, "autoridad-" + rol, rol, true, dentro, Quaternion.Euler(0, 80 + indiceAutoridad * 13, 0),
                Vector3.zero, false, new[] { movimiento, dentro });
            VestirFormal(autoridad, rol, indiceAutoridad++);
            Identificar(autoridad, "RESCATE · " + Cargo(rol).ToUpperInvariant());
            poblacion.Add(autoridad);
        }

        for (int i = 0; i < poblacion.Count; i++)
        {
            var npc = poblacion[i];
            var so = new SerializedObject(npc);
            var id = so.FindProperty("identificador");
            if (string.IsNullOrEmpty(id.stringValue)) id.stringValue = $"ficct-est-{i + 1:00}";
            int cupo = i * 17 % 60;
            Vector3 desplazamiento = new Vector3((cupo % 10 - 4.5f) * .64f, 0, (cupo / 10 - 2.5f) * .71f);
            so.FindProperty("desplazamientoEncuentro").vector3Value = desplazamiento;
            so.FindProperty("distanciaSeguimiento").floatValue = 1.04f + i % 5 * .21f;
            so.FindProperty("intervaloSeguimiento").floatValue = .45f + i % 6 * .049f;
            so.FindProperty("velocidadSeguimiento").floatValue = 3.86f + i % 6 * .12f;
            so.ApplyModifiedProperties();
            var agente = npc.GetComponent<NavMeshAgent>();
            Undo.RecordObject(agente, "Distribuir agentes en evacuación");
            agente.radius = .26f + i % 3 * .01f;
            agente.avoidancePriority = 18 + i * 7 % 76;
            PrefabUtility.RecordPrefabInstancePropertyModifications(agente);
        }
        AjustarGestor(poblacion);
        AjustarHud();
        EditorSceneManager.MarkSceneDirty(escena);
        Undo.CollapseUndoOperations(grupoUndo);
        return new { personas = poblacion.Count, clases = clases.Length, rescatables = poblacion.Count(p => p.RequiereRescate),
            roles = poblacion.GroupBy(p => p.Rol.ToString()).ToDictionary(g => g.Key, g => g.Count()) };
    }

    static Transform Grupo(Transform padre, string nombre)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        Undo.RegisterCreatedObjectUndo(go, "Crear grupo " + nombre);
        return go.transform;
    }

    PersonaEvacuando NuevoNpc(Transform padre, string nombre)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, padre);
        go.name = nombre;
        Undo.RegisterCreatedObjectUndo(go, "Añadir NPC " + nombre);
        return go.GetComponent<PersonaEvacuando>();
    }

    Vector3 Asiento(Transform silla)
    {
        Vector3 p = silla.position;
        float lado = Mathf.Sign(p.z) * (Mathf.Abs(p.z) < 4.9f ? 1 : -1);
        foreach (float distancia in new[] { .69f, .82f, .95f })
            foreach (float delta in new[] { 0, -.24f, .24f })
            {
                Vector3 junto = p + new Vector3(delta, 0, lado * distancia);
                if (Disponible(junto, .20f, out var candidato)) return candidato;
            }
        return Reservar(p + Vector3.forward * lado * .77f, .48f);
    }

    Vector3 Reservar(Vector3 p, float radio)
    {
        if (Disponible(p, radio, out var resultado)) return resultado;
        foreach (Vector3 d in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
            if (Disponible(p + d * .37f, radio, out resultado)) return resultado;
        throw new InvalidOperationException("No hay espacio navegable cerca de " + p.ToString("F2"));
    }

    bool Disponible(Vector3 buscada, float radio, out Vector3 posicion)
    {
        posicion = default;
        if (!NavMesh.SamplePosition(buscada, out var hit, radio, NavMesh.AllAreas) ||
            Mathf.Abs(hit.position.y - buscada.y) > .31f ||
            ocupados.Any(p => (p - hit.position).sqrMagnitude < .25f)) return false;
        posicion = hit.position;
        ocupados.Add(posicion);
        return true;
    }

    void Configurar(PersonaEvacuando p, string id, RolPersona rol, bool rescatable, Vector3 pos,
        Quaternion giro, Vector3 poseSentado, bool sentado, Vector3[] ruta)
    {
        Undo.RecordObject(p.transform, "Posicionar personaje");
        p.transform.SetPositionAndRotation(pos, giro);
        PrefabUtility.RecordPrefabInstancePropertyModifications(p.transform);
        var so = new SerializedObject(p);
        Ref(so, "puntoEncuentro", punto); Ref(so, "jugador", jugador); Ref(so, "gestor", gestor); Ref(so, "misiones", misiones);
        so.FindProperty("nombreEstudiante").stringValue = p.name;
        so.FindProperty("identificador").stringValue = id;
        so.FindProperty("rol").enumValueIndex = (int)rol;
        so.FindProperty("rescatable").boolValue = rescatable;
        so.FindProperty("sentadoAntesAlarma").boolValue = sentado;
        so.FindProperty("desplazamientoSentado").vector3Value = poseSentado;
        int indice = ocupados.Count;
        so.FindProperty("velocidadNormal").floatValue = 1.07f + (Mathf.Abs((int)(pos.x * 100)) % 4) * .12f;
        so.FindProperty("velocidadEmergencia").floatValue = 2.37f + Mathf.Abs((int)(pos.x * 75) % 7) * .15f;
        so.FindProperty("pausaInicial").floatValue = 1.6f + Mathf.Abs((int)(pos.x * 24) % 7) * .47f;
        so.FindProperty("pausaEnDestino").floatValue = 3.2f + (indice % 5) * .37f;
        var array = so.FindProperty("recorrido");
        array.arraySize = ruta.Length;
        for (int i = 0; i < ruta.Length; i++) array.GetArrayElementAtIndex(i).vector3Value = ruta[i];
        so.ApplyModifiedProperties();
    }

    void ColorCasual(PersonaEvacuando npc, int color) =>
        Camisa(npc, Mat("EstudianteRopa" + color));

    void VestirFormal(PersonaEvacuando npc, RolPersona rol, int variante)
    {
        Transform cuerpo = npc.transform.Find("Cuerpo");
        cuerpo.Find("Mochila").gameObject.SetActive(false);
        string material = rol switch
        {
            RolPersona.DirectorInformatica => "Pizarra",
            RolPersona.DirectorSistemas => "CristalAzul",
            RolPersona.DirectorRedes => "CoralOscuro",
            RolPersona.Vicedecano => "Grafito",
            RolPersona.Decano => "Metal",
            _ => variante % 2 == 0 ? "Perfil" : "Enlucido"
        };
        Camisa(npc, Mat(material));
        Pieza(cuerpo, "Pechera", new Vector3(0, 1.182f, .128f), new Vector3(.188f, .29f, .029f), Mat("Crema"));
        Material acento = rol == RolPersona.Decano || rol == RolPersona.Vicedecano ? Mat("Marcas") : Mat("CoralOscuro");
        Pieza(cuerpo, rol == RolPersona.Docente ? "Tarjeta docente" : "Corbata",
            new Vector3(rol == RolPersona.Docente ? -.075f : 0, 1.17f, .150f),
            new Vector3(rol == RolPersona.Docente ? .076f : .053f, rol == RolPersona.Docente ? .105f : .247f, .018f), acento);
        if (rol == RolPersona.Docente)
            Pieza(cuerpo, "Carpeta docente", new Vector3(.276f, .942f, .075f), new Vector3(.11f, .277f, .191f), Mat("Madera"));
    }

    static void Camisa(PersonaEvacuando npc, Material mat)
    {
        foreach (Renderer r in npc.transform.Find("Cuerpo").GetComponentsInChildren<Renderer>())
            if (r.name == "Camisa" || r.name == "Brazo")
            {
                r.sharedMaterial = mat;
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }
    }

    static void Pieza(Transform cuerpo, string nombre, Vector3 pos, Vector3 tam, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nombre;
        go.transform.SetParent(cuerpo, false);
        go.transform.localPosition = pos;
        go.transform.localScale = tam;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        Undo.RegisterCreatedObjectUndo(go, "Diferenciar vestimenta");
    }

    void Identificar(PersonaEvacuando p, string texto)
    {
        Transform rotulo = Grupo(p.transform.Find("Cuerpo"), "Identificación de rescate");
        rotulo.localPosition = new Vector3(0, 1.96f, .11f);
        rotulo.localRotation = Quaternion.Euler(0, 180, 0);
        GameObject soporte = rotulo.gameObject;
        var tmp = soporte.AddComponent<TextMeshPro>();
        tmp.font = fuente; tmp.text = texto; tmp.fontSize = 1.04f;
        tmp.fontStyle = FontStyles.Bold; tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.rectTransform.sizeDelta = new Vector2(2.10f, .22f);
        tmp.color = new Color(1, .76f, .40f);
        var so = new SerializedObject(p);
        Ref(so, "identificacion", soporte);
        so.ApplyModifiedProperties();
    }

    static string Cargo(RolPersona rol) => rol switch
    {
        RolPersona.DirectorInformatica => "Informática",
        RolPersona.DirectorSistemas => "Sistemas",
        RolPersona.DirectorRedes => "Redes",
        RolPersona.Vicedecano => "Vicedecano",
        RolPersona.Decano => "Decano",
        _ => "Docente"
    };

    Material Mat(string nombre)
    {
        if (!materiales.TryGetValue(nombre, out var material))
        {
            material = AssetDatabase.LoadAssetAtPath<Material>(Recursos + "/Materiales/" + nombre + ".mat");
            materiales.Add(nombre, material ?? throw new InvalidOperationException("Falta " + nombre));
        }
        return material;
    }

    void AjustarGestor(List<PersonaEvacuando> todos)
    {
        var so = new SerializedObject(gestor);
        Refs(so, "personas", todos);
        so.FindProperty("segundosAntesDeEmpezar").floatValue = 26;
        so.FindProperty("esperaRescates").floatValue = 13;
        so.FindProperty("radioEsperaRescates").floatValue = 15;
        so.ApplyModifiedProperties();
        so = new SerializedObject(misiones);
        Ref(so, "gestor", gestor);
        so.ApplyModifiedProperties();
        Nro(Object.FindAnyObjectByType<BloqueoRuta>(), "demora", 36);
        Nro(Object.FindAnyObjectByType<HumoAmbiente>(), "densidadMaxima", .017f);
        Nro(Object.FindAnyObjectByType<HumoAmbiente>(), "segundosHastaMaximo", 89);
        Nro(jugador.GetComponent<SaludJugador>(), "humoDePie", 6);
        Nro(jugador.GetComponent<SaludJugador>(), "humoAgachado", 2);
        var prop = new SerializedObject(Object.FindAnyObjectByType<PropagacionEmergencia>());
        float[] tiempos = { 6, 21, 37, 55 };
        var etapas = prop.FindProperty("etapas");
        for (int i = 0; i < Mathf.Min(etapas.arraySize, tiempos.Length); i++)
            etapas.GetArrayElementAtIndex(i).FindPropertyRelative("segundo").floatValue = tiempos[i];
        prop.ApplyModifiedProperties();
    }

    void AjustarHud()
    {
        Transform hud = GameObject.Find("/HUD").transform;
        Transform raiz = hud.Find("Interfaz simulacro");
        Transform partida = raiz.Find("Partida");
        RectTransform panel = partida.Find("Objetivos").GetComponent<RectTransform>();
        panel.sizeDelta = new Vector2(427, 224);
        panel.anchoredPosition = new Vector2(-233.5f, -147);
        var texto = panel.GetComponentInChildren<TMP_Text>();
        texto.fontSize = 20; texto.lineSpacing = -3;
        texto.color = Tinta;
        RectTransform badge = UI(partida, "Puntuación", new Vector2(0, 1), new Vector2(152, -120), new Vector2(245, 40));
        var fondo = badge.gameObject.AddComponent<Image>();
        fondo.color = new Color(.055f, .108f, .129f, .94f);
        fondo.raycastTarget = false;
        var label = UI(badge, "Puntos", Vector2.zero, Vector2.zero, Vector2.zero);
        label.anchorMax = Vector2.one;
        var score = label.gameObject.AddComponent<TextMeshProUGUI>();
        score.font = fuente; score.text = "PUNTUACIÓN   0 PTS"; score.fontSize = 21f;
        score.color = Verde; score.alignment = TextAlignmentOptions.Center; score.raycastTarget = false;
        var informe = raiz.Find("Resultados/Informe").GetComponent<RectTransform>();
        informe.sizeDelta = new Vector2(810, 707);
        var cuerpo = informe.Find("Detalle").GetComponent<RectTransform>();
        cuerpo.sizeDelta = new Vector2(648, 452);
        cuerpo.anchoredPosition = new Vector2(0, 2);
        var detalle = cuerpo.GetComponentInChildren<TMP_Text>();
        detalle.fontSize = 25; detalle.lineSpacing = -4;
        var so = new SerializedObject(hud.GetComponent<HudSimulacro>());
        Ref(so, "puntuacion", score);
        so.ApplyModifiedProperties();
    }

    static RectTransform UI(Transform padre, string nombre, Vector2 ancla, Vector2 offset, Vector2 size)
    {
        var t = new GameObject(nombre, typeof(RectTransform)).GetComponent<RectTransform>();
        t.SetParent(padre, false); t.anchorMin = ancla; t.anchorMax = ancla;
        t.anchoredPosition = offset; t.sizeDelta = size;
        Undo.RegisterCreatedObjectUndo(t.gameObject, "Añadir puntuación al HUD");
        return t;
    }

    static void Ref(SerializedObject so, string nombre, Object valor) =>
        so.FindProperty(nombre).objectReferenceValue = valor;

    static void Refs(SerializedObject so, string nombre, IReadOnlyList<PersonaEvacuando> items)
    {
        var array = so.FindProperty(nombre);
        array.arraySize = items.Count;
        for (int i = 0; i < items.Count; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
    }

    static void Nro(Object obj, string clave, float valor)
    {
        var so = new SerializedObject(obj);
        so.FindProperty(clave).floatValue = valor;
        so.ApplyModifiedProperties();
    }
}
