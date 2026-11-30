using UnityEngine;

/// <summary>
/// El anillo de meteoritos se desplaza a izquierda y derecha.
/// El corredor se mueve con él: si el jugador se queda recto, el anillo lo alcanza.
/// <see cref="Desplazamiento"/> lo usan los obstáculos y las nebulosas para no quedarse atrás.
/// </summary>
[DefaultExecutionOrder(-20)]
public class AnilloOscilante : MonoBehaviour
{
    /// <summary>Metros a la derecha del centro en este instante. Negativo es a la izquierda.</summary>
    public static float Desplazamiento { get; private set; }
    [Tooltip("Metros a cada lado del centro.")]
    [SerializeField] private float amplitud = 15f;
    [Tooltip("Segundos de un ciclo completo, de un lado al otro y de vuelta.")]
    [SerializeField] private float periodo = 13f;

    private Vector3 origenAnillo;
    private Transform corredor;
    private Vector3 origenCorredor;
    private float reloj;

    private void Awake()
    {
        origenAnillo = transform.position;
        var salida = FindFirstObjectByType<SalidaDeRuta>();
        if (salida == null) return;
        corredor = salida.transform;
        origenCorredor = corredor.position;
    }

    private void FixedUpdate()
    {
        if (GestorCamino.Instancia != null && GestorCamino.Instancia.EnEspera)
        {
            Desplazamiento = 0f;
            return;
        }

        reloj += Time.fixedDeltaTime;
        float ciclo = periodo > 0.1f ? periodo : 0.1f;
        float lado = Mathf.Sin(reloj * (Mathf.PI * 2f / ciclo)) * amplitud;
        Desplazamiento = lado;

        transform.position = origenAnillo + Vector3.right * lado;
        if (corredor != null)
            corredor.position = origenCorredor + Vector3.right * lado;
    }
}
