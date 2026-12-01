using UnityEngine;

/// <summary>
/// Asteroide del camino. Al chocar con la moto se parte y gasta una celda.
/// Los trozos flotan un momento y no vuelven a golpear.
/// </summary>
public class AsteroideRompible : MonoBehaviour
{
    [Tooltip("Cuánto se desplaza, en metros, en cada eje.")]
    [SerializeField] private Vector3 deriva = new Vector3(2.5f, 1.2f, 0f);
    [SerializeField] private float velocidad = 0.35f;
    [Tooltip("Grados por segundo en cada eje.")]
    [SerializeField] private Vector3 giro = new Vector3(8f, 18f, 4f);
    [SerializeField] private float impulso = 3.5f;
    [SerializeField] private float vidaTrozos = 4.5f;

    private Fracture fractura;
    private Rigidbody cuerpo;
    private Vector3 origen;
    private float reloj;
    private bool roto;

    private void Awake()
    {
        fractura = GetComponent<Fracture>();
        cuerpo = GetComponent<Rigidbody>();
        if (cuerpo == null) cuerpo = gameObject.AddComponent<Rigidbody>();
        cuerpo.isKinematic = true;
        cuerpo.useGravity = false;
        cuerpo.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        origen = transform.position;
    }

    private void FixedUpdate()
    {
        if (roto || cuerpo == null) return;
        if (GestorCamino.Instancia != null && GestorCamino.Instancia.EnEspera) return;
        reloj += Time.fixedDeltaTime;
        float t = reloj * velocidad + origen.z * 0.17f;
        // Cruza el carril por su cuenta, y además sigue al anillo para no dejar el túnel vacío.
        float fase = origen.z * 0.13f + origen.x * 0.05f;
        float localX = Mathf.Clamp(origen.x + Mathf.Sin(reloj * 0.9f + fase) * 6f, -13.5f, 13.5f);
        Vector3 pos = new Vector3(
            localX + AnilloOscilante.Desplazamiento,
            origen.y + Mathf.Cos(t * 0.7f) * deriva.y + AnilloOscilante.DesplazamientoVertical,
            origen.z + Mathf.Sin(t * 0.5f) * deriva.z);
        cuerpo.MovePosition(pos);
        cuerpo.MoveRotation(cuerpo.rotation * Quaternion.Euler(giro * Time.fixedDeltaTime));
    }

    private void OnCollisionEnter(Collision choque)
    {
        if (roto || !EsJugador(choque.collider)) return;
        Romper(true);
    }

    /// <summary>Un disparo lo parte sin gastar celda de energía.</summary>
    public void DestruirPorDisparo()
    {
        Romper(false);
    }

    private void Romper(bool gastarCelda)
    {
        if (roto) return;
        roto = true;
        if (gastarCelda && GestorCamino.Instancia != null)
            GestorCamino.Instancia.NotificarGolpe("¡Asteroide!");
        if (SonidosNivel.Instancia != null)
            SonidosNivel.Instancia.ReproducirExplosion();

        if (fractura != null && fractura.fractured != null)
        {
            GameObject trozos = Instantiate(fractura.fractured, transform.position, transform.rotation);
            trozos.transform.localScale = transform.lossyScale;
            Vector3 centro = transform.position;
            foreach (Rigidbody rb in trozos.GetComponentsInChildren<Rigidbody>())
            {
                rb.useGravity = false;
                Vector3 dir = rb.transform.position - centro;
                if (dir.sqrMagnitude < 0.0001f) dir = Random.onUnitSphere;
                rb.linearVelocity = dir.normalized * impulso;
                rb.angularVelocity = Random.insideUnitSphere * 2.5f;
            }
            foreach (Collider col in trozos.GetComponentsInChildren<Collider>())
                col.enabled = false;
            Destroy(trozos, vidaTrozos);
        }

        Destroy(gameObject);
    }

    private static bool EsJugador(Collider otro)
    {
        return otro.GetComponentInParent<ControladorVuelo>() != null
               || otro.GetComponentInParent<ControladorMoto>() != null
               || otro.GetComponentInParent<ConductorMoto>() != null;
    }
}
