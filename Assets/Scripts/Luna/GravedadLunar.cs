using System.Collections;
using UnityEngine;

/// <summary>
/// Pone la gravedad de la luna mientras dure esta escena y la devuelve al salir.
/// El salto de la moto (ControladorMoto) usa Physics.gravity, así que no hay que tocarlo:
/// la altura del salto se mantiene y el tiempo en el aire crece.
/// Ojo: el repartidor a pie tiene su propia gravedad (ControladorRepartidor.gravedad),
/// que se ajusta en la escena, no aquí.
/// También muestra el mensaje inicial del Jefe. Hay uno por escena.
/// </summary>
[DefaultExecutionOrder(-100)]
public class GravedadLunar : MonoBehaviour
{
    [Tooltip("Fracción de la gravedad de la Tierra (1 = 9,81 m/s²). La Luna real es 0,17; se usa más para que sea manejable.")]
    [Range(0.1f, 1f)] [SerializeField] private float fraccionGravedad = 0.37f;

    [Header("Mensaje del Jefe")]
    [TextArea(2, 4)]
    [SerializeField] private string mensajeInicial =
        "Jefe: ¡Gravedad baja! En el aire, W y S inclinan la moto. Aterriza plano o la pizza se arruina";
    [Tooltip("Segundos tras empezar antes de mostrar el mensaje, para no pisar el aviso de recogida.")]
    [SerializeField] private float retrasoMensaje = 4f;

    private Vector3 gravedadOriginal;
    private Vector3 gravedadLunar;
    private bool aplicada;

    /// <summary>Gravedad aplicada en m/s² (positiva), para que otros scripts puedan consultarla.</summary>
    public float GravedadActual => 9.81f * fraccionGravedad;

    private void Awake()
    {
        gravedadOriginal = Physics.gravity;
        gravedadLunar = Vector3.down * (9.81f * fraccionGravedad);
        Physics.gravity = gravedadLunar;
        aplicada = true;
    }

    private IEnumerator Start()
    {
        if (string.IsNullOrEmpty(mensajeInicial)) yield break;

        yield return new WaitForSeconds(retrasoMensaje);
        if (GestorEntregas.Instancia != null)
            GestorEntregas.Instancia.Mostrar(mensajeInicial);
    }

    private void OnDestroy()
    {
        // Solo se devuelve si nadie más la cambió, para no pisar a otra escena.
        if (aplicada && Mathf.Approximately(Physics.gravity.y, gravedadLunar.y))
            Physics.gravity = gravedadOriginal;
    }
}
