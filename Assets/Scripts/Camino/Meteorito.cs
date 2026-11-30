using UnityEngine;

/// <summary>
/// Roca del corredor. Gira y, si tiene deriva, se mece.
/// El Rigidbody es kinematic para que el choque contra la moto cuente en DetectorGolpes.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class Meteorito : MonoBehaviour
{
    [Tooltip("Cuánto se desplaza, en metros, en cada eje.")]
    [SerializeField] private Vector3 deriva = new Vector3(4f, 2f, 0f);
    [SerializeField] private float velocidad = 0.4f;
    [Tooltip("Grados por segundo en cada eje.")]
    [SerializeField] private Vector3 giro = new Vector3(12f, 28f, 6f);

    private Rigidbody cuerpo;
    private Vector3 origen;

    private void Awake()
    {
        cuerpo = GetComponent<Rigidbody>();
        cuerpo.isKinematic = true;
        cuerpo.useGravity = false;
        origen = transform.position;
    }

    private void FixedUpdate()
    {
        float t = Time.time * velocidad;
        Vector3 pos = origen + new Vector3(
            Mathf.Sin(t) * deriva.x,
            Mathf.Cos(t * 0.7f) * deriva.y,
            Mathf.Sin(t * 0.5f) * deriva.z);

        cuerpo.MovePosition(pos);
        cuerpo.MoveRotation(cuerpo.rotation * Quaternion.Euler(giro * Time.fixedDeltaTime));
    }
}
