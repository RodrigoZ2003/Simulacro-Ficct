using UnityEngine;

public sealed class SenalEvacuacion : MonoBehaviour
{
    [SerializeField] Renderer placa;
    [SerializeField] GestorEmergencia gestor;
    [SerializeField] BloqueoRuta ruta;
    [SerializeField] Color verde = new Color(.12f, .83f, .42f, 1);
    [SerializeField] Color rojo = new Color(1, .08f, .06f, 1);
    [SerializeField] float intensidad = 1.55f;
    [SerializeField] float frecuencia = 1.05f;
    MaterialPropertyBlock datos;
    public int EstadoVisual { get; private set; }

    void OnEnable()
    {
        datos ??= new MaterialPropertyBlock();
        gestor.Cambio += Actualizar;
        if (ruta != null) ruta.Cambio += Actualizar;
        Actualizar();
    }

    void OnDisable()
    {
        if (gestor != null) gestor.Cambio -= Actualizar;
        if (ruta != null) ruta.Cambio -= Actualizar;
    }

    void Actualizar()
    {
        EstadoVisual = ruta != null && ruta.Bloqueada ? 2 :
            gestor.Estado == EstadoSimulacro.Normal ? 0 : 1;
        placa.GetPropertyBlock(datos);
        datos.SetColor("_ColorEmision", verde);
        datos.SetColor("_ColorBloqueo", rojo);
        datos.SetFloat("_Intensidad", intensidad);
        datos.SetFloat("_EstadoRuta", EstadoVisual);
        datos.SetFloat("_Frecuencia", frecuencia);
        placa.SetPropertyBlock(datos);
    }
}
