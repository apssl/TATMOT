using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BarraVida : MonoBehaviour
{
    [SerializeField] private SaludJugador salud;
    [SerializeField] private Image relleno;
    [SerializeField] private TMP_Text texto;                 // opcional: "75 / 100"
    [SerializeField] private float suavizado = 10f;

    [Header("Color")]
    [SerializeField] private Color colorNormal = new Color(0.2f, 0.85f, 0.3f);
    [SerializeField] private Color colorBajo = new Color(0.9f, 0.2f, 0.2f);
    [SerializeField, Range(0f, 1f)] private float umbralBajo = 0.3f;

    private float fillActual = 1f;

    private void Start()
    {
        if (salud == null) salud = FindFirstObjectByType<SaludJugador>();
        if (salud == null) { Debug.LogError("BarraVida: no encuentro SaludJugador."); enabled = false; return; }

        fillActual = salud.VidaActual / salud.VidaMaxima;
        relleno.fillAmount = fillActual;
        ActualizarTexto();
    }

    private void Update()
    {
        float objetivo = salud.VidaActual / salud.VidaMaxima;
        fillActual = Mathf.Lerp(fillActual, objetivo, 1f - Mathf.Exp(-suavizado * Time.deltaTime));

        relleno.fillAmount = fillActual;
        relleno.color = objetivo <= umbralBajo ? colorBajo : colorNormal;
        ActualizarTexto();
    }

    private void ActualizarTexto()
    {
        if (texto == null) return;
        texto.text = Mathf.CeilToInt(salud.VidaActual) + " / " + Mathf.CeilToInt(salud.VidaMaxima);
    }
}