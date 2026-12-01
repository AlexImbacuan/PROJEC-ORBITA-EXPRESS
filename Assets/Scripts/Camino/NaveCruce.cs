using UnityEngine;

/// <summary>
/// Nave que cruza el carril de ida y vuelta.
/// El Rigidbody es kinematic: si embiste a la moto, el golpe cuenta.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class NaveCruce : MonoBehaviour
{
    [Tooltip("Distancia a cada lado del punto de origen, en metros.")]
    [SerializeField] private float amplitud = 14f;
    [Tooltip("Metros por segundo del recorrido completo de ida.")]
    [SerializeField] private float velocidad = 9f;
    [Tooltip("Cruza de izquierda a derecha. Si se desactiva, sube y baja.")]
    [SerializeField] private bool cruzarEnHorizontal = true;

    private Rigidbody cuerpo;
    private Vector3 origen;
    private float reloj;
    private int disparosRecibidos;
    private bool destruida;

    [Tooltip("Disparos que hacen falta para destruirla.")]
    [SerializeField] private int disparosParaDestruir = 2;

    private void Awake()
    {
        cuerpo = GetComponent<Rigidbody>();
        cuerpo.isKinematic = true;
        cuerpo.useGravity = false;
        origen = transform.position;
    }

    private void FixedUpdate()
    {
        if (destruida || (GestorCamino.Instancia != null && GestorCamino.Instancia.EnEspera)) return;

        float recorrido = amplitud * 2f;
        float antes = Mathf.PingPong(reloj * velocidad, recorrido) - amplitud;
        reloj += Time.fixedDeltaTime;
        float ahora = Mathf.PingPong(reloj * velocidad, recorrido) - amplitud;

        Vector3 eje = cruzarEnHorizontal ? Vector3.right : Vector3.up;
        Vector3 destino = origen + eje * ahora + Vector3.up * AnilloOscilante.DesplazamientoVertical;

        float sentido = ahora - antes;
        if (Mathf.Abs(sentido) < 0.0001f) sentido = 1f;
        sentido = Mathf.Sign(sentido);

        // LookRotation no acepta mirar hacia arriba si el segundo eje también es arriba.
        Vector3 mirar = cruzarEnHorizontal ? Vector3.right * sentido : Vector3.up * sentido;
        Vector3 arriba = cruzarEnHorizontal ? Vector3.up : Vector3.forward;

        cuerpo.MovePosition(destino);
        cuerpo.MoveRotation(Quaternion.LookRotation(mirar, arriba));
    }

    /// <summary>Cada disparo suena como un golpe. Al segundo, la nave desaparece.</summary>
    public void RecibirDisparo()
    {
        if (destruida) return;
        if (SonidosNivel.Instancia != null)
            SonidosNivel.Instancia.ReproducirGolpe();

        disparosRecibidos++;
        if (disparosRecibidos < disparosParaDestruir) return;

        destruida = true;
        foreach (var col in GetComponentsInChildren<Collider>())
            col.enabled = false;
        Destroy(gameObject);
    }
}
