using UnityEngine;
using UnityEngine.InputSystem;

// Mueve al jugador en primera persona con CharacterController e Input Actions.
[RequireComponent(typeof(CharacterController))]
public class ControladorPrimeraPersona : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] Transform camara;
    [SerializeField] InputActionReference accionMover;
    [SerializeField] InputActionReference accionMirar;
    [SerializeField] InputActionReference accionCorrer;

    [Header("Velocidades (m/s)")]
    [SerializeField] float velocidadCaminar = 3.2f;
    [SerializeField] float velocidadCorrer = 5.4f;
    [SerializeField] float gravedad = -20f;

    [Header("Mirada")]
    [SerializeField] float sensibilidad = 0.12f;
    [SerializeField] float limiteVertical = 85f;
    [Header("Agachado")]
    [SerializeField, Min(.65f)] float alturaAgachado = 1.06f;
    [SerializeField, Min(.1f)] float velocidadAgachado = 1.7f;
    [SerializeField] LayerMask techo = Physics.DefaultRaycastLayers;

    public bool EstaAgachado { get; private set; }

    CharacterController controlador;
    float velocidadVertical;
    float giroVertical;
    float alturaNormal;
    Vector3 centroNormal;
    Vector3 camaraNormal;

    void Awake()
    {
        controlador = GetComponent<CharacterController>();
        alturaNormal = controlador.height;
        centroNormal = controlador.center;
        camaraNormal = camara.localPosition;
    }

    void OnEnable()
    {
        accionMover?.action?.Enable();
        accionMirar?.action?.Enable();
        accionCorrer?.action?.Enable();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void OnDisable()
    {
        accionMover?.action?.Disable();
        accionMirar?.action?.Disable();
        accionCorrer?.action?.Disable();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Update()
    {
        Mirar();
        Agacharse();
        Mover();
    }

    void Mirar()
    {
        Vector2 raton = (Mouse.current != null ? Mouse.current.delta.ReadValue() :
            accionMirar?.action?.ReadValue<Vector2>() ?? Vector2.zero) * sensibilidad;

        // El cuerpo gira a los lados y solo la cámara mira arriba y abajo.
        transform.Rotate(0f, raton.x, 0f);
        giroVertical = Mathf.Clamp(giroVertical - raton.y, -limiteVertical, limiteVertical);
        camara.localRotation = Quaternion.Euler(giroVertical, 0f, 0f);
    }

    void Mover()
    {
        Keyboard teclado = Keyboard.current;
        Vector2 entrada = accionMover?.action?.ReadValue<Vector2>() ?? Vector2.zero;
        if (teclado != null)
        {
            Vector2 teclas = new Vector2(
                (teclado.dKey.isPressed ? 1 : 0) - (teclado.aKey.isPressed ? 1 : 0),
                (teclado.wKey.isPressed ? 1 : 0) - (teclado.sKey.isPressed ? 1 : 0));
            if (teclas != Vector2.zero) entrada = teclas;
        }
        entrada = Vector2.ClampMagnitude(entrada, 1);
        bool corre = accionCorrer?.action?.IsPressed() == true ||
            (teclado != null && (teclado.leftShiftKey.isPressed || teclado.rightShiftKey.isPressed));
        float velocidad = EstaAgachado ? velocidadAgachado : corre ? velocidadCorrer : velocidadCaminar;

        // Convierte la tecla pulsada en una dirección según hacia dónde mira el jugador.
        Vector3 direccion = transform.right * entrada.x + transform.forward * entrada.y;
        Vector3 movimiento = direccion * velocidad;

        // La gravedad acumula velocidad hacia abajo mientras el jugador no toca el suelo.
        if (controlador.isGrounded && velocidadVertical < 0f)
        {
            velocidadVertical = -2f;
        }
        velocidadVertical += gravedad * Time.deltaTime;
        movimiento.y = velocidadVertical;

        controlador.Move(movimiento * Time.deltaTime);
    }

    void Agacharse()
    {
        Keyboard teclado = Keyboard.current;
        bool pulsado = teclado != null && (teclado.leftCtrlKey.isPressed || teclado.rightCtrlKey.isPressed);
        CambiarPostura(pulsado);
        Vector3 destino = camaraNormal - Vector3.up * (EstaAgachado ? alturaNormal - alturaAgachado : 0);
        camara.localPosition = Vector3.MoveTowards(camara.localPosition, destino, 4.6f * Time.deltaTime);
    }

    public bool CambiarPostura(bool agachado)
    {
        if (agachado == EstaAgachado) return true;
        if (!agachado && !TieneEspacioParaLevantarse()) return false;
        float diferencia = agachado ? alturaNormal - alturaAgachado : 0;
        controlador.height = alturaNormal - diferencia;
        controlador.center = centroNormal - Vector3.up * (diferencia / 2);
        EstaAgachado = agachado;
        return true;
    }

    bool TieneEspacioParaLevantarse()
    {
        Vector3 centro = transform.TransformPoint(controlador.center);
        float radio = Mathf.Max(.05f, controlador.radius - controlador.skinWidth);
        Vector3 cabezal = centro + transform.up * (controlador.height / 2 - radio);
        Vector3 cabezalNormal = cabezal + transform.up * (alturaNormal - alturaAgachado);
        foreach (Collider obstaculo in Physics.OverlapCapsule(cabezal, cabezalNormal, radio,
                     techo, QueryTriggerInteraction.Ignore))
            if (obstaculo != controlador && !obstaculo.transform.IsChildOf(transform)) return false;
        return true;
    }

    // CharacterController impide mover al jugador directamente: se apaga, se mueve y se enciende.
    public void Teletransportar(Vector3 posicion)
    {
        controlador.enabled = false;
        transform.position = posicion;
        controlador.enabled = true;
        velocidadVertical = 0f;
    }
}
