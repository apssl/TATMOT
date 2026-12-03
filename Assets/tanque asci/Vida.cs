using System;
using UnityEngine;

public class SaludJugador : MonoBehaviour
{
    [Header("Vida")]
    [SerializeField] private float vidaMaxima = 100f;

    [Header("Regeneración")]
    [SerializeField] private float regeneracionPorSegundo = 3f;
    [SerializeField] private float retrasoRegeneracion = 2f;   // segundos sin daño antes de curar

    [Header("Invulnerabilidad tras golpe")]
    [SerializeField] private float duracionInvulnerable = 0.35f;

    [Header("Parpadeo (opcional)")]
    [SerializeField] private SpriteRenderer[] spritesParpadeo;
    [SerializeField] private float frecuenciaParpadeo = 20f;

    public event Action<float, float> VidaCambiada;   // (actual, máxima)
    public event Action Murio;
    public float Regeneracion => regeneracionPorSegundo;
    public float VidaActual { get; private set; }
    public float VidaMaxima => vidaMaxima;
    public bool EstaMuerto { get; private set; }
    public bool Invulnerable => Time.time < finInvulnerabilidad;

    private float finInvulnerabilidad;
    private float tiempoUltimoDano = -999f;
    private bool estabaParpadeando;

    private void Awake()
    {
        VidaActual = vidaMaxima;
    }

    private void Update()
    {
        if (EstaMuerto) return;

        // Regeneración lenta si no te han golpeado en un rato
        if (VidaActual < vidaMaxima && Time.time - tiempoUltimoDano >= retrasoRegeneracion)
        {
            VidaActual = Mathf.Min(vidaMaxima, VidaActual + regeneracionPorSegundo * Time.deltaTime);
            VidaCambiada?.Invoke(VidaActual, vidaMaxima);
        }

        ActualizarParpadeo();
    }

    // Daño progresivo (cantidad ya multiplicada por el tiempo)
    public void RecibirDanoContinuo(float cantidad)
    {
        if (EstaMuerto || Invulnerable) return;
        Aplicar(cantidad);
    }

    // Golpe puntual: quita un trozo y activa la invulnerabilidad
    public void RecibirGolpe(float dano)
    {
        if (EstaMuerto || Invulnerable) return;
        Aplicar(dano);
        finInvulnerabilidad = Time.time + duracionInvulnerable;
    }
    // Para el dash: invulnerabilidad extra sin sumar daño
    public void HacerInvulnerable(float duracion)
    {
        finInvulnerabilidad = Mathf.Max(finInvulnerabilidad, Time.time + duracion);
    }

    // Para tus mejoras. curarLaMejora = true rellena también lo que añades al máximo
    public void MejorarVidaMaxima(float cantidad, bool curarLaMejora = true)
    {
        vidaMaxima += cantidad;
        if (curarLaMejora) VidaActual += cantidad;
        VidaCambiada?.Invoke(VidaActual, vidaMaxima);
    }

    private void Aplicar(float cantidad)
    {
        VidaActual = Mathf.Max(0f, VidaActual - cantidad);
        tiempoUltimoDano = Time.time;
        VidaCambiada?.Invoke(VidaActual, vidaMaxima);

        if (VidaActual <= 0f)
        {
            EstaMuerto = true;
            Murio?.Invoke();
            Debug.Log("El jugador ha muerto");
        }
    }

    private void ActualizarParpadeo()
    {
        if (spritesParpadeo == null || spritesParpadeo.Length == 0) return;

        bool parpadeando = Invulnerable;
        if (!parpadeando && !estabaParpadeando) return;

        float alfa = 1f;
        if (parpadeando && ((int)(Time.time * frecuenciaParpadeo) % 2 == 0)) alfa = 0.35f;

        foreach (SpriteRenderer s in spritesParpadeo)
        {
            if (s == null) continue;
            Color c = s.color;
            c.a = alfa;
            s.color = c;
        }
        estabaParpadeando = parpadeando;
    }
    public void MejorarRegeneracion(float cantidad)
    {
        regeneracionPorSegundo += cantidad;
    }
}