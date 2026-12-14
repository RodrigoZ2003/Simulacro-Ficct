using UnityEngine;

public sealed class ExtintorRecogible : MonoBehaviour, IInteractuable
{
    public string MensajeInteraccion => "Recoger extintor";

    public void Interactuar(InteraccionJugador usuario)
    {
        if (usuario != null && usuario.Extintor.Recoger()) gameObject.SetActive(false);
    }
}
