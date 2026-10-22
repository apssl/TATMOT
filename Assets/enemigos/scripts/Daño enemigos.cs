using UnityEngine;

public class DanoPorContacto : MonoBehaviour
{
    public enum Tipo { Continuo, Golpe }

    [SerializeField] private Tipo tipo = Tipo.Continuo;

    [Header("Continuo (enemigo 1)")]
    [SerializeField] private float danoPorSegundo = 15f;

    [Header("Golpe (enemigo DVD)")]
    [SerializeField] private float danoGolpe = 25f;

    private void OnCollisionStay2D(Collision2D c) => Aplicar(c.collider);
    private void OnTriggerStay2D(Collider2D c) => Aplicar(c);

    private void Aplicar(Collider2D otro)
    {
        SaludJugador salud = otro.GetComponentInParent<SaludJugador>();
        if (salud == null) return;

        if (tipo == Tipo.Continuo)
            salud.RecibirDanoContinuo(danoPorSegundo * Time.deltaTime);
        else
            salud.RecibirGolpe(danoGolpe);
    }
}