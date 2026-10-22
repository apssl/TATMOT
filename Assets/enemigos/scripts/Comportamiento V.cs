using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemigoDirecto : MonoBehaviour
{
    [SerializeField] private float velocidad = 7f;
    [SerializeField] private float distanciaParada = 0.3f;   // evita temblar encima del jugador

    private Rigidbody2D rb;
    private Transform jugador;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.linearDamping = 0f;
        rb.freezeRotation = true;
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

        if (haciaJugador.magnitude <= distanciaParada)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 direccion = haciaJugador.normalized;
        rb.linearVelocity = direccion * velocidad;
        rb.MoveRotation(Mathf.Atan2(direccion.y, direccion.x) * Mathf.Rad2Deg);
    }
}