using UnityEngine;
using UnityEngine.InputSystem;

public sealed class ExtintorJugador : MonoBehaviour
{
    [SerializeField] GestorEmergencia gestor;
    [SerializeField] Camera camara;
    [SerializeField] GameObject modelo;
    [SerializeField] ParticleSystem espuma;
    [SerializeField] AudioSource sonido;
    [SerializeField, Min(.5f)] float alcance = 6.5f;
    [SerializeField, Min(1)] float segundosCarga = 13;
    [SerializeField, Min(.1f)] float potencia = 1.5f;
    float carga;
    float siguienteAviso;
    bool equipado;
    public bool Equipado => equipado;
    public float Carga => equipado ? Mathf.Clamp01(carga / segundosCarga) : 0;

    void Awake() => modelo.SetActive(false);

    public bool Recoger()
    {
        if (equipado && carga > segundosCarga * .90f) return false;
        equipado = true;
        carga = segundosCarga;
        modelo.SetActive(true);
        gestor.Avisar("Extintor recogido · mantén clic izquierdo");
        return true;
    }

    void Update() => Usar(Mouse.current?.leftButton.isPressed == true, Time.deltaTime);

    public bool Usar(bool pulsado, float segundos)
    {
        bool activo = pulsado && equipado && carga > 0 && gestor.Estado != EstadoSimulacro.Finalizado;
        if (!activo)
        {
            if (espuma.isEmitting) espuma.Stop();
            if (sonido != null && sonido.isPlaying) sonido.Stop();
            return false;
        }
        if (!espuma.isEmitting) espuma.Play();
        if (sonido != null && sonido.clip != null && !sonido.isPlaying) sonido.Play();
        carga = Mathf.Max(0, carga - segundos);
        if (!Physics.Raycast(camara.transform.position, camara.transform.forward, out RaycastHit hit, alcance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide)) return false;
        Fuego fuego = hit.collider.GetComponentInParent<Fuego>();
        if (fuego == null || fuego.Estado != Fuego.EstadoFuego.Activo) return false;
        if (fuego.Tamano == Fuego.TamanoFuego.Grande)
        {
            if (Time.time >= siguienteAviso)
            {
                siguienteAviso = Time.time + 3;
                gestor.Avisar("Fuego demasiado grande. Aléjate y evacúa.");
            }
            return false;
        }
        return fuego.AplicarAgente(Mathf.Max(0, segundos) * potencia);
    }
}
