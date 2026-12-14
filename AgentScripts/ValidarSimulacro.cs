using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

public static class ValidarSimulacro
{
    static GestorEmergencia Gestor => GameObject.Find("/Emergencia/GestorEmergencia").GetComponent<GestorEmergencia>();
    static MisionesEvacuacion Misiones => GameObject.Find("/Gestores").GetComponent<MisionesEvacuacion>();
    static SaludJugador Salud => GameObject.Find("/Jugador").GetComponent<SaludJugador>();
    static ControladorPrimeraPersona Control => Salud.GetComponent<ControladorPrimeraPersona>();
    static Camera Camara => Camera.main;
    static Vector3 Encuentro => GameObject.Find("/Exterior/PuntoEncuentro").transform.position;

    public static object Escena()
    {
        Transform edificio = GameObject.Find("/Edificio_FICCT").transform;
        var muestras = new Dictionary<string, bool>();
        var salas = new List<string>();
        for (int p = 0; p < 5; p++)
        {
            string nivel = p == 0 ? "PlantaBaja" : $"Piso{p:00}";
            muestras[nivel] = Camino(new Vector3(1, p * 3.6f, .45f), Encuentro, out _);
            if (p == 0) continue;
            foreach (Transform sala in edificio.Find(nivel + "/Aulas"))
            {
                string nombre = sala.name;
                string codigo = nombre.Substring(nombre.LastIndexOf(' ') + 1);
                Transform rotulo = sala.Find((p == 4 ? "LAB " : "AULA ") + codigo);
                if (rotulo == null) continue;
                salas.Add(nombre);
                Vector3 punto = rotulo.position + new Vector3(0, -2.62f, Mathf.Sign(rotulo.position.z) * .87f);
                muestras[nombre] = Camino(punto, Encuentro, out _);
            }
        }
        foreach (Transform salida in edificio.Find("Salidas"))
            if (salida.name == "SalidaPrincipal" || salida.name == "SalidaEmergencia")
                muestras[salida.name] = Camino(salida.position, Encuentro, out _);
        var personas = GameObject.Find("/Personas").GetComponentsInChildren<PersonaEvacuando>();
        var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/FICCT/SenalEvacuacion.shadergraph");
        return new
        {
            salas, rutasIncompletas = muestras.Where(x => !x.Value).Select(x => x.Key),
            muestras = muestras.Count,
            escalera = edificio.Find("Escaleras").Cast<Transform>().Select(t => t.childCount),
            balcon = edificio.GetComponentsInChildren<Transform>().Count(t => t.name == "Balcón frontal"),
            ascensores = edificio.Find("Ascensores").childCount,
            biblioteca = edificio.Find("PlantaBaja/Aulas/Biblioteca") != null,
            npcs = personas.Length, rescatables = personas.Count(p => p.RequiereRescate),
            npcsEnNavMesh = personas.Count(p => NavMesh.SamplePosition(p.transform.position, out _, .32f, NavMesh.AllAreas)),
            nav = edificio.GetComponentInChildren<NavMeshSurface>().navMeshData != null,
            shader = shader != null && !ShaderUtil.ShaderHasError(shader) &&
                shader.FindPropertyIndex("_EstadoRuta") >= 0 && shader.FindPropertyIndex("_Frecuencia") >= 0,
            sinais = edificio.GetComponentsInChildren<SenalEvacuacion>().Length
        };
    }

    public static object CaminarEscaleras()
    {
        AsegurarPlay();
        var cc = Salud.GetComponent<CharacterController>();
        Vector3 origen = cc.transform.position;
        var resultados = new Dictionary<string, bool>();
        foreach (float x in new[] { -19.2f, 19.2f })
            for (int piso = 0; piso < 4; piso++)
            {
                float y = 3.6f * piso;
                float bajo = piso == 1 && x < 0 ? 1.62f : .42f;
                float alto = piso == 0 && x < 0 ? 1.62f : .42f;
                Vector3[] camino =
                {
                    new Vector3(x - 3.21f, y, bajo), new Vector3(x - 3.21f, y, 3.61f),
                    new Vector3(x + 2.96f, y + 1.8f, 3.61f), new Vector3(x + 2.96f, y + 1.8f, 6.32f),
                    new Vector3(x - 3.21f, y + 3.6f, 6.32f), new Vector3(x - 3.21f, y + 3.6f, alto)
                };
                var nombre = (x < 0 ? "A" : "B") + piso;
                Teletransportar(camino[0]);
                resultados[nombre + " sube"] = camino.Skip(1).All(p => Andar(cc, p));
                Teletransportar(camino[5]);
                resultados[nombre + " baja"] = camino.Reverse().Skip(1).All(p => Andar(cc, p));
            }
        Teletransportar(origen);
        return resultados;
    }

