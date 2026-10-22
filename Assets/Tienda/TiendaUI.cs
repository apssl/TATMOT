using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(TiendaMejoras))]
public class TiendaUI : MonoBehaviour
{
    [Header("Colores")]
    [SerializeField] private Color colorFondo = new Color(0.01f, 0.04f, 0.07f, 0.85f);
    [SerializeField] private Color colorTarjeta = new Color(0.04f, 0.14f, 0.2f, 1f);
    [SerializeField] private Color colorNuke = new Color(0.4f, 0.08f, 0.08f, 1f);
    [SerializeField] private Color colorAcento = new Color(0.35f, 0.95f, 1f, 1f);
    [SerializeField] private Color colorPuntos = new Color(1f, 0.85f, 0.3f, 1f);
    [SerializeField] private Color colorSinFondos = new Color(1f, 0.4f, 0.4f, 1f);

    private class Tarjeta
    {
        public Button boton;
        public TMP_Text nombre, nivel, descripcion, coste;
    }

    private TiendaMejoras tienda;
    private GameObject raiz;
    private Tarjeta[] tarjetas;
    private TMP_Text textoPuntos, etiquetaReroll, etiquetaNuke, subtextoNuke;
    private Button botonReroll, botonNuke;

    private void Awake()
    {
        tienda = GetComponent<TiendaMejoras>();
        AsegurarEventSystem();
        ConstruirUI();
        raiz.SetActive(false);
    }

    private void OnEnable()
    {
        tienda.Cambio += Refrescar;
        tienda.AbiertaCambiada += Mostrar;
    }

    private void OnDisable()
    {
        tienda.Cambio -= Refrescar;
        tienda.AbiertaCambiada -= Mostrar;
    }

    private void Mostrar(bool abierta) { raiz.SetActive(abierta); }

