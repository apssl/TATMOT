using UnityEngine;
using TMPro;

public class Puntuacion : MonoBehaviour
{
    public static Puntuacion Instancia { get; private set; }

    [SerializeField] private TMP_Text texto;
    [SerializeField] private string prefijo = "Puntos: ";

    [Header("Puntos especiales")]
    [SerializeField] private TMP_Text textoEspecial;          // opcional: si lo dejas vacío se crea solo
    [SerializeField] private string prefijoEspecial = "Especiales: ";
    [SerializeField] private Color colorEspecial = new Color(1f, 0.85f, 0.3f);

    private int puntos;
    private int especiales;

    public int Puntos => puntos;
    public int Especiales => especiales;

    private void Awake()
    {
        Instancia = this;

        //if (textoEspecial == null && texto != null)
        //{
        //    GameObject go = new GameObject("TextoEspeciales", typeof(RectTransform));
        //    go.transform.SetParent(texto.transform.parent, false);

        //    RectTransform rt = go.GetComponent<RectTransform>();
        //    RectTransform origen = texto.rectTransform;
        //    rt.anchorMin = origen.anchorMin;
        //    rt.anchorMax = origen.anchorMax;
        //    rt.pivot = origen.pivot;
        //    rt.sizeDelta = origen.sizeDelta;
        //    rt.anchoredPosition = origen.anchoredPosition + new Vector2(0f, -texto.fontSize * 1.4f);

        //    TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        //    t.font = texto.font;
        //    t.fontSize = texto.fontSize;
        //    t.alignment = texto.alignment;
        //    t.color = colorEspecial;
        //    t.raycastTarget = false;
        //    textoEspecial = t;
        //}

        Actualizar();
    }

    public void Sumar(int cantidad = 1)
    {
        puntos += cantidad;
        Actualizar();
    }

    public bool Gastar(int cantidad)
    {
        if (cantidad > puntos) return false;
        puntos -= cantidad;
        Actualizar();
        return true;
    }

    public void SumarEspecial(int cantidad = 1)
    {
        especiales += cantidad;
        Actualizar();
    }

    public bool GastarEspecial(int cantidad)
    {
        if (cantidad > especiales) return false;
        especiales -= cantidad;
        Actualizar();
        return true;
    }

    private void Actualizar()
    {
        if (texto != null) texto.text = prefijo + puntos;

        if (textoEspecial != null)
        {
            textoEspecial.gameObject.SetActive(especiales > 0);
            textoEspecial.text = prefijoEspecial + especiales;
        }
    }
}