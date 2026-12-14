using System;
using System.Collections;
using UnityEngine;

public sealed class PropagacionEmergencia : MonoBehaviour
{
    [Serializable]
    public class Etapa
    {
        [Min(0)] public float segundo;
        public Fuego fuego;
        public ZonaHumo humo;
        [Min(0)] public float intensidad;
        [Min(0)] public float duracionCrecimiento;
        public bool convertirEnGrande;
        public string aviso;
    }

    [SerializeField] GestorEmergencia gestor;
    [SerializeField] Etapa[] etapas;
    bool iniciado;

    public void Activar()
    {
        if (iniciado) return;
        iniciado = true;
        foreach (Etapa etapa in etapas) StartCoroutine(Ejecutar(etapa));
    }

    IEnumerator Ejecutar(Etapa etapa)
    {
        yield return new WaitForSeconds(etapa.segundo);
        if (gestor.Estado != EstadoSimulacro.Emergencia) yield break;
        if (etapa.fuego != null)
        {
            etapa.fuego.Encender();
            if (etapa.intensidad > 0)
                etapa.fuego.Crecer(etapa.intensidad, etapa.duracionCrecimiento, etapa.convertirEnGrande);
        }
        if (etapa.humo != null) etapa.humo.Activar();
        if (!string.IsNullOrWhiteSpace(etapa.aviso)) gestor.Avisar(etapa.aviso);
    }
}
