using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public sealed class PuntoEncuentro : MonoBehaviour
{
    [SerializeField] GestorEmergencia gestor;
    BoxCollider zona;

    void Awake() => zona = GetComponent<BoxCollider>();

    public bool Contiene(Vector3 posicion)
    {
        Vector3 p = transform.InverseTransformPoint(posicion) - zona.center;
        Vector3 limites = zona.size / 2;
        return Mathf.Abs(p.x) <= limites.x && Mathf.Abs(p.z) <= limites.z && Mathf.Abs(p.y) <= limites.y + .15f;
    }

    void OnTriggerEnter(Collider otro)
    {
        if (otro.GetComponentInParent<SaludJugador>() != null)
            gestor.RegistrarLlegada();
    }
}
