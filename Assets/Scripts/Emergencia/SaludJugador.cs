using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class SaludJugador : MonoBehaviour
{
    [SerializeField] float vidaMaxima = 100;
    [SerializeField] float danoPorSegundo = 20;
    [SerializeField] float segundosEnLlamas = 2;
    [SerializeField] float humoDePie = 8;
    [SerializeField] float humoAgachado = 2;
    [SerializeField] ControladorPrimeraPersona controlador;
    [SerializeField] Slider barraVida;
    [SerializeField] Image pantallaRoja;
    [SerializeField] ParticleSystem llamasEnVista;
    [SerializeField] AudioSource sonidoQuemadura;
    [SerializeField] GameObject mensajeFinal;
    [SerializeField] GestorEmergencia gestor;

    readonly HashSet<ZonaHumo> zonasHumo = new HashSet<ZonaHumo>();
    CharacterController capsula;
    float vida;
    float tiempoEnLlamas;
    bool danoDetenido;
    public float Vida => vida;
    public float VidaMaxima => vidaMaxima;

    void Start()
    {
        capsula = GetComponent<CharacterController>();
        vida = vidaMaxima;
        barraVida.maxValue = vidaMaxima;
        barraVida.value = vida;
        mensajeFinal.SetActive(false);
    }

    public void Prender()
    {
        if (!danoDetenido) tiempoEnLlamas = segundosEnLlamas;
    }

    public void CambiarZona(ZonaHumo zona, bool dentro)
    {
        if (dentro) zonasHumo.Add(zona);
        else zonasHumo.Remove(zona);
    }

    public void DetenerDano()
    {
        danoDetenido = true;
        tiempoEnLlamas = 0;
        llamasEnVista.Stop();
        sonidoQuemadura.Stop();
    }

    void Update()
    {
        if (danoDetenido)
        {
            if (gestor == null && vida == 0 && Keyboard.current?.rKey.wasPressedThisFrame == true)
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return;
        }
        bool ardiendo = tiempoEnLlamas > 0;
        if (ardiendo) tiempoEnLlamas -= Time.deltaTime;
        float dano = ardiendo ? danoPorSegundo : 0;
        if (zonasHumo.Count > 0)
            zonasHumo.RemoveWhere(zona => zona == null || !zona.Contiene(capsula));
        if (zonasHumo.Count > 0)
            dano += controlador.EstaAgachado ? humoAgachado : humoDePie;
        if (dano > 0) AplicarDano(dano * Time.deltaTime);
        if (!danoDetenido) MostrarQuemadura(ardiendo);
    }

    public void AplicarDano(float cantidad)
    {
        if (danoDetenido || cantidad <= 0) return;
        vida = Mathf.Max(0, vida - cantidad);
        barraVida.value = vida;
        if (vida > 0) return;
        DetenerDano();
        if (gestor != null) gestor.Fracasar();
        else
        {
            controlador.enabled = false;
            mensajeFinal.SetActive(true);
        }
    }

    void MostrarQuemadura(bool ardiendo)
    {
        Color color = pantallaRoja.color;
        color.a = (1 - vida / vidaMaxima) * .44f + (ardiendo ? .18f + Mathf.PingPong(Time.time * 2, .1f) : 0);
        pantallaRoja.color = color;
        if (ardiendo && !llamasEnVista.isPlaying)
        {
            llamasEnVista.Play();
            sonidoQuemadura.Play();
        }
        else if (!ardiendo && llamasEnVista.isPlaying)
        {
            llamasEnVista.Stop();
            sonidoQuemadura.Stop();
        }
    }
}
