using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class EnemigoDVD : MonoBehaviour
{
    [SerializeField] private float velocidad = 5f;
    [SerializeField] private int puntosEsquina = 0;   // bonus por tocar una esquina exacta

    private Rigidbody2D rb;
    private Vector2 direccion;
    private Vector2 mitadTamano;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        mitadTamano = GetComponent<Collider2D>().bounds.extents;

        // Ángulo diagonal aleatorio (evita ir casi paralelo a un borde)
        float angulo = (Random.Range(20f, 70f) + 90f * Random.Range(0, 4)) * Mathf.Deg2Rad;
        direccion = new Vector2(Mathf.Cos(angulo), Mathf.Sin(angulo));
    }

    private void FixedUpdate()
    {
        LimitesCamara lim = LimitesCamara.Instancia;
        if (lim != null)
        {
            Vector2 pos = rb.position;
            Vector2 min = lim.Min + mitadTamano;
            Vector2 max = lim.Max - mitadTamano;
            bool rebotaX = false, rebotaY = false;

            if (pos.x <= min.x) { rebotaX = direccion.x < 0; pos.x = min.x; direccion.x = Mathf.Abs(direccion.x); }
            else if (pos.x >= max.x) { rebotaX = direccion.x > 0; pos.x = max.x; direccion.x = -Mathf.Abs(direccion.x); }

            if (pos.y <= min.y) { rebotaY = direccion.y < 0; pos.y = min.y; direccion.y = Mathf.Abs(direccion.y); }
            else if (pos.y >= max.y) { rebotaY = direccion.y > 0; pos.y = max.y; direccion.y = -Mathf.Abs(direccion.y); }

            if (pos != rb.position) rb.position = pos;

            if (rebotaX && rebotaY && puntosEsquina > 0 && Puntuacion.Instancia != null)
                Puntuacion.Instancia.Sumar(puntosEsquina);
        }

        rb.linearVelocity = direccion * velocidad;
    }
    public void CambiarDireccion(Vector2 nuevaDireccion)
    {
        if (nuevaDireccion.sqrMagnitude < 0.0001f) return;
        direccion = nuevaDireccion.normalized;
    }
}