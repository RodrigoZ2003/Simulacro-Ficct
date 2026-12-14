using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class HudSimulacro : MonoBehaviour
{
    [SerializeField] GestorEmergencia gestor;
    [SerializeField] MisionesEvacuacion misiones;
    [SerializeField] SaludJugador salud;
    [SerializeField] ExtintorJugador extintor;
    [SerializeField] InteraccionJugador interaccion;
    [SerializeField] TMP_Text estado;
    [SerializeField] TMP_Text vida;
    [SerializeField] TMP_Text objetivos;
    [SerializeField] TMP_Text puntuacion;
    [SerializeField] TMP_Text equipo;
    [SerializeField] TMP_Text contexto;
    [SerializeField] TMP_Text notificacion;
    [SerializeField] GameObject introduccion;
    [SerializeField] GameObject barraOriginal;
    [SerializeField] GameObject partida;
    [SerializeField] GameObject resultados;
    [SerializeField] TMP_Text tituloResultado;
    [SerializeField] TMP_Text detalleResultado;
    [SerializeField] Button reiniciar;
    [SerializeField, Min(0)] float segundosIntroduccion = 9;
    [SerializeField, Min(.1f)] float duracionAviso = 4.4f;
    float ocultarAviso;
    float ocultarIntroduccion;
    int firma = -1;

    void Start()
    {
        resultados.SetActive(false);
        partida.SetActive(true);
        if (barraOriginal != null) barraOriginal.SetActive(true);
        ocultarIntroduccion = Time.unscaledTime + segundosIntroduccion;
        gestor.Mensaje += Avisar;
        gestor.Cambio += CambioEstado;
        reiniciar.onClick.AddListener(gestor.Reiniciar);
    }

    void OnDestroy()
    {
        gestor.Mensaje -= Avisar;
        gestor.Cambio -= CambioEstado;
        reiniciar.onClick.RemoveListener(gestor.Reiniciar);
    }

    void Update()
    {
        if (gestor.Estado == EstadoSimulacro.Finalizado) return;
        estado.text = (gestor.Estado == EstadoSimulacro.Normal ? "ACTIVIDAD NORMAL" : "EVACUACIÓN") +
            "    " + Tiempo(gestor.Segundos);
        vida.text = $"{Mathf.CeilToInt(salud.Vida)} / {Mathf.RoundToInt(salud.VidaMaxima)}";
        equipo.text = extintor.Equipado ? $"EXTINTOR   {extintor.Carga * 100:0}%" : "EXTINTOR   —";
        contexto.text = interaccion.Contexto ?? "";
        int actual = misiones.Rescatados * 8 + (misiones.AlarmaManual ? 1 : 0) +
            (misiones.Orientado ? 2 : 0) + (misiones.Llegada ? 4 : 0);
        if (firma != actual)
        {
            firma = actual;
            if (puntuacion != null) puntuacion.text = $"PUNTUACIÓN   {misiones.Puntuacion} PTS";
            objetivos.text = $"RESCATES   {misiones.Rescatados}/{misiones.ObjetivoRescate}\n" +
                $"Estudiantes {Cuenta(GrupoRescate.Estudiantes)}  ·  Docentes {Cuenta(GrupoRescate.Docentes)}\n" +
                $"Directores {Cuenta(GrupoRescate.Directores)}  ·  Vicedecano {Cuenta(GrupoRescate.Vicedecano)}\n" +
                $"Decano {Cuenta(GrupoRescate.Decano)}\n\n" +
                $"{Marca(misiones.AlarmaManual)} Activar alarma manual\n" +
                $"{Marca(misiones.Orientado)} Orientar estudiante\n" +
                $"{Marca(misiones.Llegada)} Llegar al punto de encuentro";
        }
        float restante = ocultarAviso - Time.unscaledTime;
        notificacion.alpha = Mathf.Clamp01(restante * 2.6f);
        if (restante <= 0 && notificacion.text.Length > 0) notificacion.text = "";
        introduccion.SetActive(Time.unscaledTime < ocultarIntroduccion && gestor.Estado == EstadoSimulacro.Normal);
    }

    void Avisar(string texto)
    {
        notificacion.text = texto;
        notificacion.alpha = 1;
        ocultarAviso = Time.unscaledTime + duracionAviso;
    }

    void CambioEstado()
    {
        if (gestor.Estado != EstadoSimulacro.Finalizado) return;
        partida.SetActive(false);
        if (barraOriginal != null) barraOriginal.SetActive(false);
        resultados.SetActive(true);
        bool exito = gestor.Resultado == ResultadoSimulacro.Exito;
        tituloResultado.text = exito ? "EVACUACIÓN EXITOSA" : "EVACUACIÓN FALLIDA";
        tituloResultado.color = exito ? new Color(.46f, .87f, .69f) : new Color(1, .51f, .47f);
        int completas = (misiones.AlarmaManual ? 1 : 0) + (misiones.RescateCompleto ? 1 : 0) +
            (misiones.Orientado ? 1 : 0) + (misiones.Llegada ? 1 : 0);
        int porcentajeVida = Mathf.CeilToInt(salud.Vida * 100 / Mathf.Max(1, salud.VidaMaxima));
        detalleResultado.text = $"TIEMPO   {Tiempo(gestor.Segundos)}      VIDA   {porcentajeVida}%\n" +
            $"PUNTUACIÓN TOTAL   {misiones.Puntuacion} / {misiones.PuntuacionMaxima} PTS\n" +
            $"PERSONAS A SALVO   {misiones.Rescatados}/{misiones.ObjetivoRescate}\n\n" +
            Fila("Estudiantes", GrupoRescate.Estudiantes) + "\n" +
            Fila("Docentes", GrupoRescate.Docentes) + "\n" +
            Fila("Directores", GrupoRescate.Directores) + "\n" +
            FilaAutoridad("Vicedecano", GrupoRescate.Vicedecano) + "\n" +
            FilaAutoridad("Decano", GrupoRescate.Decano) + "\n\n" +
            $"MISIONES   {completas}/4\n" +
            $"{Marca(misiones.AlarmaManual)} Alarma manual     {Marca(misiones.RescateCompleto)} Rescates completos\n" +
            $"{Marca(misiones.Orientado)} Alex orientado     {Marca(misiones.Llegada)} Punto de encuentro";
    }

    string Cuenta(GrupoRescate grupo) => $"{misiones.RescatadosDe(grupo)}/{misiones.ObjetivoDe(grupo)}";
    string Fila(string titulo, GrupoRescate grupo) =>
        $"{titulo}   {Cuenta(grupo)}   ·   {misiones.PuntosDe(grupo)} pts";
    string FilaAutoridad(string titulo, GrupoRescate grupo)
    {
        string estadoRescate = misiones.RescatadosDe(grupo) > 0 ? "Rescatado" : "Pendiente";
        return $"{titulo}   {estadoRescate}   ·   {misiones.PuntosDe(grupo)} pts";
    }

    static string Marca(bool completa) => completa ? "[OK]" : "[  ]";
    static string Tiempo(float segundos)
    {
        int total = Mathf.FloorToInt(segundos);
        return $"{total / 60:00}:{total % 60:00}";
    }
}
