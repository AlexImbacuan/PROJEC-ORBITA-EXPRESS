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
    [Tooltip("Asteroide gigante y sólido: los disparos no lo rompen y hay que esquivarlo.")]
    [SerializeField] private bool indestructible;
    [Tooltip("Material aditivo para la explosión al romperse (opcional).")]
    [SerializeField] private Material materialExplosion;

    public bool Indestructible => indestructible;

    private Fracture fractura;
    private Rigidbody cuerpo;
    private Vector3 origen;
    private float reloj;
    private bool roto;
    private bool lanzado;
    private Vector3 velocidadLanzado;

    /// <summary>Lo convierte en un asteroide que vuela en línea recta (hacia el jugador) y desaparece solo.</summary>
    public void Lanzar(Vector3 velocidadLineal, float vida)
    {
        lanzado = true;
        velocidadLanzado = velocidadLineal;
        Destroy(gameObject, vida);
    }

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
        if (lanzado)
        {
            cuerpo.MovePosition(cuerpo.position + velocidadLanzado * Time.fixedDeltaTime);
            cuerpo.MoveRotation(cuerpo.rotation * Quaternion.Euler(giro * 3f * Time.fixedDeltaTime));
            return;
        }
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
        if (indestructible)
        {
            // Sólido: no se rompe, pero el golpe cuenta.
            if (GestorCamino.Instancia != null) GestorCamino.Instancia.NotificarGolpe("¡Chocaste con un asteroide gigante!");
            return;
        }
        Romper(true);
    }

    /// <summary>Un disparo lo parte sin gastar celda de energía (los gigantes no se rompen).</summary>
    public void DestruirPorDisparo()
    {
        if (indestructible)
        {
            EfectosEntrega.Estallido(transform.position, new Color(0.7f, 0.7f, 0.75f), materialExplosion, 0.3f);
            return;
        }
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
        // Explosión visible (los trozos del paquete pueden no tener malla).
        EfectosEntrega.Estallido(transform.position, new Color(1f, 0.55f, 0.15f), materialExplosion, 0.7f);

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
