using System;
using System.Collections;
using UnityEngine;

public sealed class BloqueoRuta : MonoBehaviour
{
    [SerializeField] GameObject escombros;
    [SerializeField] GestorEmergencia gestor;
    [SerializeField, Min(0)] float demora = 25;
    public bool Bloqueada => escombros.activeSelf;
    public event Action Cambio;
    bool programado;

    public void Programar()
    {
        if (programado) return;
        programado = true;
        StartCoroutine(ActivarTrasDemora());
    }

    IEnumerator ActivarTrasDemora()
    {
        yield return new WaitForSeconds(demora);
        if (gestor.Estado == EstadoSimulacro.Emergencia) Activar();
    }

    public void Activar()
    {
        if (Bloqueada) return;
        escombros.SetActive(true);
        Cambio?.Invoke();
        gestor.Avisar("Ruta A bloqueada · evacúa por la escalera B");
    }
}
