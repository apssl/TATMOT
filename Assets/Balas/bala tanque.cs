using UnityEngine;
using System.Collections.Generic;
[RequireComponent(typeof(Rigidbody2D))]
public class Bala : MonoBehaviour
{
    [Header("Movimiento")]
    [SerializeField] private float velocidad = 12f;

    [Header("Alcance")]
    [SerializeField] private float alcanceBase = 7f;                 // unidades que recorre
    [SerializeField, Range(0f, 0.9f)] private float inicioEncogimiento = 0f; // 0 = encoge desde el principio
    [SerializeField] private float tiempoVidaMaximo = 10f;           // seguridad

    [Header("Perforación")]
    [SerializeField] private int maxEnemigos = 3;
    [SerializeField] private string tagEnemigo = "Enemigo";

    [Header("Empuje")]
    [SerializeField] private float fuerzaEmpujeBase = 8f;
    public int MaxEnemigosBase => maxEnemigos;
    public float FuerzaEmpujeBase => fuerzaEmpujeBase;
    public float AlcanceBase => alcanceBase;
    private Rigidbody2D rb;
    private Vector3 escalaBase;
    private Vector2 posicionInicial;
    private float alcance;
    private float fuerzaEmpuje;
    private int enemigosGolpeados;
    // Balas vivas (las lee el gestor de humo)
    public static readonly List<Bala> Activas = new List<Bala>();

    [Header("Dispersión de humo")]
    [SerializeField] private float radioDispersionBase = 1.1f;
    private float escalaInicialX = 1f;

    public float RadioDispersion => radioDispersionBase * transform.localScale.x / escalaInicialX;
    public Vector2 Velocidad => rb != null ? rb.linearVelocity : Vector2.zero;

    private void OnEnable() { Activas.Add(this); }
    private void OnDisable() { Activas.Remove(this); }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        escalaBase = transform.localScale;
        escalaInicialX = Mathf.Max(0.0001f, transform.localScale.x);
        alcance = alcanceBase;
        fuerzaEmpuje = fuerzaEmpujeBase;
    }

    // La llama el tanque justo después de crear la bala
    public void Configurar(float escala, int perforacionExtra, float empujeExtra, float alcanceExtra)
    {
        escalaBase = transform.localScale * escala;
        transform.localScale = escalaBase;
        maxEnemigos += perforacionExtra;
        fuerzaEmpuje += empujeExtra;
        alcance = Mathf.Max(0.3f, alcance + alcanceExtra);
    }

    private void Start()
    {
        posicionInicial = rb.position;
        rb.linearVelocity = transform.right * velocidad;
        Destroy(gameObject, tiempoVidaMaximo);
    }

    private void Update()
    {
        float recorrido = Vector2.Distance(posicionInicial, transform.position);
        float progreso = Mathf.Clamp01(recorrido / Mathf.Max(0.01f, alcance));

        if (progreso >= 1f)
        {
            Destroy(gameObject);
            return;
        }

        // Se encoge con la distancia, partiendo de su tamaño inicial
        float t = Mathf.InverseLerp(inicioEncogimiento, 1f, progreso);
        transform.localScale = escalaBase * (1f - t);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Jefe: cada impacto lo empuja
        JefeBase jefe = other.GetComponentInParent<JefeBase>();
        if (jefe != null)
        {
            jefe.Empujar(rb.linearVelocity.normalized * fuerzaEmpuje);
            RegistrarGolpe(1);
            return;
        }

        // Bala enemiga: si es destructible, se destruye y cuenta como 2 enemigos atravesados
        BalaEnemiga balaEnemiga = other.GetComponentInParent<BalaEnemiga>();
        if (balaEnemiga != null)
        {
            if (balaEnemiga.Destructible && balaEnemiga.Destruir()) RegistrarGolpe(2);
            return;
        }

        if (!other.CompareTag(tagEnemigo)) return;

        Vector2 direccionBala = rb.linearVelocity.normalized;

        EnemigoDVD dvd = other.GetComponentInParent<EnemigoDVD>();
        if (dvd != null) dvd.CambiarDireccion(direccionBala);
        else Empujar(other, direccionBala);

        RegistrarGolpe(1);
    }

    private void Empujar(Collider2D other, Vector2 direccion)
    {
        Empujable e = other.GetComponentInParent<Empujable>();
        if (e == null)
        {
            Rigidbody2D rbEnemigo = other.attachedRigidbody;
            if (rbEnemigo == null) return;
            e = rbEnemigo.gameObject.AddComponent<Empujable>();
        }
        e.Empujar(direccion * fuerzaEmpuje);
    }

    private void RegistrarGolpe(int peso)
    {
        enemigosGolpeados += peso;
        if (enemigosGolpeados >= maxEnemigos) Destroy(gameObject);
    }
}