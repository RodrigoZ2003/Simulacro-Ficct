using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class ValidarFICCT
{
    const float Altura = 3.6f;
    static readonly float[] Nucleos = { -19.2f, 19.2f };
    static readonly Vector3 Encuentro = new Vector3(1, 0, 20);
    static readonly Vector3 Inicio = new Vector3(-10.25f, .04f, -15.6f);
    static CharacterController Controlador => GameObject.Find("/Jugador").GetComponent<CharacterController>();
    static Slider Barra => GameObject.Find("/HUD/BarraVida").GetComponent<Slider>();

    public static object ComprobarNavMesh()
    {
        GameObject edificio = GameObject.Find("/Edificio_FICCT");
        var superficie = edificio.GetComponentInChildren<NavMeshSurface>();
        var rutas = new Dictionary<string, object>();
        for (int piso = 0; piso < 4; piso++)
            rutas[$"Piso {piso} → encuentro"] = Ruta(new Vector3(0, piso * Altura, .2f), Encuentro);
        rutas["Acceso principal → encuentro"] = Ruta(Inicio, Encuentro);
        rutas["Salida posterior → encuentro"] = Ruta(new Vector3(15.05f, 0, 8.41f), Encuentro);
        var aulasSinRuta = new List<string>();
        int salas = 0;
        for (int piso = 0; piso < 4; piso++)
        {
            string grupo = piso == 0 ? "PlantaBaja" : $"Piso{piso:00}";
            foreach (Transform sala in edificio.transform.Find(grupo + "/Aulas"))
            {
                if (!sala.name.StartsWith("Aula ") && !sala.name.StartsWith("Laboratorio "))
                    continue;
                salas++;
                string codigo = sala.name.Substring(sala.name.LastIndexOf(' ') + 1);
                Transform placa = sala.Find((sala.name.StartsWith("Aula ") ? "AULA " : "LAB ") + codigo);
                Vector3 umbralInterior = placa.position + new Vector3(0, -2.62f, Mathf.Sign(placa.position.z) * .97f);
                if (EstadoRuta(umbralInterior, Encuentro, out _, out _) != NavMeshPathStatus.PathComplete)
                    aulasSinRuta.Add(sala.name);
            }
        }
        var ui = GameObject.Find("/HUD");
        return new
        {
            escena = SceneManager.GetActiveScene().path,
            datosNavMesh = AssetDatabase.GetAssetPath(superficie.navMeshData),
            vertices = NavMesh.CalculateTriangulation().vertices.Length,
            rutas,
            salas,
            aulasSinRuta,
            entradaEnBuild = Array.Exists(EditorBuildSettings.scenes, s => s.enabled && s.path == SceneManager.GetActiveScene().path),
            sinMensajeTemporal = ui.transform.Find("PruebaMCP") == null
        };
    }

    static object Ruta(Vector3 inicio, Vector3 fin)
    {
        var estado = EstadoRuta(inicio, fin, out bool origen, out int esquinas);
        return new { origen, estado = estado.ToString(), esquinas };
    }

    static NavMeshPathStatus EstadoRuta(Vector3 inicio, Vector3 fin, out bool origen, out int esquinas)
    {
        var camino = new NavMeshPath();
        origen = NavMesh.SamplePosition(inicio, out NavMeshHit a, 1.25f, NavMesh.AllAreas);
        if (origen && NavMesh.SamplePosition(fin, out NavMeshHit b, 1.25f, NavMesh.AllAreas))
            NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, camino);
        esquinas = camino.corners.Length;
        return camino.status;
    }

    public static object Recorrer()
    {
        if (!Application.isPlaying)
            throw new InvalidOperationException("La prueba requiere Play Mode.");

        CharacterController cc = Controlador;
        Vector3 origen = cc.transform.position;
        Quaternion orientacion = cc.transform.rotation;
        var pruebas = new Dictionary<string, object>();
        try
        {
            foreach (float c in Nucleos)
            {
                string nucleo = c < 0 ? "A" : "B";
                Vector3 aterrizaje = new Vector3(c - 3.21f, 0, .42f);
                Reiniciar(cc, aterrizaje);
                for (int piso = 0; piso < 3; piso++)
                    pruebas[$"{nucleo} subida {piso}→{piso + 1}"] = Seguir(cc, Escalera(c, piso));

                Reiniciar(cc, aterrizaje + Vector3.up * Altura * 3);
                for (int piso = 2; piso >= 0; piso--)
                {
                    List<Vector3> tramo = Escalera(c, piso);
                    tramo.Reverse();
                    pruebas[$"{nucleo} bajada {piso + 1}→{piso}"] = Seguir(cc, tramo);
                }
            }
            Reiniciar(cc, new Vector3(-10.25f, 0, .42f));
            pruebas["Salida principal y paseo oeste"] = Seguir(cc, new[]
            {
                new Vector3(-10.25f, 0, -14.9f), new Vector3(-26.1f, 0, -14.9f),
                new Vector3(-26.1f, 0, 20), new Vector3(-22.5f, 0, 20), Encuentro
            });
            Reiniciar(cc, new Vector3(15.05f, 0, .42f));
            pruebas["Salida de emergencia y patio"] = Seguir(cc, new[]
            {
                new Vector3(15.05f, 0, 9.4f), new Vector3(15.05f, 0, 20),
                Encuentro
            });
            Reiniciar(cc, new Vector3(1.65f, 0, .1f));
            pruebas["Puerta de aula"] = Seguir(cc, new[] { new Vector3(1.65f, 0, -3.1f) });
            Reiniciar(cc, new Vector3(-1.5f, 0, .1f));
            pruebas["Colisión de muro"] = Bloqueo(cc, new Vector3(-1.5f, 0, -3.55f), p => p.z > -2.22f);
            Reiniciar(cc, new Vector3(-.89f, 0, -2.79f));
            pruebas["Colisión de pupitre"] = Bloqueo(cc, new Vector3(-.89f, 0, -3.77f), p =>
                p.z > -3.43f && Mathf.Abs(p.x + .89f) < .24f);
            Reiniciar(cc, new Vector3(-19.2f, 3 * Altura, .5f));
            pruebas["Barandilla del hueco superior"] = Bloqueo(cc,
                new Vector3(-19.2f, 3 * Altura, 3.62f), p => p.z < 2.38f && p.y > 10.7f);
            var losas = new List<bool>();
            for (int piso = 0; piso < 4; piso++)
            {
                Reiniciar(cc, new Vector3(2.2f, piso * Altura, .1f));
                for (int j = 0; j < 16; j++)
                    cc.Move(Vector3.down * .12f);
                losas.Add(Mathf.Abs(cc.transform.position.y - piso * Altura) < .14f && cc.isGrounded);
            }
            return new { pruebas, losas };
        }
        finally
        {
            Reiniciar(cc, origen);
            cc.transform.rotation = orientacion;
        }
    }

    static List<Vector3> Escalera(float c, int piso)
    {
        float y = piso * Altura;
        return new List<Vector3>
        {
            new Vector3(c - 3.21f, y, .42f),
            new Vector3(c - 3.21f, y, 3.61f),
            new Vector3(c + 2.96f, y + Altura / 2, 3.61f),
            new Vector3(c + 2.96f, y + Altura / 2, 6.32f),
            new Vector3(c - 3.21f, y + Altura, 6.32f),
            new Vector3(c - 3.21f, y + Altura, .42f)
        };
    }

    static object Seguir(CharacterController cc, IEnumerable<Vector3> puntos)
    {
        var resultados = new List<object>();
        bool completo = true;
        foreach (Vector3 punto in puntos)
        {
            Caminar(cc, punto);
            Vector3 actual = cc.transform.position;
            bool paso = Vector2.Distance(new Vector2(punto.x, punto.z), new Vector2(actual.x, actual.z)) < .18f &&
                Mathf.Abs(actual.y - punto.y) < .19f;
            resultados.Add(new { paso, esperado = Posicion(punto), real = Posicion(actual) });
            if (!paso) { completo = false; break; }
        }
        return new { completo, obstaculo = completo ? null : resultados[resultados.Count - 1] };
    }

    static object Bloqueo(CharacterController cc, Vector3 objetivo, Func<Vector3, bool> verificar)
    {
        Caminar(cc, objetivo);
        return new { bloqueado = verificar(cc.transform.position), real = Posicion(cc.transform.position) };
    }

    static void Caminar(CharacterController cc, Vector3 destino)
    {
        const float paso = .072f;
        Vector3 inicio = cc.transform.position;
        float distancia = Vector2.Distance(new Vector2(inicio.x, inicio.z), new Vector2(destino.x, destino.z));
        int iteraciones = Mathf.CeilToInt(distancia / paso) + 14;
        for (int i = 0; i < iteraciones; i++)
        {
            Vector3 delta = destino - cc.transform.position;
            delta.y = 0;
            if (delta.sqrMagnitude < .001f)
            {
                cc.Move(Vector3.down * .095f);
                break;
            }
            cc.Move(Vector3.ClampMagnitude(delta, paso) + Vector3.down * .037f);
            cc.Move(Vector3.down * .055f);
        }
    }

    static void Reiniciar(CharacterController cc, Vector3 posicion)
    {
        cc.gameObject.SendMessage("Teletransportar", posicion + Vector3.up * .035f);
        Physics.SyncTransforms();
        cc.Move(Vector3.down * .24f);
    }

    static float[] Posicion(Vector3 p) =>
        new[] { (float)Math.Round(p.x, 2), (float)Math.Round(p.y, 2), (float)Math.Round(p.z, 2) };

    public static async Task<object> MovimientoConMando()
    {
        if (!Application.isPlaying)
            throw new InvalidOperationException("La prueba requiere Play Mode.");

        CharacterController cc = Controlador;
        Transform jugador = cc.transform;
        Reiniciar(cc, Inicio);
        var mando = InputSystem.AddDevice<Gamepad>();
        var configuracion = new SerializedObject(cc.GetComponent("ControladorPrimeraPersona"));
        var entrada = (InputActionReference)configuracion.FindProperty("accionMover").objectReferenceValue;
        InputActionAsset acciones = entrada.action.actionMap.asset;
        var dispositivos = acciones.devices;
        acciones.devices = new ReadOnlyArray<InputDevice>(new InputDevice[] { mando });
        try
        {
            jugador.rotation = Quaternion.identity;
            Vector3 previo = jugador.position;
            await Sostener(() => InputSystem.QueueStateEvent(mando,
                new GamepadState { leftStick = Vector2.up }), .63);
            float avanceMando = Vector3.Dot(jugador.position - previo, jugador.forward);
            InputSystem.QueueStateEvent(mando, new GamepadState());
            await Esperar(.16);
            return new { avanceMando };
        }
        finally
        {
            acciones.devices = dispositivos;
            InputSystem.RemoveDevice(mando);
            Reiniciar(cc, Inicio);
        }
    }

    public static async Task<object> Sistemas()
    {
        if (!Application.isPlaying)
            throw new InvalidOperationException("La prueba requiere Play Mode.");

        CharacterController cc = Controlador;
        Transform jugador = cc.transform;
        var teclado = InputSystem.AddDevice<Keyboard>();
        var configuracion = new SerializedObject(cc.GetComponent("ControladorPrimeraPersona"));
        var entrada = (InputActionReference)configuracion.FindProperty("accionMover").objectReferenceValue;
        InputActionAsset acciones = entrada.action.actionMap.asset;
        var dispositivos = acciones.devices;
        acciones.devices = new ReadOnlyArray<InputDevice>(new InputDevice[] { teclado });
        try
        {
            Reiniciar(cc, new Vector3(42, -5, 42));
            bool limite = await Hasta(() => Vector3.Distance(jugador.position, Inicio) < .24f, 1.5);

            GameObject fuego = GameObject.Find("/Emergencia/Fuego_1");
            GameObject fuego2 = GameObject.Find("/Emergencia/Fuego_2");
            await Hasta(() => fuego.GetComponentInChildren<ParticleSystem>().isPlaying, 8);
            bool focos = fuego.GetComponentInChildren<ParticleSystem>().isPlaying &&
                fuego2.GetComponentInChildren<ParticleSystem>().isPlaying;
            bool alarma = GameObject.Find("/Emergencia/LucesAlarma/LuzAlarma_1").GetComponent<Light>().enabled;
            bool humo = RenderSettings.fog && RenderSettings.fogDensity > 0;
            float previa = Barra.value;
            Vector3 centro = fuego.GetComponent<BoxCollider>().bounds.center;
            centro.y = 0;
            Reiniciar(cc, centro + Vector3.right * .64f);
            cc.Move(Vector3.left * .54f);
            Vector3 entrando = jugador.position;
            bool danado = await Hasta(() => Barra.value < previa - 2, 2.0);
            bool quemadura = GameObject.Find("/Jugador/Main Camera/LlamasEnVista").GetComponent<ParticleSystem>().isPlaying;
            bool derrota = danado && await Hasta(() => Barra.value <= 0, 9);
            bool reinicio = false;
            bool hudFinal = derrota && GameObject.Find("/HUD/MensajeFinal") != null;
            float vidaTrasFuego = Barra.value;
            if (derrota)
            {
                GameObject jugadorAnterior = jugador.gameObject;
                InputSystem.QueueStateEvent(teclado, new KeyboardState(Key.R));
                await Esperar(.12);
                InputSystem.QueueStateEvent(teclado, new KeyboardState());
                reinicio = await Hasta(() => GameObject.Find("/Jugador") != jugadorAnterior &&
                    Barra.value == Barra.maxValue, 4);
            }
            return new
            {
                limite, focos, alarma, humo, danado, quemadura, derrota, hudFinal, reinicio, vidaTrasFuego,
                posicionAlEntrar = Posicion(entrando)
            };
        }
        finally
        {
            acciones.devices = dispositivos;
            InputSystem.RemoveDevice(teclado);
        }
    }

    static async Task Esperar(double segundos)
    {
        double limite = Time.realtimeSinceStartupAsDouble + segundos;
        while (Time.realtimeSinceStartupAsDouble < limite)
            await Task.Yield();
    }

    static async Task Sostener(Action estado, double segundos)
    {
        double limite = Time.realtimeSinceStartupAsDouble + segundos;
        while (Time.realtimeSinceStartupAsDouble < limite)
        {
            estado();
            await Esperar(.04);
        }
    }

    static async Task<bool> Hasta(Func<bool> condicion, double segundos)
    {
        double limite = Time.realtimeSinceStartupAsDouble + segundos;
        while (!condicion() && Time.realtimeSinceStartupAsDouble < limite)
            await Task.Yield();
        return condicion();
    }
}
