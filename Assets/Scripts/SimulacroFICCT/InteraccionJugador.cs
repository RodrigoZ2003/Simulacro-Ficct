using UnityEngine;
using UnityEngine.InputSystem;

public interface IInteractuable
{
    string MensajeInteraccion { get; }
    void Interactuar(InteraccionJugador usuario);
}

public sealed class InteraccionJugador : MonoBehaviour
{
    [SerializeField] GestorEmergencia gestor;
    [SerializeField] Camera camara;
    [SerializeField] ExtintorJugador extintor;
    [SerializeField, Min(.5f)] float alcance = 3.1f;
    [SerializeField] LayerMask capas = Physics.DefaultRaycastLayers;
    public string Contexto { get; private set; }
    public ExtintorJugador Extintor => extintor;

    void Update()
    {
        Contexto = null;
        if (gestor.Estado == EstadoSimulacro.Finalizado) return;
        if (!Physics.Raycast(camara.transform.position, camara.transform.forward, out RaycastHit hit,
                alcance, capas, QueryTriggerInteraction.Collide)) return;
        IInteractuable objeto = hit.collider.GetComponentInParent<IInteractuable>();
        if (objeto == null || string.IsNullOrEmpty(objeto.MensajeInteraccion)) return;
        Contexto = "[E] " + objeto.MensajeInteraccion;
        if (Keyboard.current?.eKey.wasPressedThisFrame == true) objeto.Interactuar(this);
    }
}
