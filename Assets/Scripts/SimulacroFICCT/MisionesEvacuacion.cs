using System.Collections.Generic;
using UnityEngine;

public sealed class MisionesEvacuacion : MonoBehaviour
{
    [SerializeField] PuntoEncuentro zona;
    [SerializeField] GestorEmergencia gestor;
    [SerializeField, Min(0)] int puntosEstudiante = 10;
    [SerializeField, Min(0)] int puntosDocente = 30;
    [SerializeField, Min(0)] int puntosDirector = 60;
    [SerializeField, Min(0)] int puntosVicedecano = 80;
    [SerializeField, Min(0)] int puntosDecano = 100;
    readonly Dictionary<string, PersonaEvacuando> elegibles = new Dictionary<string, PersonaEvacuando>();
    readonly HashSet<string> salvadas = new HashSet<string>();
    readonly int[] porGrupo = new int[5];
    readonly int[] objetivoPorGrupo = new int[5];
    readonly int[] puntosPorGrupo = new int[5];

    public PuntoEncuentro Zona => zona;
    public bool AlarmaManual { get; private set; }
    public bool Orientado { get; private set; }
    public bool Llegada { get; private set; }
    public int Rescatados => salvadas.Count;
    public int ObjetivoRescate => elegibles.Count;
    public bool RescateCompleto => ObjetivoRescate > 0 && Rescatados == ObjetivoRescate;
    public int Puntuacion { get; private set; }
    public int PuntuacionMaxima { get; private set; }

    void Awake()
    {
        foreach (var persona in FindObjectsByType<PersonaEvacuando>())
        {
            if (persona.gameObject.scene != gameObject.scene || !persona.RequiereRescate ||
                !elegibles.TryAdd(persona.Identificador, persona)) continue;
            objetivoPorGrupo[(int)Grupo(persona.Rol)]++;
            PuntuacionMaxima += Valor(persona.Rol);
        }
    }

    public int RescatadosDe(GrupoRescate grupo) => porGrupo[(int)grupo];
    public int ObjetivoDe(GrupoRescate grupo) => objetivoPorGrupo[(int)grupo];
    public int PuntosDe(GrupoRescate grupo) => puntosPorGrupo[(int)grupo];

    public static GrupoRescate Grupo(RolPersona rol) => rol switch
    {
        RolPersona.Estudiante => GrupoRescate.Estudiantes,
        RolPersona.Docente => GrupoRescate.Docentes,
        RolPersona.Vicedecano => GrupoRescate.Vicedecano,
        RolPersona.Decano => GrupoRescate.Decano,
        _ => GrupoRescate.Directores
    };

    public int Valor(RolPersona rol) => Grupo(rol) switch
    {
        GrupoRescate.Estudiantes => puntosEstudiante,
        GrupoRescate.Docentes => puntosDocente,
        GrupoRescate.Directores => puntosDirector,
        GrupoRescate.Vicedecano => puntosVicedecano,
        GrupoRescate.Decano => puntosDecano,
        _ => 0
    };

    public bool RegistrarAlarma()
    {
        if (AlarmaManual) return false;
        AlarmaManual = true;
        return true;
    }

    public void RegistrarOrientacion() => Orientado = true;

    public bool RegistrarLlegada()
    {
        if (Llegada) return false;
        Llegada = true;
        return true;
    }

    public bool RegistrarRescate(PersonaEvacuando persona)
    {
        if (persona == null || !persona.RequiereRescate || !persona.SigueJugador ||
            (gestor != null && gestor.Estado != EstadoSimulacro.Emergencia) ||
            !elegibles.TryGetValue(persona.Identificador, out var inscrita) || inscrita != persona ||
            !zona.Contiene(persona.transform.position) || !salvadas.Add(persona.Identificador))
            return false;

        int grupo = (int)Grupo(persona.Rol);
        int puntos = Valor(persona.Rol);
        porGrupo[grupo]++;
        puntosPorGrupo[grupo] += puntos;
        Puntuacion += puntos;
        return true;
    }
}
