using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemigoTirador : MonoBehaviour
{
    [Header("Movimiento")]
    [SerializeField] private float velocidadMaxima = 3f;
    [SerializeField] private float aceleracion = 6f;
    [SerializeField] private float frenado = 8f;
    [SerializeField] private float velocidadGiro = 240f;

    [Header("Disparo")]
    [SerializeField] private GameObject balaPrefab;
    [SerializeField] private float distanciaDisparo = 8f;      // radio en el que se detiene y dispara
    [SerializeField] private float disparosPorSegundo = 0.6f;
    [SerializeField] private float retrasoInicial = 0.8f;      // espera desde que entra en el radio
    [SerializeField] private float velocidadBala = 6f;
    [SerializeField] private float danoBala = 80f;
    [SerializeField] private float distanciaSalida = 0.7f;     // dónde aparece la bala respecto al enemigo

    private Rigidbody2D rb;
    private Transform jugador;
    private float temporizador;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.linearDamping = 0f;
        temporizador = retrasoInicial;
    }

    private void Start()
    {
        GameObject obj = GameObject.FindGameObjectWithTag("Player");
        if (obj != null) jugador = obj.transform;
    }

    private void FixedUpdate()
    {
        if (jugador == null) return;

        Vector2 haciaJugador = (Vector2)jugador.position - rb.position;
        float distancia = haciaJugador.magnitude;
        bool enRango = distancia <= distanciaDisparo;

        // Movimiento: se acerca hasta el radio y entonces frena
        Vector2 velocidadObjetivo = enRango ? Vector2.zero : haciaJugador.normalized * velocidadMaxima;
        float cambio = enRango ? frenado : aceleracion;
        rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, velocidadObjetivo, cambio * Time.fixedDeltaTime);

        // Siempre mira al jugador
        float anguloObjetivo = Mathf.Atan2(haciaJugador.y, haciaJugador.x) * Mathf.Rad2Deg;
        rb.MoveRotation(Mathf.MoveTowardsAngle(rb.rotation, anguloObjetivo, velocidadGiro * Time.fixedDeltaTime));

        // Disparo
        if (enRango)
        {
            temporizador -= Time.fixedDeltaTime;
            if (temporizador <= 0f)
            {
                Disparar(haciaJugador.normalized);
                temporizador = 1f / disparosPorSegundo;
            }
        }
        else
        {
            temporizador = retrasoInicial;
        }
    }

    private void Disparar(Vector2 direccion)
    {
        if (balaPrefab == null) return;

        Vector2 posicion = rb.position + direccion * distanciaSalida;
        GameObject obj = Instantiate(balaPrefab, posicion, Quaternion.identity);

        BalaEnemiga bala = obj.GetComponent<BalaEnemiga>();
        if (bala != null) bala.Configurar(direccion, velocidadBala, danoBala);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, distanciaDisparo);
    }
}