using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public class FondoAbstracto : MonoBehaviour
{
    [SerializeField] private Camera cam;
    [SerializeField] private float distancia = 20f;   // por detrás de todo
    [SerializeField] private float margen = 1.05f;    // cubre un poco más que la pantalla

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
        if (cam == null) return;

        Transform ct = cam.transform;
        transform.position = ct.position + ct.forward * distancia;
        transform.rotation = ct.rotation;

        float alto = cam.orthographicSize * 2f * margen;
        transform.localScale = new Vector3(alto * cam.aspect, alto, 1f);

        rend.GetPropertyBlock(bloque);
        bloque.SetFloat("_Aspect", cam.aspect);
        rend.SetPropertyBlock(bloque);
    }
}