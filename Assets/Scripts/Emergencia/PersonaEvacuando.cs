using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public sealed class PersonaEvacuando : MonoBehaviour, IInteractuable
{
    public enum Actividad { ActividadNormal, Evacuando, Desorientado, SiguiendoJugador, Evacuado }

    [SerializeField] Transform puntoEncuentro;
    [SerializeField] Transform cuerpo;
    [SerializeField] Transform piernaIzquierda;
    [SerializeField] Transform piernaDerecha;
    [SerializeField] GameObject identificacion;
    [SerializeField] Transform jugador;
    [SerializeField] MisionesEvacuacion misiones;
    [SerializeField] GestorEmergencia gestor;
    [SerializeField] Vector3[] recorrido;
    [SerializeField] Vector3 desplazamientoEncuentro;
    [SerializeField] string nombreEstudiante;
    [SerializeField] string identificador;
    [SerializeField] RolPersona rol;
    [SerializeField] bool rescatable;
    [SerializeField] bool desorientado;
    [SerializeField] bool sentadoAntesAlarma;
    [SerializeField] Vector3 desplazamientoSentado;
    [SerializeField] Transform silla;
    [SerializeField] PersonaEvacuando interlocutor;
    [SerializeField, Min(.4f)] float distanciaSeguimiento = 1.28f;
    [SerializeField, Min(.1f)] float intervaloSeguimiento = .44f;
    [SerializeField, Min(.5f)] float velocidadSeguimiento = 3.55f;
    [SerializeField] float velocidadNormal = 1.32f;
    [SerializeField] float velocidadEmergencia = 2.6f;
    [SerializeField] float pausaInicial;
    [SerializeField] float pausaEnDestino = 1.9f;
    [SerializeField] float alturaRebote = .04f;
    [SerializeField] float pasosPorSegundo = 2.75f;

    public Actividad Estado { get; private set; }
    public string Identificador => string.IsNullOrWhiteSpace(identificador) ? name : identificador;
    public RolPersona Rol => rol;
    public string Nombre => nombreEstudiante;
    public bool RequiereRescate => rescatable;
    public bool NecesitaAyuda => Estado == Actividad.Desorientado;
    public bool FueRescatado { get; private set; }
    public int ValorPuntos => misiones != null ? misiones.Valor(rol) : 0;
    public bool Sentado { get; private set; }
    public bool SigueJugador => Estado == Actividad.SiguiendoJugador;
    public string MensajeInteraccion =>
        gestor != null && gestor.Estado == EstadoSimulacro.Emergencia && Estado == Actividad.Desorientado
            ? !rescatable ? "Orientar a " + nombreEstudiante :
                (rol == RolPersona.Estudiante ? "Ayudar a " : "Rescatar a ") + nombreEstudiante
            : null;

    NavMeshAgent agente;
    CapsuleCollider cuerpoInteraccion;
    Vector3 centroOriginal;
    float alturaOriginal;
    Vector3 posicionCuerpo;
    float siguiente;
    int indice;
    bool enPausa;
    Transform postura, manoIzquierda, manoDerecha, brazoGesto, manoGesto;
    Vector3 centroBrazo, centroMano;
    Transform[] extremidades;
    Quaternion reposoGesto;
    Vector3 centroManoIzquierda, centroManoDerecha;
    float fase;
    public bool Conversando { get; private set; }

    void Awake()
    {
        agente = GetComponent<NavMeshAgent>();
        if (cuerpo != null) posicionCuerpo = cuerpo.localPosition;
        fase = transform.position.x * 2.7f + transform.position.z;
        if (silla != null)
        {
            postura = cuerpo.Find("Postura sentada");
            manoIzquierda = postura.Find("Mano izquierda");
            manoDerecha = postura.Find("Mano derecha");
            centroManoIzquierda = manoIzquierda.localPosition;
            centroManoDerecha = manoDerecha.localPosition;
            var partes = new System.Collections.Generic.List<Transform>();
            foreach (Transform parte in cuerpo)
                if (parte.name == "Brazo" || parte.name == "Mano" || parte == piernaIzquierda ||
                    parte == piernaDerecha || (parte.name == "Mochila" && parte.gameObject.activeSelf))
                    partes.Add(parte);
            extremidades = partes.ToArray();
        }
        if (interlocutor != null || rol == RolPersona.Docente)
        {
            brazoGesto = cuerpo.Find("Brazo");
            manoGesto = cuerpo.Find("Mano");
            centroBrazo = brazoGesto.localPosition;
            centroMano = manoGesto.localPosition;
            reposoGesto = brazoGesto.localRotation;
        }
        if (TryGetComponent(out cuerpoInteraccion))
        {
            centroOriginal = cuerpoInteraccion.center;
            alturaOriginal = cuerpoInteraccion.height;
        }
    }

    void Start()
    {
        if (identificacion != null) identificacion.SetActive(false);
        if (!agente.isOnNavMesh &&
            NavMesh.SamplePosition(transform.position, out var hit, 1.15f, agente.areaMask))
            agente.Warp(hit.position);
        agente.speed = velocidadNormal;
        agente.autoRepath = true;
        if (agente.isOnNavMesh) agente.isStopped = true;
        siguiente = Time.time + pausaInicial;
        enPausa = true;
        if (sentadoAntesAlarma) CambiarPose(true);
    }

    public void Evacuar()
    {
        if (Estado != Actividad.ActividadNormal) return;
        Conversando = false;
        if (brazoGesto != null) Gesticular(0);
        if (rescatable || desorientado)
        {
            Estado = Actividad.Desorientado;
            if (identificacion != null) identificacion.SetActive(true);
            if (agente.isOnNavMesh)
            {
                agente.ResetPath();
                agente.isStopped = true;
            }
        }
        else IrAEncuentro();
    }

    public void Interactuar(InteraccionJugador usuario)
    {
        if (MensajeInteraccion == null) return;
        if (identificacion != null) identificacion.SetActive(false);
        if (rescatable)
        {
            CambiarPose(false);
            Estado = Actividad.SiguiendoJugador;
            agente.speed = Mathf.Max(velocidadEmergencia, velocidadSeguimiento);
            agente.stoppingDistance = distanciaSeguimiento;
            siguiente = 0;
            gestor.Avisar(nombreEstudiante + " te sigue. Llévalo al punto de encuentro.");
        }
        else
        {
            misiones.RegistrarOrientacion();
            IrAEncuentro();
            gestor.Avisar("Estudiante orientado · ya está evacuando");
        }
    }

    void IrAEncuentro()
    {
        CambiarPose(false);
        Estado = Actividad.Evacuando;
        agente.speed = velocidadEmergencia;
        agente.stoppingDistance = .34f;
        siguiente = 0;
    }

    void Update()
    {
        if (!agente.isOnNavMesh || (gestor != null && gestor.Estado == EstadoSimulacro.Finalizado)) return;
        if (Estado == Actividad.ActividadNormal) ActividadDiaria();
        if (Estado == Actividad.Evacuando || Estado == Actividad.SiguiendoJugador)
        {
            bool enZona = misiones != null && misiones.Zona.Contiene(transform.position);
            if (enZona)
            {
                bool rescate = SigueJugador && misiones.RegistrarRescate(this);
                Estado = Actividad.Evacuado;
                FueRescatado = rescate;
                if (rescate)
                {
                    gestor.Avisar($"{nombreEstudiante} · +{ValorPuntos} pts");
                }
                agente.stoppingDistance = .23f;
                Destino(puntoEncuentro.position + desplazamientoEncuentro);
            }
            else if (Time.time >= siguiente)
            {
                siguiente = Time.time + (SigueJugador ? intervaloSeguimiento : 1.4f);
                if (SigueJugador)
                {
                    bool enEncuentro = misiones.Zona.Contiene(jugador.position);
                    agente.stoppingDistance = enEncuentro ? .23f : distanciaSeguimiento;
                    Destino(enEncuentro ? puntoEncuentro.position + desplazamientoEncuentro : jugador.position);
                }
                else Destino(puntoEncuentro.position + desplazamientoEncuentro);
            }
        }
        if (Estado == Actividad.Evacuado && !agente.pathPending && agente.remainingDistance <= .44f)
            agente.isStopped = true;
        Animar();
    }

    void ActividadDiaria()
    {
        if (recorrido == null || recorrido.Length == 0 ||
            (rescatable && rol == RolPersona.Estudiante)) return;
        if (interlocutor != null && indice > 0 && enPausa)
        {
            Vector3 direccion = interlocutor.transform.position - transform.position;
            direccion.y = 0;
            Conversando = direccion.sqrMagnitude < 2.56f && direccion.sqrMagnitude > .04f &&
                interlocutor.enPausa && interlocutor.indice > 0;
            if (Conversando)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direccion),
                    270 * Time.deltaTime);
            return;
        }
        if (enPausa)
        {
            if (Time.time < siguiente) return;
            CambiarPose(false);
            enPausa = false;
            Destino(recorrido[indice++ % recorrido.Length]);
        }
        else if (!agente.pathPending && (!agente.hasPath || agente.remainingDistance < .38f))
        {
            enPausa = true;
            agente.isStopped = true;
            if (silla != null && indice == recorrido.Length && interlocutor == null &&
                Vector3.Distance(transform.position, recorrido[indice - 1]) < .48f)
            {
                transform.rotation = silla.rotation;
                CambiarPose(true);
                indice = 0;
            }
            if (rol == RolPersona.Docente) transform.rotation = Quaternion.Euler(0, 90, 0);
            siguiente = Time.time + pausaEnDestino;
        }
    }

    void Destino(Vector3 objetivo)
    {
        if (!agente.isOnNavMesh ||
            !NavMesh.SamplePosition(objetivo, out var hit, 1.25f, agente.areaMask)) return;
        if (SigueJugador && agente.hasPath && !agente.isPathStale &&
            agente.pathStatus == NavMeshPathStatus.PathComplete &&
            (agente.destination - hit.position).sqrMagnitude < .16f) return;
        agente.isStopped = false;
        agente.SetDestination(hit.position);
    }

    void CambiarPose(bool sentado)
    {
        if (Sentado == sentado) return;
        Sentado = sentado;
        if (silla != null)
        {
            if (sentado)
            {
                var cadera = silla.position + Vector3.up * (.574f - .78f * cuerpo.localScale.y);
                desplazamientoSentado = transform.InverseTransformPoint(cadera) - posicionCuerpo;
            }
            postura.gameObject.SetActive(sentado);
            foreach (var parte in extremidades) parte.gameObject.SetActive(!sentado);
        }
        if (cuerpo != null) cuerpo.localPosition = posicionCuerpo + (sentado ? desplazamientoSentado : Vector3.zero);
        Quaternion piernas = sentado ? Quaternion.Euler(-75, 0, 0) : Quaternion.identity;
        if (piernaIzquierda != null) piernaIzquierda.localRotation = piernas;
        if (piernaDerecha != null) piernaDerecha.localRotation = piernas;
        if (cuerpoInteraccion != null)
        {
            cuerpoInteraccion.height = sentado ? 1.21f : alturaOriginal;
            cuerpoInteraccion.center = sentado
                ? centroOriginal + Vector3.Scale(desplazamientoSentado, new Vector3(1, .70f, 1))
                : centroOriginal;
        }
    }

    void Gesticular(float angulo)
    {
        Vector3 hombro = centroBrazo + Vector3.up * .19f;
        var giro = Quaternion.Euler(-angulo, 0, 0);
        brazoGesto.localRotation = giro * reposoGesto;
        brazoGesto.localPosition = hombro + giro * (centroBrazo - hombro);
        manoGesto.localPosition = hombro + giro * (centroMano - hombro);
    }

    void Animar()
    {
        if (cuerpo == null) return;
        if (identificacion != null && identificacion.activeSelf && jugador != null)
        {
            Vector3 hacia = Vector3.ProjectOnPlane(identificacion.transform.position - jugador.position, Vector3.up);
            if (hacia.sqrMagnitude > .01f) identificacion.transform.rotation = Quaternion.LookRotation(hacia);
        }
        if (Sentado)
        {
            if (postura != null && Estado == Actividad.ActividadNormal)
            {
                float ritmo = Time.time * 6 + fase;
                manoIzquierda.localPosition = centroManoIzquierda + Vector3.up * (.009f * Mathf.Sin(ritmo));
                manoDerecha.localPosition = centroManoDerecha + Vector3.forward * (.019f * Mathf.Cos(ritmo * .79f));
            }
            return;
        }
        if (brazoGesto != null && Estado == Actividad.ActividadNormal)
        {
            bool explica = enPausa && (Conversando || rol == RolPersona.Docente);
            float angulo = explica ? 35 + 26 * Mathf.Sin(Time.time * 2.6f + fase) : 0;
            Gesticular(angulo);
        }
        float rapidez = Mathf.Clamp01(agente.velocity.magnitude / 1.7f);
        float paso = Time.time * pasosPorSegundo * Mathf.PI * 2;
        cuerpo.localPosition = posicionCuerpo + Vector3.up * (alturaRebote * rapidez * Mathf.Abs(Mathf.Sin(paso)));
        if (piernaIzquierda != null) piernaIzquierda.localRotation = Quaternion.Euler(22 * Mathf.Sin(paso) * rapidez, 0, 0);
        if (piernaDerecha != null) piernaDerecha.localRotation = Quaternion.Euler(-22 * Mathf.Sin(paso) * rapidez, 0, 0);
    }
}