    // Para que los botones funcionen con el nuevo Input System
    private void AsegurarEventSystem()
    {
        EventSystem es = FindFirstObjectByType<EventSystem>();
        if (es == null) es = new GameObject("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();

        foreach (BaseInputModule m in es.GetComponents<BaseInputModule>())
        {
            if (m is InputSystemUIInputModule) continue;
            m.enabled = false;
            Destroy(m);
        }

        if (es.GetComponent<InputSystemUIInputModule>() == null)
            es.gameObject.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
    }

    // Construcción -----------------------------------------------------------

    private void ConstruirUI()
    {
        GameObject canvasGO = new GameObject("CanvasTienda", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.transform.SetParent(transform, false);

        Canvas canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        Image fondo = CrearImagen("Fondo", canvasGO.transform, colorFondo);
        Estirar(fondo.rectTransform);
        raiz = fondo.gameObject;

        TMP_Text titulo = CrearTexto("Titulo", raiz.transform, "TIENDA", 64, colorAcento, new Vector2(0, 440), new Vector2(800, 90));
        titulo.fontStyle = FontStyles.Bold;
        textoPuntos = CrearTexto("Puntos", raiz.transform, "", 40, colorPuntos, new Vector2(0, 370), new Vector2(800, 60));
        CrearTexto("Ayuda", raiz.transform, "ESPACIO para cerrar", 26, new Color(0.55f, 0.65f, 0.7f), new Vector2(0, -515), new Vector2(800, 40));

        tarjetas = new Tarjeta[tienda.Ranuras];
        float separacion = 420f;
        for (int i = 0; i < tarjetas.Length; i++)
        {
            float x = (i - (tarjetas.Length - 1) / 2f) * separacion;
            tarjetas[i] = CrearTarjeta(i, new Vector2(x, 60f));
        }

        botonReroll = CrearBoton("Reroll", raiz.transform, new Vector2(-260, -400), new Vector2(400, 90), colorTarjeta);
        etiquetaReroll = CrearTexto("Texto", botonReroll.transform, "", 38, Color.white, Vector2.zero, new Vector2(380, 80));
        botonReroll.onClick.AddListener(() => tienda.Reroll());

        botonNuke = CrearBoton("Nuke", raiz.transform, new Vector2(260, -400), new Vector2(400, 90), colorNuke);
        etiquetaNuke = CrearTexto("Texto", botonNuke.transform, "", 38, Color.white, Vector2.zero, new Vector2(380, 80));
        botonNuke.onClick.AddListener(() => tienda.Nuke());
        subtextoNuke = CrearTexto("SubNuke", raiz.transform, "", 24, new Color(0.75f, 0.6f, 0.6f), new Vector2(260, -465), new Vector2(600, 36));
    }

    private Tarjeta CrearTarjeta(int indice, Vector2 pos)
    {
        Tarjeta t = new Tarjeta();
        t.boton = CrearBoton("Tarjeta" + indice, raiz.transform, pos, new Vector2(380, 460), colorTarjeta);
        Transform p = t.boton.transform;

        t.nombre = CrearTexto("Nombre", p, "", 40, colorAcento, new Vector2(0, 170), new Vector2(340, 60));
        t.nombre.fontStyle = FontStyles.Bold;
        t.nivel = CrearTexto("Nivel", p, "", 26, new Color(0.6f, 0.7f, 0.75f), new Vector2(0, 120), new Vector2(340, 36));
        t.descripcion = CrearTexto("Descripcion", p, "", 32, Color.white, new Vector2(0, 10), new Vector2(330, 160));
        t.coste = CrearTexto("Coste", p, "", 46, colorPuntos, new Vector2(0, -180), new Vector2(340, 70));
        t.coste.fontStyle = FontStyles.Bold;

        int copia = indice;
        t.boton.onClick.AddListener(() => tienda.Comprar(copia));
        return t;
    }

    // Refresco ----------------------------------------------------------------

    private void Refrescar()
    {
        if (!tienda.Abierta) return;

        textoPuntos.text = "Puntos: " + tienda.Puntos;

        for (int i = 0; i < tarjetas.Length; i++) ActualizarTarjeta(i);

        int cr = tienda.CosteReroll;
        bool puedeReroll = tienda.PuedePagar(cr);
        etiquetaReroll.text = "REROLL  " + cr;
        etiquetaReroll.color = puedeReroll ? Color.white : colorSinFondos;
        botonReroll.interactable = puedeReroll;

        int cn = tienda.CosteNuke;
        bool puedeNuke = tienda.PuedePagar(cn);
        etiquetaNuke.text = "NUKE  " + cn;
        etiquetaNuke.color = puedeNuke ? Color.white : colorSinFondos;
        botonNuke.interactable = puedeNuke;
        subtextoNuke.text = (SpawnerEnemigos.Instancia != null && SpawnerEnemigos.Instancia.HayMasTipos)
            ? "Borra los enemigos y desbloquea uno nuevo"
            : "Borra los enemigos de la pantalla";
    }

    private void ActualizarTarjeta(int i)
    {
        Tarjeta t = tarjetas[i];
        DatosMejora m = tienda.Oferta(i);

        if (m == null)
        {
            t.nombre.text = "-";
            t.nivel.text = "";
            t.descripcion.text = "Sin mejoras disponibles";
            t.coste.text = "";
            t.boton.interactable = false;
            return;
        }

        t.nombre.text = m.nombre.ToUpper();
        t.nivel.text = "Nivel " + m.nivel + (m.MuestraMaximo ? " / " + m.nivelMaximo : "");
        t.descripcion.text = m.Texto;

        if (tienda.Vendida(i))
        {
            t.coste.text = "COMPRADA";
            t.coste.color = colorAcento;
            t.boton.interactable = false;
        }
        else
        {
            int c = m.Coste;
            bool puede = tienda.PuedePagar(c);
            t.coste.text = c.ToString();
            t.coste.color = puede ? colorPuntos : colorSinFondos;
            t.boton.interactable = puede;
        }
    }

    // Utilidades de UI -------------------------------------------------------

    private static RectTransform Crear(string nombre, Transform padre)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        return go.GetComponent<RectTransform>();
    }

    private static void Colocar(RectTransform rt, Vector2 pos, Vector2 dim)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = dim;
    }

    private static void Estirar(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private static Image CrearImagen(string nombre, Transform padre, Color color)
    {
        RectTransform rt = Crear(nombre, padre);
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        return img;
    }

    private static TMP_Text CrearTexto(string nombre, Transform padre, string texto, float tam,
                                       Color color, Vector2 pos, Vector2 dim)
    {
        RectTransform rt = Crear(nombre, padre);
        Colocar(rt, pos, dim);
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = texto;
        t.fontSize = tam;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.raycastTarget = false;
        return t;
    }

    private Button CrearBoton(string nombre, Transform padre, Vector2 pos, Vector2 dim, Color color)
    {
        Image img = CrearImagen(nombre, padre, Color.white);
        Colocar(img.rectTransform, pos, dim);

        Button b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;

        ColorBlock cb = b.colors;
        cb.normalColor = color;
        cb.highlightedColor = Color.Lerp(color, Color.white, 0.18f);
        cb.pressedColor = Color.Lerp(color, Color.black, 0.25f);
        cb.selectedColor = color;
        cb.disabledColor = Color.Lerp(color, Color.black, 0.45f);
        cb.fadeDuration = 0.05f;
        b.colors = cb;

        Outline borde = img.gameObject.AddComponent<Outline>();
        borde.effectColor = new Color(colorAcento.r, colorAcento.g, colorAcento.b, 0.55f);
        borde.effectDistance = new Vector2(2f, -2f);

        return b;
    }
}