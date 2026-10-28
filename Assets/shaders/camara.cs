using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public class FondoAbstracto : MonoBehaviour
{
    [SerializeField] private Camera cam;
    [SerializeField] private float distancia = 20f;
    [SerializeField] private float margen = 1.05f;
    [SerializeField] private bool usarPaletaDeAjustes = true;

    private static readonly int IdOscuro = Shader.PropertyToID("_ColorOscuro");
    private static readonly int IdMedio = Shader.PropertyToID("_ColorMedio");
    private static readonly int IdBrillo = Shader.PropertyToID("_ColorBrillo");
    private static readonly int IdAcento = Shader.PropertyToID("_ColorAcento");
    private static readonly int IdAspect = Shader.PropertyToID("_Aspect");

    private Renderer rend;
    private MaterialPropertyBlock bloque;

    private void Awake()
    {
        rend = GetComponent<Renderer>();
        rend.sortingOrder = -1000;
        bloque = new MaterialPropertyBlock();
        if (cam == null) cam = Camera.main;
    }

    private void LateUpdate()
    {
        Ajustes.FondoOscuroEnUso = usarPaletaDeAjustes
    ? Ajustes.PaletaActual.fondoOscuro
    : rend.sharedMaterial.GetColor(IdOscuro);
        if (cam == null) return;

        Transform ct = cam.transform;
        transform.position = ct.position + ct.forward * distancia;
        transform.rotation = ct.rotation;

        float alto = cam.orthographicSize * 2f * margen;
        transform.localScale = new Vector3(alto * cam.aspect, alto, 1f);

        rend.GetPropertyBlock(bloque);
        bloque.SetFloat(IdAspect, cam.aspect);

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
}