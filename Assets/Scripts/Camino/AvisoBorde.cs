using UnityEngine;

/// <summary>
/// Avisa en el HUD cuando el jugador se acerca a las paredes del corredor
/// (el anillo de asteroides). Salirse sigue gastando una celda en SalidaDeRuta.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class AvisoBorde : MonoBehaviour
{
    [SerializeField] private string mensaje = "No salgas del camino o golpearás los asteroides";
    [Tooltip("Metros que faltan para la pared del anillo cuando aparece el aviso.")]
    [SerializeField] private float margen = 7f;

    private BoxCollider caja;
    private HUDCamino hud;
    private bool avisando;
    private int evaluadoEnFrame;
    private Transform evaluado;

    private void Awake()
    {
        caja = GetComponent<BoxCollider>();
    }

    private void Start()
    {
        hud = FindFirstObjectByType<HUDCamino>();
    }

    private void OnTriggerStay(Collider otro)
    {
        Transform origen = OrigenJugador(otro);
        if (origen == null) return;
        if (evaluado == origen && evaluadoEnFrame == Time.frameCount) return;
        evaluado = origen;
        evaluadoEnFrame = Time.frameCount;

        if (GestorCamino.Instancia == null || GestorCamino.Instancia.EstadoActual != GestorCamino.Estado.Jugando
            || GestorCamino.Instancia.EnLlegada)
        {
            Quitar();
            return;
        }

        Vector3 local = transform.InverseTransformPoint(origen.position) - caja.center;
        Vector3 mitad = caja.size * 0.5f;
        // Solo las paredes del tubo (X e Y). El largo del corredor no es el anillo.
        bool cerca = mitad.x - Mathf.Abs(local.x) <= margen || mitad.y - Mathf.Abs(local.y) <= margen;

        if (cerca == avisando) return;
        avisando = cerca;
        if (hud == null) hud = FindFirstObjectByType<HUDCamino>();
        if (hud != null) hud.FijarAviso(cerca ? mensaje : null);
    }

    private void OnTriggerExit(Collider otro)
    {
        if (OrigenJugador(otro) != null) Quitar();
    }

    private void Quitar()
    {
        if (!avisando) return;
        avisando = false;
        if (hud != null) hud.FijarAviso(null);
    }

    private static Transform OrigenJugador(Collider otro)
    {
        var vuelo = otro.GetComponentInParent<ControladorVuelo>();
        if (vuelo != null) return vuelo.transform;
        var moto = otro.GetComponentInParent<ControladorMoto>();
        if (moto != null) return moto.transform;
        var conductor = otro.GetComponentInParent<ConductorMoto>();
        return conductor != null ? conductor.transform : null;
    }
}
