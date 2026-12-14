using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public static class ValidarAmpliacionFICCT
{
    static Transform Edificio => GameObject.Find("/Edificio_FICCT").transform;
    static GameObject Jugador => GameObject.Find("/Jugador");
    static Vector3 Encuentro => GameObject.Find("/Exterior/PuntoEncuentro").transform.position;
    static PersonaEvacuando[] Npc => GameObject.Find("/Personas").GetComponentsInChildren<PersonaEvacuando>();
    static GestorEmergencia Gestor => UnityEngine.Object.FindAnyObjectByType<GestorEmergencia>();
    static MisionesEvacuacion Misiones => UnityEngine.Object.FindAnyObjectByType<MisionesEvacuacion>();

    public static object Escena()
    {
        var oficinas = Edificio.Find("Piso02/Direcciones de carrera").Cast<Transform>()
            .Concat(Edificio.Find("Piso03/Decanato y Vicedecanato").Cast<Transform>().Where(t =>
                t.name == "Decanato" || t.name == "Vicedecanato")).Select(t => new
        {
            t.name,
            metrosHastaEncuentro = Ruta(t.Find("Puesto de autoridad").position, Encuentro)
        }).ToArray();
        var clases = GameObject.Find("/Personas/Actividad en aulas").transform.Cast<Transform>().Select(t =>
        {
            var alumnos = t.GetComponentsInChildren<PersonaEvacuando>();
            return new { t.name, estudiantes = alumnos.Count(p => p.Rol == RolPersona.Estudiante),
                docentes = alumnos.Count(p => p.Rol == RolPersona.Docente) };
        }).ToArray();
        var npc = Npc;
        return new
        {
            oficinas, clases, roles = npc.GroupBy(p => p.Rol.ToString()).ToDictionary(g => g.Key, g => g.Count()),
            total = npc.Length, rescates = npc.Count(p => p.RequiereRescate),
            autoridadPorOficina = npc.Where(p => p.Rol != RolPersona.Estudiante && p.Rol != RolPersona.Docente)
                .Count(p => Edificio.GetComponentsInChildren<Transform>().Any(t => t.name == "Puesto de autoridad" &&
                    Vector3.Distance(p.transform.position, t.position) < .78f)),
            idsUnicos = npc.Select(p => p.Identificador).Distinct().Count(),
            enNavMesh = npc.Count(p => NavMesh.SamplePosition(p.transform.position, out _, .29f, NavMesh.AllAreas)),
            metrosEntreOficinasPorPasillo = Ruta(new Vector3(-22.12f, 10.8f, -5.85f), new Vector3(-19.93f, 11.4f, -5.85f))
        };
    }

    public static object Separacion()
    {
        var cc = Jugador.GetComponent<CharacterController>();
        Vector3 anterior = cc.transform.position;
        try
        {
            Vector3 decano = new Vector3(-22.12f, 10.8f, -5.85f), vice = new Vector3(-19.94f, 11.40f, -5.85f);
            Teletransportar(decano);
            bool tabique = Physics.Linecast(decano + Vector3.up * 1.2f, vice + Vector3.up, out var hit)
                && hit.transform.name == "Tabique";
            bool pasoCerrado = !Andar(cc, vice) && cc.transform.position.x < -20.49f;
            Teletransportar(new Vector3(-18.74f, 10.8f, -1.40f));
            bool accesoIndependiente = Andar(cc, new Vector3(-18.74f, 10.8f, -3.49f)) &&
                Andar(cc, new Vector3(-18.74f, 11.4f, -5.51f));
            return new { tabique, pasoCerrado, accesoIndependiente };
        }
        finally { Teletransportar(anterior); }
    }

    public static async Task<object> Rutinas()
    {
        if (!await Reiniciar()) throw new InvalidOperationException("No se reinició el simulacro");
        var npc = Npc;
        var jefes = npc.Where(p => p.Rol != RolPersona.Estudiante && p.Rol != RolPersona.Docente).ToArray();
        int sentados = npc.Count(p => p.Sentado);
        var aulas = npc.Where(p => p.Sentado && p.Rol == RolPersona.Estudiante).ToArray();
        var separacion = Separacion();
        bool conversacion = await Hasta(() => npc.Count(p => p.Conversando) == 4, 20);
        var quienes = jefes.Select(p => new { p.Nombre, p.Sentado, p.Conversando,
            ubicacion = p.transform.position.ToString("F2") }).ToArray();
        int estudiantes = aulas.Count(p => p.Sentado);
        var conversa = npc.Where(p => p.Conversando).Select(p => p.Nombre).ToArray();
        return new { sentados, estudiantes, separacion, conversacion, conversa, quienes, segundos = Time.timeSinceLevelLoad };
    }

    public static async Task<object> Rescates()
    {
        var gestor = Gestor;
        var m = Misiones;
        var npc = Npc;
        var rescates = npc.Where(p => p.RequiereRescate).ToArray();
        bool inicioNormal = gestor.Estado == EstadoSimulacro.Normal;
        int sentados = npc.Count(p => p.Sentado);
        var normas = npc.Where(p => !p.RequiereRescate && !p.Sentado).ToArray();
        var inicios = normas.Select(p => p.transform.position).ToArray();
        await Hasta(() => normas.Where((p, i) => Vector3.Distance(p.transform.position, inicios[i]) > .4f).Count() >= 3, 5);
        int actividad = normas.Where((p, i) => Vector3.Distance(p.transform.position, inicios[i]) > .4f).Count();
        bool ceroInicial = m.Puntuacion == 0 && m.Rescatados == 0;
        gestor.ActivarManualmente();
        bool esperan = rescates.All(p => p.NecesitaAyuda);
        bool alumnosDePie = npc.Where(p => p.Rol == RolPersona.Estudiante).All(p => !p.Sentado);
        int autoEvacuando = npc.Count(p => p.Estado == PersonaEvacuando.Actividad.Evacuando);
        bool alarmaSonora = gestor.GetComponent<AudioSource>().isPlaying;
        Transform bloque = GameObject.Find("/Emergencia/Bloqueos").transform;
        var rutaBloqueada = bloque.GetComponent<BloqueoRuta>();
        Vector3 origenRuta = new Vector3(-21.85f, 3.6f, 5.66f);
        float rutaAntes = Ruta(origenRuta, Encuentro);
        var control = Jugador.GetComponent<ControladorPrimeraPersona>();
        control.enabled = false;
        var teclado = InputSystem.AddDevice<Keyboard>();
        var ajustes = InputSystem.settings;
        var fondo = ajustes.backgroundBehavior;
        var modo = ajustes.editorInputBehaviorInPlayMode;
        var interacciones = new Dictionary<string, string>();
        bool orientado;
        try
        {
            ajustes.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            ajustes.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var alex = npc.Single(p => p.name == "Alex");
            for (int intento = 0; intento < 3 && !m.Orientado; intento++)
            {
                if (ApuntarA(alex)) await PulsarE(teclado);
                if (!m.Orientado) await Hasta(() => false, .35);
            }
            orientado = m.Orientado;
            foreach (var p in rescates)
            {
                if (!ApuntarA(p))
                {
                    interacciones[p.Nombre] = "Sin línea de visión con los puntos de prueba";
                    continue;
                }
                await PulsarE(teclado);
                if (p.SigueJugador) interacciones[p.Nombre] = "E";
                else
                {
                    p.Interactuar(Jugador.GetComponent<InteraccionJugador>());
                    interacciones[p.Nombre] = p.SigueJugador ? "Raycast y llamada del interactuable" : "Sin seguimiento";
                }
            }
        }
        finally
        {
            InputSystem.RemoveDevice(teclado);
            ajustes.backgroundBehavior = fondo;
            ajustes.editorInputBehaviorInPlayMode = modo;
        }

        bool ayudarNoPuntua = m.Puntuacion == 0 && m.Rescatados == 0;
        bool rechazoLejos = rescates.Where(p => p.SigueJugador && !m.Zona.Contiene(p.transform.position))
            .All(p => !m.RegistrarRescate(p));
        int seguidores = rescates.Count(p => p.SigueJugador);
        Teletransportar(Encuentro + new Vector3(4.10f, 0, .02f));
        Time.timeScale = 3;
        await Hasta(() => rutaBloqueada.Bloqueada, 17);
        await Hasta(() => Ruta(origenRuta, Encuentro) > rutaAntes + 10, 3);
        float rutaDespues = Ruta(origenRuta, Encuentro);
        var senales = Edificio.GetComponentsInChildren<SenalEvacuacion>();
        bool estadosSenal = senales.Any(s => s.EstadoVisual == 2) && senales.Any(s => s.EstadoVisual == 1);
        await Hasta(() => rescates.Where(p => p.SigueJugador)
            .All(p => CercaEncuentro(p.transform.position)), 42);
        var distancias = rescates.Where(p => !p.FueRescatado).ToDictionary(p => p.Nombre, p =>
            Mathf.Round(Vector3.Distance(p.transform.position, Encuentro) * 10) / 10f);
        bool nuevosFocos = GameObject.Find("/Emergencia/Focos adicionales").GetComponentsInChildren<Fuego>()
            .Any(f => f.Estado == Fuego.EstadoFuego.Activo);
        string hudPuntos = GameObject.Find("/HUD/Interfaz simulacro/Partida/Puntuación/Puntos").GetComponent<TMP_Text>().text;
        Teletransportar(Encuentro + Vector3.right * .19f);
        bool exito = await Hasta(() => gestor.Resultado == ResultadoSimulacro.Exito, 12);
        var reparto = Enum.GetValues(typeof(GrupoRescate)).Cast<GrupoRescate>().ToDictionary(g => g.ToString(),
            g => new { encontrados = m.RescatadosDe(g), esperados = m.ObjetivoDe(g), puntos = m.PuntosDe(g) });
        int puntos = m.Puntuacion;
        bool sinSumarDosVeces = rescates.All(p => !m.RegistrarRescate(p)) && m.Puntuacion == puntos;
        var detalle = GameObject.Find("/HUD").transform.Find("Interfaz simulacro/Resultados/Informe/Detalle")
            .GetComponentInChildren<TMP_Text>(true).text;
        return new { inicioNormal, sentados, actividad, ceroInicial, esperan, alumnosDePie,
            todosDePieTrasAyuda = npc.All(p => !p.Sentado), autoEvacuando,
            alarmaSonora, orientado, interacciones, ayudarNoPuntua, rechazoLejos, seguidores, rutaAntes, rutaDespues,
            estadosSenal, nuevosFocos, humo = RenderSettings.fogDensity > 0, distancias, exito,
            m.Rescatados, puntos, m.PuntuacionMaxima, sinSumarDosVeces, hudPuntos, reparto, detalle };
    }

    public static object EstadoTrasReinicio()
    {
        var m = Misiones;
        return new { m.Puntuacion, m.PuntuacionMaxima, m.Rescatados, m.AlarmaManual,
            m.Orientado, m.Llegada, juego = Gestor.Estado.ToString(),
            estudiantesSentados = Npc.Count(p => p.Sentado), vida = Jugador.GetComponent<SaludJugador>().Vida };
    }

    public static object MaximoSegunEscena()
    {
        int original = Misiones.PuntuacionMaxima;
        var decano = Npc.Single(p => p.Rol == RolPersona.Decano).gameObject;
        var comprobacion = new GameObject("Comprobación temporal de puntuación");
        decano.SetActive(false);
        try
        {
            var misiones = comprobacion.AddComponent<MisionesEvacuacion>();
            return new { original, sinDecano = misiones.PuntuacionMaxima, rescatables = misiones.ObjetivoRescate };
        }
        finally
        {
            UnityEngine.Object.Destroy(comprobacion);
            decano.SetActive(true);
        }
    }

    public static async Task<object> DerrotaAutomatica()
    {
        bool limpio = await Reiniciar();
        var gestor = Gestor;
        var salud = Jugador.GetComponent<SaludJugador>();
        Jugador.GetComponent<ControladorPrimeraPersona>().enabled = false;
        Time.timeScale = 4;
        bool automatica = await Hasta(() => gestor.Estado == EstadoSimulacro.Emergencia, 12);
        bool alarmaSonora = gestor.GetComponent<AudioSource>().isPlaying;
        var fuego = GameObject.Find("/Emergencia/Fuego_1").GetComponent<Fuego>();
        Vector3 centro = fuego.GetComponent<BoxCollider>().bounds.center;
        centro.y = 0;
        Teletransportar(centro + Vector3.right * 1.06f);
        var cc = Jugador.GetComponent<CharacterController>();
        bool contacto = Andar(cc, centro + Vector3.right * .12f);
        bool dano = await Hasta(() => salud.Vida < salud.VidaMaxima - 2, 4);
        bool derrota = await Hasta(() => gestor.Resultado == ResultadoSimulacro.Fracaso, 8);
        return new { limpio, automatica, alarmaSonora, contacto, dano, derrota, salud.Vida, puntos = Misiones.Puntuacion,
            pausaFinal = Time.timeScale == 0 };
    }

    public static async Task<object> VictoriaParcial()
    {
        bool limpio = await Reiniciar();
        var gestor = Gestor;
        gestor.ActivarManualmente();
        Teletransportar(Encuentro);
        bool victoria = await Hasta(() => gestor.Resultado == ResultadoSimulacro.Exito, 4);
        return new { limpio, victoria, Misiones.Rescatados, Misiones.Puntuacion, Misiones.PuntuacionMaxima,
            panel = GameObject.Find("/HUD/Interfaz simulacro/Resultados") != null };
    }

    static async Task<bool> Reiniciar()
    {
        var anterior = Gestor;
        anterior.Reiniciar();
        bool nueva = await Hasta(() => Gestor != null && Gestor != anterior &&
            Gestor.Estado == EstadoSimulacro.Normal, 6);
        return nueva && Misiones.Puntuacion == 0 && Misiones.Rescatados == 0 && !Misiones.AlarmaManual;
    }

    public static async Task<object> Humo()
    {
        var control = Jugador.GetComponent<ControladorPrimeraPersona>();
        var salud = Jugador.GetComponent<SaludJugador>();
        var gestor = Gestor;
        Vector3 antes = control.transform.position;
        control.enabled = false;
        try
        {
            if (gestor.Estado == EstadoSimulacro.Normal) gestor.IniciarEmergencia();
            await Hasta(() => gestor.Segundos > 6.20f, 9);
            Teletransportar(new Vector3(-7.1f, 0, .63f));
            await Hasta(() => false, .16);
            float pie = await DanioPorSegundo(salud);
            bool seAgacho = control.CambiarPostura(true);
            float agachado = await DanioPorSegundo(salud);
            return new { pie, agachado, seAgacho };
        }
        finally
        {
            Teletransportar(antes);
            control.CambiarPostura(false);
            control.enabled = true;
        }
    }

    static async Task<float> DanioPorSegundo(SaludJugador salud)
    {
        float vida = salud.Vida;
        double inicio = Time.timeAsDouble;
        await Hasta(() => Time.timeAsDouble - inicio >= .66, 2);
        return (vida - salud.Vida) / (float)(Time.timeAsDouble - inicio);
    }

    public static string Vista(float x, float y, float z, float tx, float ty, float tz, float fov)
    {
        const string nombre = "VistaTemporalAmpliacion";
        Camera camara = Resources.FindObjectsOfTypeAll<Camera>().FirstOrDefault(c => c.name == nombre);
        if (camara == null)
        {
            var go = new GameObject(nombre) { hideFlags = HideFlags.HideAndDontSave };
            camara = go.AddComponent<Camera>();
        }
        camara.CopyFrom(Camera.main);
        camara.enabled = true;
        camara.depth = -99;
        camara.fieldOfView = fov;
        var origen = new Vector3(x, y, z);
        camara.transform.SetPositionAndRotation(origen, Quaternion.LookRotation(new Vector3(tx, ty, tz) - origen));
        return nombre;
    }

    public static void CerrarVista()
    {
        Camera camara = Resources.FindObjectsOfTypeAll<Camera>().FirstOrDefault(c => c.name == "VistaTemporalAmpliacion");
        if (camara != null) UnityEngine.Object.DestroyImmediate(camara.gameObject);
    }

    static bool CercaEncuentro(Vector3 pos) => Mathf.Abs(pos.y - Encuentro.y) < 1 &&
        Vector3.Distance(pos, Encuentro) < 11.6f;

    static async Task PulsarE(Keyboard teclado)
    {
        InputSystem.QueueStateEvent(teclado, new KeyboardState(Key.E));
        await Hasta(() => false, .14);
        InputSystem.QueueStateEvent(teclado, new KeyboardState());
        await Hasta(() => false, .10);
    }

    static bool ApuntarA(PersonaEvacuando persona)
    {
        var col = persona.GetComponent<CapsuleCollider>();
        Vector3 objetivo = col.bounds.center + Vector3.up * .26f;
        Vector3 pie = persona.transform.position;
        foreach (float d in new[] { 1.25f, .93f, 1.68f })
            for (int i = 0; i < 12; i++)
            {
                float angulo = i * Mathf.PI / 6;
                var candidato = pie + new Vector3(Mathf.Cos(angulo), 0, Mathf.Sin(angulo)) * d;
                if (!NavMesh.SamplePosition(candidato, out var muestra, .28f, NavMesh.AllAreas) ||
                    Mathf.Abs(muestra.position.y - pie.y) > .4f) continue;
                Teletransportar(muestra.position);
                var camara = Camera.main.transform;
                camara.rotation = Quaternion.LookRotation(objetivo - camara.position);
                if (Physics.Raycast(camara.position, camara.forward, out var golpe, 3.08f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide) && golpe.collider == col) return true;
            }
        return false;
    }

    static void Teletransportar(Vector3 p)
    {
        Jugador.GetComponent<ControladorPrimeraPersona>().Teletransportar(p + Vector3.up * .06f);
        Physics.SyncTransforms();
        Jugador.GetComponent<CharacterController>().Move(Vector3.down * .17f);
    }

    static bool Andar(CharacterController cc, Vector3 destino)
    {
        for (int i = 0; i < 90; i++)
        {
            Vector3 avance = destino - cc.transform.position;
            avance.y = 0;
            if (avance.sqrMagnitude < .0016f) break;
            cc.Move(Vector3.ClampMagnitude(avance, .068f) + Vector3.down * .044f);
            cc.Move(Vector3.down * .046f);
        }
        Vector3 delta = destino - cc.transform.position;
        return Mathf.Abs(delta.y) < .19f && new Vector2(delta.x, delta.z).magnitude < .15f;
    }

    static float Ruta(Vector3 desde, Vector3 hasta)
    {
        var p = new NavMeshPath();
        if (!NavMesh.SamplePosition(desde, out var a, .9f, NavMesh.AllAreas) ||
            !NavMesh.SamplePosition(hasta, out var b, .9f, NavMesh.AllAreas) ||
            !NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, p) ||
            p.status != NavMeshPathStatus.PathComplete) return -1;
        float largo = 0;
        for (int i = 1; i < p.corners.Length; i++) largo += Vector3.Distance(p.corners[i - 1], p.corners[i]);
        return largo;
    }

    static async Task<bool> Hasta(Func<bool> listo, double segundos)
    {
        double fin = Time.realtimeSinceStartupAsDouble + segundos;
        while (!listo() && Time.realtimeSinceStartupAsDouble < fin) await Task.Yield();
        return listo();
    }
}
