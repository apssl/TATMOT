using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class Cronometro : MonoBehaviour
{
    public static Cronometro Instancia { get; private set; }

    [SerializeField] private TMP_Text texto;                // opcional: si lo dejas vacío se crea solo
    [SerializeField] private string prefijo = "Tiempo: ";
    [SerializeField] private bool mostrarDecimas = false;

    [Header("Texto automático (solo si no asignas uno)")]
    [SerializeField] private float tamanoFuente = 40f;
    [SerializeField] private Color color = Color.white;

    private SaludJugador salud;
    private bool contando = true;
    private int ultimoMostrado = -1;

    public float Tiempo { get; private set; }

    private void Awake()
    {
        Instancia = this;
        if (texto == null) CrearTexto();
    }

    private void Start()
    {
        salud = FindFirstObjectByType<SaludJugador>();
        if (salud != null) salud.Murio += Detener;
        Actualizar(true);
    }

    private void OnDestroy()
    {
        if (salud != null) salud.Murio -= Detener;
        if (Instancia == this) Instancia = null;
    }

    private void Update()
    {
        if (!contando) return;
        Tiempo += Time.deltaTime;
        Actualizar(false);
    }

    private void Detener()
    {
        contando = false;
        Actualizar(true);
    }

    public void Reiniciar()
    {
        Tiempo = 0f;
        contando = true;
        Actualizar(true);
    }

    // Formato mm:ss (o h:mm:ss si pasa de una hora)
    public static string Formatear(float segundos, bool decimas = false)
    {
        int total = Mathf.FloorToInt(segundos);
        int h = total / 3600;
        int m = (total % 3600) / 60;
        int s = total % 60;

        string baseTxt = h > 0 ? $"{h}:{m:00}:{s:00}" : $"{m:00}:{s:00}";
        if (decimas) baseTxt += "." + Mathf.FloorToInt((segundos - total) * 10f);
        return baseTxt;
    }

    private void Actualizar(bool forzar)
    {
        // Solo reescribe el texto cuando cambia lo que se ve
        int clave = mostrarDecimas ? Mathf.FloorToInt(Tiempo * 10f) : Mathf.FloorToInt(Tiempo);
        if (!forzar && clave == ultimoMostrado) return;
        ultimoMostrado = clave;

        if (texto != null) texto.text = prefijo + Formatear(Tiempo, mostrarDecimas);
    }

    private void CrearTexto()
    {
        GameObject canvasGO = new GameObject("CanvasCronometro", typeof(Canvas), typeof(CanvasScaler));
        canvasGO.transform.SetParent(transform, false);

        Canvas canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;   // por debajo de la tienda (100)

        CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject textoGO = new GameObject("TextoCronometro", typeof(RectTransform));
        textoGO.transform.SetParent(canvasGO.transform, false);

        RectTransform rt = textoGO.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);   // arriba, centrado
        rt.anchoredPosition = new Vector2(0f, -20f);
        rt.sizeDelta = new Vector2(500f, 70f);

        TextMeshProUGUI t = textoGO.AddComponent<TextMeshProUGUI>();
        t.fontSize = tamanoFuente;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        texto = t;
    }
}