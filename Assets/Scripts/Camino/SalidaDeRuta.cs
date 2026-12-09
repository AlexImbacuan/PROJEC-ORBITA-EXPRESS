using UnityEngine;

/// <summary>
/// Caja grande del corredor de vuelo (collider en "Is Trigger").
/// Salir de ella gasta una celda y devuelve al último punto de control,
/// igual que caer a un hueco en la montaña.
/// </summary>
[RequireComponent(typeof(Collider))]
public class SalidaDeRuta : MonoBehaviour
{
    [SerializeField] private string mensaje = "¡Te saliste de la ruta!";

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerExit(Collider otro)
    {
        if (GestorCamino.Instancia == null) return;

        bool esJugador = otro.GetComponentInParent<ConductorMoto>() != null
                         || otro.GetComponentInParent<ControladorMoto>() != null
                         || otro.GetComponentInParent<ControladorVuelo>() != null;
        if (!esJugador) return;

        GestorCamino.Instancia.NotificarSalida(mensaje);
    }
}
