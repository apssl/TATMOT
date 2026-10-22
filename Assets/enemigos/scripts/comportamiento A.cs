using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemigoNadador : MonoBehaviour
{
    [Header("Brazada")]
    [SerializeField] private float fuerzaImpulso = 7f;      // velocidad que añade cada brazada
    [SerializeField] private float duracionImpulso = 0.25f; // lo que dura el empujón
    [SerializeField] private float tiempoEntreBrazadas = 0.9f;
    [SerializeField] private float velocidadMaxima = 6f;

    [Header("Deslizamiento")]
    [SerializeField] private float resistenciaAgua = 2.5f;  // frena entre brazadas

    [Header("Persecución")]
    [SerializeField] private float rangoDeteccion = 1000f;
    [SerializeField] private float distanciaParada = 0.5f;

    [Header("Rotación")]
    [SerializeField] private float velocidadGiro = 240f;

    [Header("Visual (opcional)")]
    [SerializeField] private Transform sprite;              // hijo con el sprite
    [SerializeField] private float estiramiento = 0.25f;

    private Rigidbody2D rb;
    private Transform jugador;

    private float temporizador;
    private float tiempoImpulsoRestante;
    private Vector2 direccionImpulso;
    private Vector3 escalaOriginal;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.linearDamping = 0f; // el frenado lo controla el script
        if (sprite != null) escalaOriginal = sprite.localScale;
    }

    private void Start()
    {
        GameObject obj = GameObject.FindGameObjectWithTag("Player");
        if (obj != null) jugador = obj.transform;

        // Desfase aleatorio para que varios enemigos no naden sincronizados
        temporizador = Random.Range(0f, tiempoEntreBrazadas);
    }

    private void FixedUpdate()
    {
        if (jugador == null) return;

        Vector2 haciaJugador = (Vector2)jugador.position - rb.position;
        float distancia = haciaJugador.magnitude;
        bool persiguiendo = distancia <= rangoDeteccion && distancia > distanciaParada;

        // Girar suavemente hacia el jugador mientras nada
        if (persiguiendo)
        {
            float anguloObjetivo = Mathf.Atan2(haciaJugador.y, haciaJugador.x) * Mathf.Rad2Deg;
            float nuevoAngulo = Mathf.MoveTowardsAngle(
                rb.rotation, anguloObjetivo, velocidadGiro * Time.fixedDeltaTime);
            rb.MoveRotation(nuevoAngulo);
        }

        // Ciclo de brazadas
        temporizador -= Time.fixedDeltaTime;
        if (persiguiendo && temporizador <= 0f && tiempoImpulsoRestante <= 0f)
        {
            IniciarBrazada(haciaJugador.normalized);
        }

        if (tiempoImpulsoRestante > 0f)
        {
            // Fase de empuje: aceleración fuerte que se va apagando (curva suave)
            float progreso = 1f - (tiempoImpulsoRestante / duracionImpulso);
            float intensidad = 1f - progreso; // empieza fuerte, termina en 0

            rb.linearVelocity += direccionImpulso *
                (fuerzaImpulso / duracionImpulso) * intensidad * 2f * Time.fixedDeltaTime;

            tiempoImpulsoRestante -= Time.fixedDeltaTime;
        }
        else
        {
            // Fase de deslizamiento: el agua lo va frenando
            rb.linearVelocity = Vector2.MoveTowards(
                rb.linearVelocity, Vector2.zero, resistenciaAgua * Time.fixedDeltaTime);
        }

        // Limitar velocidad
        rb.linearVelocity = Vector2.ClampMagnitude(rb.linearVelocity, velocidadMaxima);
    }

    private void IniciarBrazada(Vector2 direccion)
    {
        direccionImpulso = direccion;
        tiempoImpulsoRestante = duracionImpulso;
        temporizador = tiempoEntreBrazadas;
    }

    private void Update()
    {
        // Efecto visual: se estira durante la brazada y se encoge al deslizar
        if (sprite == null) return;

        float objetivo = tiempoImpulsoRestante > 0f ? 1f : 0f;
        float actual = sprite.localScale.x / escalaOriginal.x - 1f;
        float suave = Mathf.MoveTowards(actual, objetivo * estiramiento, 3f * Time.deltaTime);

        // Estira en un eje y aplasta en el otro para conservar el "volumen"
        sprite.localScale = new Vector3(
            escalaOriginal.x * (1f + suave),
            escalaOriginal.y * (1f - suave * 0.6f),
            escalaOriginal.z);
    }
}