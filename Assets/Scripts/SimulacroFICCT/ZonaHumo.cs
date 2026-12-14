using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public sealed class ZonaHumo : MonoBehaviour
{
    [SerializeField] ParticleSystem particulas;
    readonly HashSet<SaludJugador> ocupantes = new HashSet<SaludJugador>();
    BoxCollider zona;

    void Awake()
    {
        zona = GetComponent<BoxCollider>();
        zona.enabled = false;
    }

    public void Activar()
    {
        zona.enabled = true;
        if (particulas != null) particulas.Play();
    }

    public bool Contiene(Collider jugador) =>
        zona.enabled && zona.bounds.Intersects(jugador.bounds);

    void OnTriggerEnter(Collider otro)
    {
        if (otro.TryGetComponent(out SaludJugador salud) && ocupantes.Add(salud)) salud.CambiarZona(this, true);
    }

    void OnTriggerExit(Collider otro)
    {
        if (otro.TryGetComponent(out SaludJugador salud) && ocupantes.Remove(salud)) salud.CambiarZona(this, false);
    }

    void OnDisable()
    {
        foreach (SaludJugador salud in ocupantes)
            if (salud != null) salud.CambiarZona(this, false);
        ocupantes.Clear();
    }
}
