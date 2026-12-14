using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(BoxCollider))]
public sealed class Fuego : MonoBehaviour
{
    public enum EstadoFuego { Inactivo, Activo, Extinguido }
    public enum TamanoFuego { Pequeno, Grande }

    [SerializeField] ParticleSystem llamas;
    [SerializeField] ParticleSystem humo;
    [SerializeField] Light luz;
    [SerializeField] AudioSource sonido;
    [SerializeField] GestorEmergencia gestor;
    [SerializeField] TamanoFuego tamano;
    [SerializeField] float intensidadLuz = 3;
    [SerializeField] float velocidadParpadeo = 8;
    [SerializeField, Min(.1f)] float resistencia = 2.3f;
    [SerializeField, Range(.3f, 2)] float intensidadInicial = 1;

    BoxCollider zona;
    SaludJugador jugadorDentro;
    Collider capsulaJugador;
    Vector3 tamanoZona;
    float emisionLlamas;
    float emisionHumo;
    float intensidad;
    float objetivo;
    float velocidadCrecimiento;
    float respuesta;
    public EstadoFuego Estado { get; private set; }
    public TamanoFuego Tamano => tamano;
    public float Intensidad => intensidad;

    void Awake()
    {
        zona = GetComponent<BoxCollider>();
        tamanoZona = zona.size;
        emisionLlamas = llamas.emission.rateOverTimeMultiplier;
        emisionHumo = humo.emission.rateOverTimeMultiplier;
        respuesta = resistencia;
        luz.enabled = false;
        if (TryGetComponent(out NavMeshObstacle obstaculo)) obstaculo.enabled = false;
    }

    public void Encender()
    {
        if (Estado != EstadoFuego.Inactivo) return;
        Estado = EstadoFuego.Activo;
        intensidad = objetivo = intensidadInicial;
        llamas.Play();
        humo.Play();
        luz.enabled = true;
        if (sonido != null && sonido.clip != null) sonido.Play();
    }

    public void Crecer(float nuevaIntensidad, float segundos, bool grande)
    {
        if (Estado != EstadoFuego.Activo) return;
        if (grande) tamano = TamanoFuego.Grande;
        objetivo = Mathf.Max(intensidad, nuevaIntensidad);
        velocidadCrecimiento = (objetivo - intensidad) / Mathf.Max(.05f, segundos);
    }

    public bool AplicarAgente(float cantidad)
    {
        if (Estado != EstadoFuego.Activo || tamano == TamanoFuego.Grande || cantidad <= 0) return false;
        respuesta = Mathf.Max(0, respuesta - cantidad);
        objetivo = intensidad = Mathf.Min(intensidad, Mathf.Max(.10f, respuesta / resistencia * intensidadInicial));
        if (respuesta > 0) return true;
        Estado = EstadoFuego.Extinguido;
        intensidad = 0;
        llamas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        humo.Stop();
        luz.enabled = false;
        if (sonido != null) sonido.Stop();
        gestor?.Avisar("Incendio pequeño apagado");
        return true;
    }

    void Update()
    {
        if (Estado != EstadoFuego.Activo) return;
        intensidad = Mathf.MoveTowards(intensidad, objetivo, velocidadCrecimiento * Time.deltaTime);
        var llama = llamas.emission;
        llama.rateOverTimeMultiplier = emisionLlamas * intensidad;
        var humoEmission = humo.emission;
        humoEmission.rateOverTimeMultiplier = emisionHumo * intensidad;
        float ruido = Mathf.PerlinNoise(Time.time * velocidadParpadeo, 0);
        luz.intensity = intensidadLuz * intensidad * (.68f + .32f * ruido);
        Vector3 nuevaZona = tamanoZona * Mathf.Max(.53f, intensidad);
        if ((zona.size - nuevaZona).sqrMagnitude > .012f) zona.size = nuevaZona;
        if (jugadorDentro != null && capsulaJugador != null && zona.bounds.Intersects(capsulaJugador.bounds))
            jugadorDentro.Prender();
    }

    void OnTriggerEnter(Collider otro)
    {
        if (!otro.TryGetComponent(out SaludJugador salud)) return;
        jugadorDentro = salud;
        capsulaJugador = otro;
    }

    void OnTriggerExit(Collider otro)
    {
        if (capsulaJugador != otro) return;
        jugadorDentro = null;
        capsulaJugador = null;
    }
}
