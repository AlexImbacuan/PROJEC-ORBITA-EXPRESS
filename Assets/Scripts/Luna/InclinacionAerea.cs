using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Va en la moto. En el aire, W baja el morro y S lo sube, para poder nivelarla antes de aterrizar.
/// ControladorMoto la endereza sola hacia la vertical del mundo; este empuje es más fuerte
/// y se lo gana cuando el jugador lo pide. En el suelo no hace nada.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(ControladorMoto))]
public class InclinacionAerea : MonoBehaviour
{
    [Tooltip("Aceleración angular al inclinar, en rad/s². Más alto = responde más rápido.")]
    [SerializeField] private float fuerzaInclinacion = 7f;
    [Tooltip("No se sigue inclinando más allá de estos grados respecto a la horizontal.")]
    [SerializeField] private float inclinacionMaxima = 60f;

    private Rigidbody rb;
    private ControladorMoto moto;
    private InputAction accionMover;
    private float entradaVertical;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        moto = GetComponent<ControladorMoto>();
        accionMover = InputSystem.actions.FindAction("Player/Move");
    }

    private void Update()
    {
        entradaVertical = moto.ControlActivo && accionMover != null
            ? accionMover.ReadValue<Vector2>().y
            : 0f;
    }

    private void FixedUpdate()
    {
        if (moto.EnSuelo || Mathf.Abs(entradaVertical) < 0.1f) return;

        // Cabeceo actual: positivo = morro arriba.
        float cabeceo = Mathf.Asin(Mathf.Clamp(transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg;
        if (entradaVertical > 0f && cabeceo < -inclinacionMaxima) return;
        if (entradaVertical < 0f && cabeceo > inclinacionMaxima) return;

        // En Unity, girar sobre el eje derecho en positivo baja el morro: W (+) lo baja, S (-) lo sube.
        rb.AddTorque(transform.right * (entradaVertical * fuerzaInclinacion), ForceMode.Acceleration);
    }
}
