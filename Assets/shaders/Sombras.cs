using System.Collections.Generic;
using UnityEngine;

public class SombraProyectada : MonoBehaviour
{
    [Header("Aspecto")]
    [SerializeField] private Color colorSombra = new Color(0f, 0f, 0f, 0.4f);
    [SerializeField] private float escala = 1f;
    [SerializeField] private int ordenDibujo = -500;   // fondo = -1000, humo = 500+

    [Header("Proyección")]
    [SerializeField] private Vector2 direccion = new Vector2(0.6f, -0.8f);
    [SerializeField] private float distanciaBase = 0.25f;   // separación fija
    [SerializeField] private float factorRadial = 0.1f;     // separación extra según lo lejos que esté del centro

    private class Par
    {
        public SpriteRenderer origen;
        public SpriteRenderer sombra;
    }

    private static Transform contenedor;
    private readonly List<Par> pares = new List<Par>();
    private Camera cam;
    private Vector2 dirNormalizada;

    private void Awake()
    {
        if (contenedor == null) contenedor = new GameObject("Sombras").transform;

        dirNormalizada = direccion.sqrMagnitude > 0.0001f ? direccion.normalized : Vector2.down;
        int capa = SortingLayer.NameToID("Default");

        foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>(true))
        {
            GameObject go = new GameObject("Sombra");
            go.transform.SetParent(contenedor, false);

            SpriteRenderer s = go.AddComponent<SpriteRenderer>();
            s.sortingLayerID = capa;
            s.sortingOrder = ordenDibujo;
            s.color = colorSombra;

            pares.Add(new Par { origen = sr, sombra = s });
        }
    }

    private void OnEnable()
    {
        foreach (Par p in pares)
            if (p.sombra != null) p.sombra.gameObject.SetActive(true);
    }

    private void OnDisable()
    {
        foreach (Par p in pares)
            if (p.sombra != null) p.sombra.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        foreach (Par p in pares)
            if (p.sombra != null) Destroy(p.sombra.gameObject);
    }

    private void LateUpdate()
    {
        if (cam == null) cam = Camera.main;
        Vector2 centro = cam != null ? (Vector2)cam.transform.position : Vector2.zero;

        foreach (Par p in pares)
        {
            if (p.origen == null || p.sombra == null) continue;

            bool visible = p.origen.enabled && p.origen.sprite != null && p.origen.gameObject.activeInHierarchy;
            if (p.sombra.enabled != visible) p.sombra.enabled = visible;
            if (!visible) continue;

            Transform o = p.origen.transform;
            Vector2 pos = o.position;
            Vector2 desplazamiento = dirNormalizada * distanciaBase + (pos - centro) * factorRadial;

            p.sombra.sprite = p.origen.sprite;
            p.sombra.flipX = p.origen.flipX;
            p.sombra.flipY = p.origen.flipY;
            p.sombra.color = colorSombra;

            Transform t = p.sombra.transform;
            t.position = new Vector3(pos.x + desplazamiento.x, pos.y + desplazamiento.y, o.position.z);
            t.rotation = o.rotation;
            t.localScale = o.lossyScale * escala;
        }
    }
}