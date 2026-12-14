using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public enum EstadoSimulacro { Normal, Emergencia, Finalizado }
public enum ResultadoSimulacro { Ninguno, Exito, Fracaso }

public sealed class GestorEmergencia : MonoBehaviour
{
    [SerializeField, Min(0)] float segundosAntesDeEmpezar = 20;
    [SerializeField, Min(0)] float esperaRescates = 9;
    [SerializeField, Min(1)] float radioEsperaRescates = 14;
    [SerializeField] UnityEvent alIniciarEmergencia = new UnityEvent();
    [SerializeField] AudioSource alarma;
    [SerializeField] SaludJugador salud;
    [SerializeField] ControladorPrimeraPersona controlador;
    [SerializeField] MisionesEvacuacion misiones;
    [SerializeField] PersonaEvacuando[] personas;

    public EstadoSimulacro Estado { get; private set; }
    public ResultadoSimulacro Resultado { get; private set; }
    public float Segundos => Estado == EstadoSimulacro.Emergencia ? Time.time - inicio : transcurrido;
    public event Action<string> Mensaje;
    public event Action Cambio;
    float inicio;
    float transcurrido;
    Coroutine espera;

    void Awake() => Time.timeScale = 1;
    void Start() => Invoke(nameof(IniciarEmergencia), segundosAntesDeEmpezar);

    void Update()
    {
        if (Estado == EstadoSimulacro.Finalizado && Keyboard.current?.rKey.wasPressedThisFrame == true)
            Reiniciar();
        else if (Estado == EstadoSimulacro.Emergencia && misiones != null &&
                 !misiones.Llegada && misiones.Zona.Contiene(controlador.transform.position))
            RegistrarLlegada();
    }

    public void IniciarEmergencia()
    {
        if (Estado != EstadoSimulacro.Normal) return;
        CancelInvoke(nameof(IniciarEmergencia));
        Estado = EstadoSimulacro.Emergencia;
        inicio = Time.time;
        if (alarma != null) alarma.Play();
        alIniciarEmergencia.Invoke();
        if (personas != null)
            foreach (var persona in personas) persona.Evacuar();
        Avisar("Emergencia iniciada. Abandona el edificio.");
        Cambio?.Invoke();
    }

    public void ActivarManualmente()
    {
        if (Estado == EstadoSimulacro.Finalizado) return;
        IniciarEmergencia();
        if (misiones != null && misiones.RegistrarAlarma())
            Avisar("Misión completada · alarma manual");
    }

    public void RegistrarLlegada()
    {
        if (Estado != EstadoSimulacro.Emergencia || misiones == null || !misiones.RegistrarLlegada()) return;
        Avisar("Punto de encuentro alcanzado");
        espera = StartCoroutine(EsperarAcompanantes());
    }

    IEnumerator EsperarAcompanantes()
    {
        float hasta = Time.time + esperaRescates;
        yield return null;
        while (Time.time < hasta && HayAcompanantesCerca()) yield return null;
        espera = null;
        Terminar(ResultadoSimulacro.Exito);
    }

    bool HayAcompanantesCerca()
    {
        if (personas == null) return false;
        foreach (var persona in personas)
            if (persona.SigueJugador &&
                Vector3.Distance(persona.transform.position, misiones.Zona.transform.position) < radioEsperaRescates)
                return true;
        return false;
    }

    public void Fracasar() => Terminar(ResultadoSimulacro.Fracaso);

    void Terminar(ResultadoSimulacro resultado)
    {
        if (Estado == EstadoSimulacro.Finalizado) return;
        transcurrido = Segundos;
        Resultado = resultado;
        Estado = EstadoSimulacro.Finalizado;
        CancelInvoke(nameof(IniciarEmergencia));
        if (espera != null) StopCoroutine(espera);
        if (alarma != null) alarma.Stop();
        if (salud != null) salud.DetenerDano();
        if (controlador != null) controlador.enabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 0;
        Cambio?.Invoke();
    }

    public void Avisar(string texto) => Mensaje?.Invoke(texto);

    public void Reiniciar()
    {
        Time.timeScale = 1;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
