using UnityEngine;

public sealed class LucesAlarma : MonoBehaviour
{
    [SerializeField] Light[] luces;
    [SerializeField] Light[] lucesNormales;
    [SerializeField] Renderer[] difusoresNormales;
    [SerializeField] Material difusorApagado;
    [SerializeField] float intensidadMaxima = 6;
    [SerializeField] float velocidad = .85f;
    bool activas;

    void Awake()
    {
        foreach (Light luz in luces) luz.enabled = false;
    }

    public void Activar()
    {
        if (activas) return;
        activas = true;
        if (lucesNormales != null)
            foreach (Light luz in lucesNormales) luz.enabled = false;
        if (difusoresNormales != null && difusorApagado != null)
            foreach (Renderer difusor in difusoresNormales) difusor.sharedMaterial = difusorApagado;
        foreach (Light luz in luces) luz.enabled = true;
    }

    void Update()
    {
        if (!activas) return;
        float pulso = .44f + .56f * (.5f + .5f * Mathf.Sin(Time.time * velocidad * 2 * Mathf.PI));
        foreach (Light luz in luces)
            luz.intensity = luz.color.r > .8f && luz.color.g < .4f ? intensidadMaxima * pulso : intensidadMaxima * .8f;
    }
}
