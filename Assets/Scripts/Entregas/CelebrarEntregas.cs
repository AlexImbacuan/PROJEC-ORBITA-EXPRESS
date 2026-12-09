using System.Collections;
using UnityEngine;

/// <summary>
/// Celebra cada entrega con unos fuegos artificiales pequeños sobre la casa del cliente,
/// y la recogida de pedidos con un destello. Va junto al GestorEntregas.
/// </summary>
public class CelebrarEntregas : MonoBehaviour
{
    [Tooltip("Material de partícula aditivo (brilla).")]
    [SerializeField] private Material materialChispa;
    [SerializeField] private AudioClip sonidoEstallido;
    [SerializeField] private float alturaFuegos = 9f;

    private GestorEntregas gestor;
    private AudioSource fuente;

    private void Start()
    {
        gestor = GestorEntregas.Instancia;
        if (gestor == null) { enabled = false; return; }

        fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.spatialBlend = 0f;

        gestor.PedidoEntregado += AlEntregar;
        gestor.PedidosRecogidos += AlRecoger;
    }

    private void OnDestroy()
    {
        if (gestor == null) return;
        gestor.PedidoEntregado -= AlEntregar;
        gestor.PedidosRecogidos -= AlRecoger;
    }

    private void AlRecoger()
    {
        var recogida = FindAnyObjectByType<PuntoRecogida>();
        if (recogida != null)
            EfectosEntrega.Estallido(recogida.transform.position + Vector3.up * 4f, EfectosEntrega.ColoresEmpresa[0], materialChispa, 0.6f);
        AudioJuego.Aviso();
    }

    private void AlEntregar(ResultadoEntrega resultado) => StartCoroutine(Fuegos(resultado.posicion));

    private IEnumerator Fuegos(Vector3 posicion)
    {
        for (int i = 0; i < 3; i++)
        {
            Vector3 centro = posicion + new Vector3(Random.Range(-4f, 4f), alturaFuegos + Random.Range(-1f, 2f), Random.Range(-4f, 4f));
            EfectosEntrega.Estallido(centro, EfectosEntrega.ColoresEmpresa[(i + 1) % EfectosEntrega.ColoresEmpresa.Length], materialChispa, 0.8f);
            if (sonidoEstallido != null) fuente.PlayOneShot(sonidoEstallido, 0.7f);
            yield return new WaitForSeconds(Random.Range(0.25f, 0.45f));
        }
    }
}
