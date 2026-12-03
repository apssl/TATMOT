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

    [Header("Aviso de desbloqueo")]
    [SerializeField] private Color colorAviso = new Color(1f, 0.85f, 0.3f);
    [SerializeField] private float duracionAviso = 5f;

    private SaludJugador salud;
    private bool contando = true;
    private int ultimoMostrado = -1;
    private TMP_Text aviso;
    private float restoAviso;

    public float Tiempo { get; private set; }

    private void Awake()
    {
        Instancia = this;
        if (texto == null) texto = CrearTexto();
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
        GuardarMejorTiempo();
        if (Instancia == this) Instancia = null;
    }

    private void Update()
    {
        ActualizarAviso();

        if (!contando) return;
        if (GestorJefes.HayJefeActivo) return;   // con un jefe vivo el tiempo no avanza

        Tiempo += Time.deltaTime;
        Actualizar(false);

        if (!Ajustes.EscopeteroDesbloqueado && Tiempo >= Ajustes.TiempoDesbloqueoEscopetero)
        {
            Ajustes.DesbloquearEscopetero();
            GuardarMejorTiempo();
            MostrarAviso("¡PERSONAJE DESBLOQUEADO!\nESCOPETERO");
        }
    }

    private void Detener()
    {
        contando = false;
        Actualizar(true);
        GuardarMejorTiempo();
    }

    public void Reiniciar()
    {
        Tiempo = 0f;
        contando = true;
        Actualizar(true);
    }

    private void GuardarMejorTiempo()
    {
        if (Tiempo > Ajustes.MejorTiempo) Ajustes.MejorTiempo = Tiempo;
    }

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
        int clave = mostrarDecimas ? Mathf.FloorToInt(Tiempo * 10f) : Mathf.FloorToInt(Tiempo);
        if (!forzar && clave == ultimoMostrado) return;
        ultimoMostrado = clave;

        if (texto != null) texto.text = prefijo + Formatear(Tiempo, mostrarDecimas);
    }

    // ---- Aviso ----
    private void MostrarAviso(string mensaje)
    {
        if (aviso == null) aviso = CrearAviso();
        aviso.text = mensaje;
        aviso.gameObject.SetActive(true);
        restoAviso = duracionAviso;
    }

    private void ActualizarAviso()
    {
        if (aviso == null || restoAviso <= 0f) return;

        restoAviso -= Time.unscaledDeltaTime;
        Color c = colorAviso;
        c.a = Mathf.Clamp01(restoAviso / 1.2f);   // se desvanece el último segundo
        aviso.color = c;
        if (restoAviso <= 0f) aviso.gameObject.SetActive(false);
    }

    // ---- Creación de UI ----
    private Transform CrearCanvas(string nombre, int orden)
    {
        GameObject canvasGO = new GameObject(nombre, typeof(Canvas), typeof(CanvasScaler));
        canvasGO.transform.SetParent(transform, false);

        Canvas canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = orden;

        CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        return canvasGO.transform;
    }

    private TMP_Text CrearTexto()
    {
        Transform padre = CrearCanvas("CanvasCronometro", 10);   // por debajo de la tienda (100)

        GameObject go = new GameObject("TextoCronometro", typeof(RectTransform));
        go.transform.SetParent(padre, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -20f);
        rt.sizeDelta = new Vector2(500f, 70f);

        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.fontSize = tamanoFuente;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        return t;
    }

    private TMP_Text CrearAviso()
    {
        Transform padre = CrearCanvas("CanvasAviso", 11);

        GameObject go = new GameObject("TextoAviso", typeof(RectTransform));
        go.transform.SetParent(padre, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -120f);
        rt.sizeDelta = new Vector2(1000f, 160f);

        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.fontSize = 52f;
        t.fontStyle = FontStyles.Bold;
        t.color = colorAviso;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        return t;
    }
}