using UnityEngine;

/// <summary>
/// Suena un aviso de mensaje al recoger los pedidos y al entregar cada uno.
/// Lo crea ArranqueJuego en los niveles de entregas; no hay que ponerlo en la escena.
/// </summary>
public class SonidosRuta : MonoBehaviour
{
    private GestorEntregas gestor;

    private void Start()
    {
        gestor = GestorEntregas.Instancia;
        if (gestor == null) return;

        gestor.PedidosRecogidos += AlRecoger;
        gestor.PedidoEntregado += AlEntregar;
    }

    private void OnDestroy()
    {
        if (gestor == null) return;
        gestor.PedidosRecogidos -= AlRecoger;
        gestor.PedidoEntregado -= AlEntregar;
    }

    private void AlRecoger() => AudioJuego.Aviso();
    private void AlEntregar(ResultadoEntrega _) => AudioJuego.Aviso();
}
