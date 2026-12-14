using UnityEngine;

public sealed class PulsadorAlarma : MonoBehaviour, IInteractuable
{
    [SerializeField] GestorEmergencia gestor;
    [SerializeField] MisionesEvacuacion misiones;
    public string MensajeInteraccion => misiones.AlarmaManual ? null : "Activar alarma";
    public void Interactuar(InteraccionJugador usuario) => gestor.ActivarManualmente();
}
