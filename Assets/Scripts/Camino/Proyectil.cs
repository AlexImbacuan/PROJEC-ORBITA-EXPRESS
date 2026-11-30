using UnityEngine;

/// <summary>
/// Esfera rápida. Al tocar un asteroide lo parte; una nave recibe un impacto.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class Proyectil : MonoBehaviour
{
    [SerializeField] private float vida = 2.5f;

    private bool gastado;

    private void Awake()
    {
        var cuerpo = GetComponent<Rigidbody>();
        cuerpo.useGravity = false;
        cuerpo.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        cuerpo.interpolation = RigidbodyInterpolation.Interpolate;
    }

    private void Start()
    {
        Destroy(gameObject, vida);
    }

    public void Lanzar(Vector3 velocidad, Collider[] ignorar)
    {
        var cuerpo = GetComponent<Rigidbody>();
        cuerpo.linearVelocity = velocidad;

        var propio = GetComponent<Collider>();
        if (propio == null || ignorar == null) return;
        foreach (var otro in ignorar)
        {
            if (otro != null) Physics.IgnoreCollision(propio, otro);
        }
    }

    private void OnCollisionEnter(Collision choque)
    {
        if (gastado) return;
        if (choque.collider.GetComponentInParent<ControladorVuelo>() != null) return;

        var asteroide = choque.collider.GetComponentInParent<AsteroideRompible>();
        if (asteroide != null)
        {
            gastado = true;
            asteroide.DestruirPorDisparo();
            Destroy(gameObject);
            return;
        }

        var nave = choque.collider.GetComponentInParent<NaveCruce>();
        if (nave != null)
        {
            gastado = true;
            nave.RecibirDisparo();
            Destroy(gameObject);
        }
    }
}
