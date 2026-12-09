using UnityEngine;

/// <summary>
/// El anillo de meteoritos se desplaza a izquierda y derecha, y también arriba y abajo.
/// El corredor se mueve con él: si el jugador se queda recto, el anillo lo alcanza.
/// <see cref="Desplazamiento"/> y <see cref="DesplazamientoVertical"/> los usan los obstáculos,
/// las naves y las nebulosas para no quedarse atrás.
/// </summary>
[DefaultExecutionOrder(-20)]
public class AnilloOscilante : MonoBehaviour
{
    /// <summary>Metros a la derecha del centro en este instante. Negativo es a la izquierda.</summary>
    public static float Desplazamiento { get; private set; }
    /// <summary>Metros por encima del centro en este instante. Negativo es por debajo.</summary>
    public static float DesplazamientoVertical { get; private set; }

    [Tooltip("Metros a cada lado del centro.")]
    [SerializeField] private float amplitud = 15f;
    [Tooltip("Segundos de un ciclo completo, de un lado al otro y de vuelta.")]
    [SerializeField] private float periodo = 13f;
    [Tooltip("Metros hacia arriba y hacia abajo.")]
    [SerializeField] private float amplitudVertical = 15f;
    [Tooltip("Segundos de un ciclo completo de subida y bajada. Distinto al lateral para que no repita la misma diagonal.")]
    [SerializeField] private float periodoVertical = 17f;

    [Tooltip("Las rocas del anillo tienen choque: rozarlas cuenta como golpe.")]
    [SerializeField] private bool rocasChocables = true;
    [Tooltip("Tamaño del choque de cada roca respecto a su tamaño visible (menor = más permisivo).")]
    [Range(0.3f, 1f)] [SerializeField] private float tamanoChoque = 0.7f;

    private Vector3 origenAnillo;
    private Rigidbody cuerpo;
    private Transform corredor;
    private Vector3 origenCorredor;
    private float reloj;

    private void Awake()
    {
        origenAnillo = transform.position;
        if (rocasChocables) PonerChoques();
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
            DesplazamientoVertical = 0f;
            return;
        }

        reloj += Time.fixedDeltaTime;
        float ciclo = periodo > 0.1f ? periodo : 0.1f;
        float cicloVertical = periodoVertical > 0.1f ? periodoVertical : 0.1f;
        float lado = Mathf.Sin(reloj * (Mathf.PI * 2f / ciclo)) * amplitud;
        float alto = Mathf.Sin(reloj * (Mathf.PI * 2f / cicloVertical)) * amplitudVertical;
        Desplazamiento = lado;
        DesplazamientoVertical = alto;

        Vector3 vaiven = new Vector3(lado, alto, 0f);
        if (cuerpo != null) cuerpo.MovePosition(origenAnillo + vaiven);
        else transform.position = origenAnillo + vaiven;
        if (corredor != null)
            corredor.position = origenCorredor + vaiven;
    }

    /// <summary>
    /// Una esfera de choque por roca y un Rigidbody cinemático en el anillo,
    /// para que se mueva junto con sus choques sin costo extra.
    /// </summary>
    private void PonerChoques()
    {
        foreach (MeshFilter filtro in GetComponentsInChildren<MeshFilter>())
        {
            if (filtro.sharedMesh == null || filtro.GetComponent<Collider>() != null) continue;
            var esfera = filtro.gameObject.AddComponent<SphereCollider>();
            Bounds b = filtro.sharedMesh.bounds;
            esfera.center = b.center;
            esfera.radius = Mathf.Min(b.extents.x, b.extents.y, b.extents.z) * tamanoChoque
                            + (Mathf.Max(b.extents.x, b.extents.y, b.extents.z) - Mathf.Min(b.extents.x, b.extents.y, b.extents.z)) * 0.25f * tamanoChoque;
        }
        cuerpo = GetComponent<Rigidbody>();
        if (cuerpo == null) cuerpo = gameObject.AddComponent<Rigidbody>();
        cuerpo.isKinematic = true;
        cuerpo.useGravity = false;
        cuerpo.interpolation = RigidbodyInterpolation.Interpolate;
    }
}