    static bool Andar(CharacterController cc, Vector3 destino)
    {
        for (int i = 0; i < 160; i++)
        {
            Vector3 delta = destino - cc.transform.position;
            delta.y = 0;
            if (delta.sqrMagnitude < .0025f) break;
            cc.Move(Vector3.ClampMagnitude(delta, .075f) + Vector3.down * .04f);
            cc.Move(Vector3.down * .048f);
        }
        Vector3 diferencia = destino - cc.transform.position;
        return Mathf.Abs(diferencia.y) < .19f && new Vector2(diferencia.x, diferencia.z).magnitude < .16f;
    }

    public static async Task<object> Victoria()
    {
        AsegurarPlay();
        var gestor = Gestor;
        var misiones = Misiones;
        var salud = Salud;
        var control = Control;
        var personas = GameObject.Find("/Personas").GetComponentsInChildren<PersonaEvacuando>();
        var rescatables = personas.Where(p => p.RequiereRescate).ToArray();
        var normales = personas.Where(p => !p.RequiereRescate).ToArray();
        var previas = normales.Select(p => p.transform.position).ToArray();
        bool inicioNormal = gestor.Estado == EstadoSimulacro.Normal;
        await Hasta(() => normales.Where((p, i) => Vector3.Distance(p.transform.position, previas[i]) > .7f).Count() >= 3, 4);
        int actividadNormal = normales.Where((p, i) => Vector3.Distance(p.transform.position, previas[i]) > .7f).Count();

        control.enabled = false;
        var pulsador = GameObject.Find("/Interactuables/PulsadoresAlarma/Pulsador 1").GetComponent<PulsadorAlarma>();
        bool alarmaPorRayo = Interactuar(pulsador, new Vector3(-18.68f, 0, .98f), pulsador.transform.position);
        float inicioEmergencia = gestor.Segundos;
        gestor.ActivarManualmente();
        bool alarmaUnica = gestor.Segundos >= inicioEmergencia;
        bool audioAlarma = gestor.GetComponent<AudioSource>().isPlaying;
        bool luzNormalApagada = GameObject.Find("/Edificio_FICCT").GetComponentsInChildren<Light>()
            .Where(l => l.type == LightType.Point).All(l => !l.enabled);
        bool luzEmergencia = GameObject.Find("/Emergencia/LucesEmergencia").GetComponentsInChildren<Light>().All(l => l.enabled);

        PersonaEvacuando alex = personas.Single(p => p.name == "Alex");
        bool orientacion = Interactuar(alex, alex.transform.position - Vector3.forward * 1.4f,
            alex.transform.position + Vector3.up * 1.16f);
        var ext = GameObject.Find("/Interactuables/Extintores").GetComponentInChildren<ExtintorRecogible>();
        bool recogido = Interactuar(ext, new Vector3(-16.05f, 0, -.3f), ext.transform.position);
        Fuego pequeno = GameObject.Find("/Emergencia/Fuego_1").GetComponent<Fuego>();
        Fuego grande = GameObject.Find("/Emergencia/Fuego_2").GetComponent<Fuego>();
        ExtintorJugador equipo = Salud.GetComponent<ExtintorJugador>();
        Teletransportar(new Vector3(-12.44f, 0, -3.97f));
        Mirar(pequeno.GetComponent<BoxCollider>().bounds.center);
        Physics.Raycast(Camara.transform.position, Camara.transform.forward, out var impactoPequeno, 6.5f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
        bool descarga = false;
        for (int i = 0; i < 12; i++) descarga |= equipo.Usar(true, .22f);
        bool apago = pequeno.Estado == Fuego.EstadoFuego.Extinguido;
        equipo.Usar(false, 0);
        Teletransportar(new Vector3(11.64f, 7.2f, 5.17f));
        Mirar(grande.GetComponent<BoxCollider>().bounds.center);
        bool impactoGrande = Physics.Raycast(Camara.transform.position, Camara.transform.forward,
            out var golpeGrande, 6.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide) &&
            golpeGrande.collider.GetComponentInParent<Fuego>() == grande;
        bool noApagaGrande = impactoGrande && !equipo.Usar(true, .4f) && grande.Estado == Fuego.EstadoFuego.Activo;
        equipo.Usar(false, 0);

        Teletransportar(new Vector3(-7.1f, 0, .6f));
        await Hasta(() => gestor.Segundos > 3.2f, 5);
        float antes = salud.Vida;
        double t = Time.timeAsDouble;
        await Hasta(() => Time.timeAsDouble - t >= .7, 2);
        float humoDePie = (antes - salud.Vida) / (float)(Time.timeAsDouble - t);
        bool seAgacho = control.CambiarPostura(true);
        antes = salud.Vida;
        t = Time.timeAsDouble;
        await Hasta(() => Time.timeAsDouble - t >= .7, 2);
        float humoAgachado = (antes - salud.Vida) / (float)(Time.timeAsDouble - t);
        Teletransportar(new Vector3(-23.1f, 0, .6f));
        control.CambiarPostura(false);

        var rutasOriginales = new Vector3(-21.85f, 3.6f, 5.66f);
        bool habiaRuta = Camino(rutasOriginales, Encuentro, out float longitudAntes);
        var salidasAntes = GameObject.Find("/Edificio_FICCT").GetComponentsInChildren<SenalEvacuacion>();
        bool senalEmergencia = salidasAntes.Any(s => s.EstadoVisual == 1);
        var acompanan = new List<bool>();
        foreach (var persona in rescatables)
        {
            Vector3 pos = persona.transform.position;
            bool rayo = Interactuar(persona, pos + Vector3.left * 1.1f, pos + Vector3.up * 1.24f);
            acompanan.Add(rayo && persona.SigueJugador);
        }
        int noCuentaAlAyudar = misiones.Rescatados;
        Teletransportar(new Vector3(-25.89f, 0, .47f));
        float vidaAntesEspera = salud.Vida;
        Time.timeScale = 3;
        var bloqueo = GameObject.Find("/Emergencia/Bloqueos").GetComponent<BloqueoRuta>();
        bool seActivoBloqueo = await Hasta(() => bloqueo.Bloqueada, 15);
        await Hasta(() => Camino(rutasOriginales, Encuentro, out float longitud) && longitud > longitudAntes + 10, 4);
        bool hayRutaAlternativa = Camino(rutasOriginales, Encuentro, out float longitudDespues);
        bool bloqueoFisico = Physics.Raycast(new Vector3(-21.25f, 1.37f, 3.61f), Vector3.right,
            out var choque, 1.8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
            choque.collider.name == "Derrumbe ruta A";
        bool senalBloqueo = salidasAntes.Any(s => s.EstadoVisual == 2) && salidasAntes.Any(s => s.EstadoVisual == 1);
        bool propago = await Hasta(() => GameObject.Find("/Emergencia/Focos adicionales").GetComponentsInChildren<Fuego>()
            .All(f => f.Estado == Fuego.EstadoFuego.Activo), 16);
        bool llegaronCerca = await Hasta(() => rescatables.All(p =>
            Vector3.Distance(p.transform.position, Encuentro) < 8), 38);
        float[] distanciasRescate = rescatables.Select(p => Vector3.Distance(p.transform.position, Encuentro)).ToArray();
        Teletransportar(Encuentro + Vector3.right * .2f);
        bool victoria = await Hasta(() => gestor.Resultado == ResultadoSimulacro.Exito, 9);
        int rescatados = misiones.Rescatados;
        bool sinDuplicar = rescatables.All(p => !misiones.RegistrarRescate(p)) && misiones.Rescatados == rescatados;
        int evacuados = normales.Count(p => p.Estado == PersonaEvacuando.Actividad.Evacuado);
        float tiempo = gestor.Segundos;
        bool panel = GameObject.Find("/HUD/Interfaz simulacro/Resultados") != null && Time.timeScale == 0;
        return new { inicioNormal, actividadNormal, alarmaPorRayo, alarmaUnica, audioAlarma, luzNormalApagada, luzEmergencia,
            orientacion, recogido, descarga, apago, noApagaGrande, seAgacho, humoDePie, humoAgachado,
            habiaRuta, longitudAntes, seActivoBloqueo, bloqueoFisico, hayRutaAlternativa, longitudDespues, senalEmergencia, senalBloqueo,
            propago, acompanan, noCuentaAlAyudar, llegaronCerca, distanciasRescate,
            victoria, rescatados, sinDuplicar, evacuados, tiempo, panel, vidaAntesEspera,
            vidaFinal = salud.Vida, impactoPequeno = impactoPequeno.collider != null ? impactoPequeno.collider.name : null,
            impactoGrande };
    }

    public static async Task<object> Derrota()
    {
        AsegurarPlay();
        GestorEmergencia anterior = Gestor;
        Transform resultado = GameObject.Find("/HUD").transform.Find("Interfaz simulacro/Resultados");
        if (anterior.Estado == EstadoSimulacro.Finalizado)
            resultado.Find("Informe/Reiniciar").GetComponent<Button>().onClick.Invoke();
        await Hasta(() => Gestor != anterior && Gestor.Estado == EstadoSimulacro.Normal, 6);
        var gestor = Gestor;
        var misiones = Misiones;
        bool reinicioLimpio = gestor != anterior && gestor.Estado == EstadoSimulacro.Normal && misiones.Rescatados == 0 &&
            !misiones.AlarmaManual && !misiones.Llegada && !misiones.Orientado && Salud.Vida == Salud.VidaMaxima &&
            !GameObject.Find("/Emergencia/Bloqueos").GetComponent<BloqueoRuta>().Bloqueada && Time.timeScale == 1;
        var estado = gestor.Estado;
        Time.timeScale = 4;
        bool alarmaAutomatica = await Hasta(() => gestor.Estado == EstadoSimulacro.Emergencia, 10);
        var fuego = GameObject.Find("/Emergencia/Fuego_1").GetComponent<BoxCollider>();
        Vector3 pos = fuego.bounds.center;
        pos.y = 0;
        Teletransportar(pos + Vector3.right * .38f);
        Salud.GetComponent<CharacterController>().Move(Vector3.left * .34f);
        bool derrota = await Hasta(() => gestor.Resultado == ResultadoSimulacro.Fracaso, 9);
        bool panel = GameObject.Find("/HUD/Interfaz simulacro/Resultados") != null;
        float vida = Salud.Vida;
        float tiempo = gestor.Segundos;
        return new { reinicioLimpio, estado = estado.ToString(), alarmaAutomatica, derrota, panel, vida, tiempo };
    }

    public static async Task<object> Entradas()
    {
        AsegurarPlay();
        var configuracion = InputSystem.settings;
        var comportamiento = configuracion.editorInputBehaviorInPlayMode;
        var segundoPlano = configuracion.backgroundBehavior;
        var teclado = InputSystem.AddDevice<Keyboard>();
        var raton = InputSystem.AddDevice<Mouse>();
        var control = Control;
        var origen = control.transform.position;
        var direccion = control.transform.rotation;
        var piso = new Vector3(-1, 0, 15);
        try
        {
            configuracion.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            configuracion.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var medidas = new Dictionary<string, float>();
            var teclas = new[] { Key.W, Key.A, Key.S, Key.D };
            var vectores = new[] { Vector3.forward, Vector3.left, Vector3.back, Vector3.right };
            for (int i = 0; i < teclas.Length; i++)
            {
                Teletransportar(piso);
                control.transform.rotation = Quaternion.identity;
                Vector3 antes = control.transform.position;
                await Sostener(teclado, .51, teclas[i]);
                medidas[teclas[i].ToString()] = Vector3.Dot(control.transform.position - antes, vectores[i]);
                await Soltar(teclado);
            }
            Teletransportar(piso);
            await Sostener(teclado, .51, Key.LeftShift, Key.W);
            float carrera = control.transform.position.z - piso.z;
            await Soltar(teclado);
            await Sostener(teclado, .25, Key.LeftCtrl);
            bool agachado = control.EstaAgachado;
            await Soltar(teclado);
            float orientacion = control.transform.eulerAngles.y;
            InputSystem.QueueStateEvent(raton, new MouseState { delta = new Vector2(36, 9) });
            await EsperarReal(.22);
            float giro = Mathf.Abs(Mathf.DeltaAngle(orientacion, control.transform.eulerAngles.y));
            control.enabled = false;
            var pulsador = GameObject.Find("/Interactuables/PulsadoresAlarma/Pulsador 1").transform;
            Teletransportar(new Vector3(-18.65f, 0, .98f));
            Mirar(pulsador.position);
            await EsperarReal(.12);
            string mensajeE = Salud.GetComponent<InteraccionJugador>().Contexto;
            await Sostener(teclado, .30, Key.E);
            bool accionE = Misiones.AlarmaManual;
            await Soltar(teclado);
            var extintor = GameObject.Find("/Interactuables/Extintores").GetComponentInChildren<ExtintorRecogible>();
            Teletransportar(new Vector3(-16.05f, 0, -.3f));
            Mirar(extintor.transform.position);
            await EsperarReal(.12);
            await Sostener(teclado, .30, Key.E);
            await Soltar(teclado);
            var equipo = Salud.GetComponent<ExtintorJugador>();
            bool recogioConE = equipo.Equipado;
            float carga = equipo.Carga;
            var fuego = GameObject.Find("/Emergencia/Fuego_1").GetComponent<Fuego>();
            Teletransportar(new Vector3(-12.44f, 0, -3.97f));
            Mirar(fuego.GetComponent<BoxCollider>().bounds.center);
            double hasta = Time.realtimeSinceStartupAsDouble + 2;
            while (Time.realtimeSinceStartupAsDouble < hasta)
            {
                InputSystem.QueueStateEvent(raton, new MouseState { buttons = 1 });
                await EsperarReal(.055);
            }
            bool clicDescargo = equipo.Carga < carga;
            var particulas = Camara.GetComponentsInChildren<ParticleSystem>().FirstOrDefault(p => p.name == "Espuma");
            bool espumaVisible = particulas != null && particulas.isEmitting;
            bool clicApago = fuego.Estado == Fuego.EstadoFuego.Extinguido;
            InputSystem.QueueStateEvent(raton, new MouseState());
            await EsperarReal(.14);
            return new { medidas, carrera, agachado, giro, mensajeE, accionE, recogioConE, clicDescargo, espumaVisible, clicApago };
        }
        finally
        {
            InputSystem.RemoveDevice(raton);
            InputSystem.RemoveDevice(teclado);
            configuracion.editorInputBehaviorInPlayMode = comportamiento;
            configuracion.backgroundBehavior = segundoPlano;
            Teletransportar(origen);
            control.transform.rotation = direccion;
            control.enabled = true;
        }
    }

    static async Task Sostener(Keyboard teclado, double segundos, params Key[] teclas)
    {
        double fin = Time.realtimeSinceStartupAsDouble + segundos;
        while (Time.realtimeSinceStartupAsDouble < fin)
        {
            InputSystem.QueueStateEvent(teclado, new KeyboardState(teclas));
            await EsperarReal(.055);
        }
    }

    static async Task Soltar(Keyboard teclado)
    {
        InputSystem.QueueStateEvent(teclado, new KeyboardState());
        await EsperarReal(.12);
    }

    static async Task EsperarReal(double segundos)
    {
        double fin = Time.realtimeSinceStartupAsDouble + segundos;
        while (Time.realtimeSinceStartupAsDouble < fin) await Task.Yield();
    }

    static void AsegurarPlay()
    {
        if (!Application.isPlaying) throw new InvalidOperationException("La comprobación requiere Play Mode.");
    }

    static bool Interactuar(Component componente, Vector3 jugador, Vector3 objetivo)
    {
        Teletransportar(jugador);
        Mirar(objetivo);
        if (!Physics.Raycast(Camara.transform.position, Camara.transform.forward, out var impacto, 3.1f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide)) return false;
        var accion = impacto.collider.GetComponentInParent<IInteractuable>();
        if (!ReferenceEquals(accion, componente) || string.IsNullOrEmpty(accion.MensajeInteraccion)) return false;
        accion.Interactuar(Salud.GetComponent<InteraccionJugador>());
        return true;
    }

    static void Teletransportar(Vector3 punto)
    {
        Control.Teletransportar(punto + Vector3.up * .07f);
        Physics.SyncTransforms();
        Salud.GetComponent<CharacterController>().Move(Vector3.down * .15f);
    }

    static void Mirar(Vector3 punto) => Camara.transform.rotation = Quaternion.LookRotation(punto - Camara.transform.position);

    static bool Camino(Vector3 inicio, Vector3 fin, out float longitud)
    {
        longitud = 0;
        var ruta = new NavMeshPath();
        if (!NavMesh.SamplePosition(inicio, out var a, .95f, NavMesh.AllAreas) ||
            !NavMesh.SamplePosition(fin, out var b, .95f, NavMesh.AllAreas) ||
            !NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, ruta)) return false;
        for (int i = 1; i < ruta.corners.Length; i++) longitud += Vector3.Distance(ruta.corners[i - 1], ruta.corners[i]);
        return ruta.status == NavMeshPathStatus.PathComplete;
    }

    static async Task<bool> Hasta(Func<bool> condicion, double segundos)
    {
        double fin = Time.realtimeSinceStartupAsDouble + segundos;
        while (!condicion() && Time.realtimeSinceStartupAsDouble < fin) await Task.Yield();
        return condicion();
    }
}
