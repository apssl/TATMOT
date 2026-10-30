using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(MeshRenderer))]
public class FondoAbstracto : MonoBehaviour
{
    [SerializeField] private Camera cam;
    [SerializeField] private float distancia = 20f;
    [SerializeField] private float margen = 1.05f;
    [SerializeField] private bool usarPaletaDeAjustes = true;

    [Header("Paralaje (lo dirige la posición del jugador)")]
    [Tooltip("Positivo: el fondo se mueve al revés que el jugador. Negativo: en el mismo sentido.")]
    [SerializeField] private float intensidad = 0.25f;
    [SerializeField] private float profundidadLejana = 0.5f;
    [SerializeField] private float profundidadCercana = 1.2f;
    [SerializeField] private float suavizado = 4f;
    [SerializeField] private bool usarRatonSiNoHayJugador = true;   // para el menú

    private static readonly int IdOscuro = Shader.PropertyToID("_ColorOscuro");
    private static readonly int IdMedio = Shader.PropertyToID("_ColorMedio");
    private static readonly int IdBrillo = Shader.PropertyToID("_ColorBrillo");
    private static readonly int IdAcento = Shader.PropertyToID("_ColorAcento");
    private static readonly int IdAspect = Shader.PropertyToID("_Aspect");
    private static readonly int IdParLejos = Shader.PropertyToID("_ParallaxLejos");
    private static readonly int IdParCerca = Shader.PropertyToID("_ParallaxCerca");

    private Renderer rend;
    private MaterialPropertyBlock bloque;
    private Transform jugador;
    private Vector2 paralajeActual;
    private float proximaBusqueda;

    private void Awake()
    {
        rend = GetComponent<Renderer>();
        rend.sortingOrder = -1000;
        bloque = new MaterialPropertyBlock();
        if (cam == null) cam = Camera.main;
    }

    private void LateUpdate()
    {
        // Color oscuro que se está usando (lo leen el humo y el enemigo de humo)
        Ajustes.FondoOscuroEnUso = usarPaletaDeAjustes
            ? Ajustes.PaletaActual.fondoOscuro
            : rend.sharedMaterial.GetColor(IdOscuro);

        if (cam == null) return;

        Transform ct = cam.transform;
        transform.position = ct.position + ct.forward * distancia;
        transform.rotation = ct.rotation;

        float alto = cam.orthographicSize * 2f * margen;
        transform.localScale = new Vector3(alto * cam.aspect, alto, 1f);

        ActualizarParalaje();

        rend.GetPropertyBlock(bloque);
        bloque.SetFloat(IdAspect, cam.aspect);
        bloque.SetVector(IdParLejos, paralajeActual * profundidadLejana);
        bloque.SetVector(IdParCerca, paralajeActual * profundidadCercana);

        if (usarPaletaDeAjustes)
        {
            PaletaColores p = Ajustes.PaletaActual;
            bloque.SetColor(IdOscuro, p.fondoOscuro);
            bloque.SetColor(IdMedio, p.fondoMedio);
            bloque.SetColor(IdBrillo, p.fondoBrillo);
            bloque.SetColor(IdAcento, p.fondoAcento);
        }

        rend.SetPropertyBlock(bloque);
    }

    private void ActualizarParalaje()
    {
        // Busca al jugador (una vez por segundo como mucho)
        if (jugador == null && Time.unscaledTime >= proximaBusqueda)
        {
            proximaBusqueda = Time.unscaledTime + 1f;
            GameObject obj = GameObject.FindGameObjectWithTag("Player");
            if (obj != null) jugador = obj.transform;
        }

        // Posición normalizada: 1 = distancia de la mitad del alto de la pantalla
        Vector2 objetivo = Vector2.zero;
        if (jugador != null)
        {
            objetivo = ((Vector2)jugador.position - (Vector2)cam.transform.position)
                       / Mathf.Max(0.01f, cam.orthographicSize);
        }
        else if (usarRatonSiNoHayJugador && Mouse.current != null)
        {
            Vector2 m = Mouse.current.position.ReadValue();
            objetivo = new Vector2(m.x - Screen.width * 0.5f, m.y - Screen.height * 0.5f)
                       / (Screen.height * 0.5f);
        }

        objetivo *= intensidad;
        paralajeActual = Vector2.Lerp(paralajeActual, objetivo,
                                      1f - Mathf.Exp(-suavizado * Time.unscaledDeltaTime));
    }
}