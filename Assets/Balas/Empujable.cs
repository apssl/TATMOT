using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Empujable : MonoBehaviour
{
    [SerializeField] private float rozamiento = 20f;       // lo que tarda en frenarse el empujón
    [SerializeField] private float velocidadMaxima = 40f;

    private Rigidbody2D rb;
    private Vector2 velocidad;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    public void Empujar(Vector2 impulso)
    {
        velocidad = Vector2.ClampMagnitude(velocidad + impulso, velocidadMaxima);
    }
    public static void Aplicar(GameObject enemigo, Vector2 impulso)
    {
        Empujable e = enemigo.GetComponentInParent<Empujable>();
        if (e == null)
        {
            Rigidbody2D rbE = enemigo.GetComponentInParent<Rigidbody2D>();
            if (rbE == null) return;
            e = rbE.gameObject.AddComponent<Empujable>();
        }
        e.Empujar(impulso);
    }

    private void FixedUpdate()
    {
        if (velocidad.sqrMagnitude < 0.0001f) { velocidad = Vector2.zero; return; }

        rb.position += velocidad * Time.fixedDeltaTime;
        velocidad = Vector2.MoveTowards(velocidad, Vector2.zero, rozamiento * Time.fixedDeltaTime);
    }
}