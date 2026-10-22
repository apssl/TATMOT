using UnityEngine;

public class LimitesCamara : MonoBehaviour
{
    public static LimitesCamara Instancia { get; private set; }

    [SerializeField] private Camera camara;
    [SerializeField] private float tamanoMaximo = 14f;   // tope del zoom
    [SerializeField] private float velocidadZoom = 3f;   // suavidad al ampliar

    private float tamanoObjetivo;

    private Vector2 Mitad => new Vector2(camara.orthographicSize * camara.aspect, camara.orthographicSize);
    public Vector2 Min => (Vector2)camara.transform.position - Mitad;
    public Vector2 Max => (Vector2)camara.transform.position + Mitad;
    // Tamaño del área de juego una vez termine el zoom (ancho, alto)
    public Vector2 AreaObjetivo => new Vector2(tamanoObjetivo * 2f * camara.aspect, tamanoObjetivo * 2f);

    private void Awake()
    {
        Instancia = this;
        if (camara == null) camara = Camera.main;
        tamanoObjetivo = camara.orthographicSize;
    }

    private void Update()
    {
        if (!Mathf.Approximately(camara.orthographicSize, tamanoObjetivo))
        {
            camara.orthographicSize = Mathf.MoveTowards(
                camara.orthographicSize, tamanoObjetivo, velocidadZoom * Time.unscaledDeltaTime);
        }
    }

    // Llama a esto desde tu mejora. cantidad = unidades de orthographicSize
    public void Ampliar(float cantidad)
    {
        tamanoObjetivo = Mathf.Min(tamanoMaximo, tamanoObjetivo + cantidad);
    }

    public Vector2 Limitar(Vector2 posicion, Vector2 margen)
    {
        Vector2 min = Min + margen;
        Vector2 max = Max - margen;
        return new Vector2(
            Mathf.Clamp(posicion.x, min.x, max.x),
            Mathf.Clamp(posicion.y, min.y, max.y));
    }
}