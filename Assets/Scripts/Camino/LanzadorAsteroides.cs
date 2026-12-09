using UnityEngine;

/// <summary>
/// Lanza bolas de fuego (asteroides en llamas) hacia donde va a estar el jugador, desde distintos lados:
/// de frente, de la izquierda, de la derecha, de arriba y de abajo. Dejan una estela de fuego para verlas venir.
/// Se pueden romper de un disparo o esquivar. Si chocan, cuentan como golpe
/// (y en el espacio tumban al repartidor de la moto). Va junto al GestorCamino del nivel del espacio.
/// </summary>
public class LanzadorAsteroides : MonoBehaviour
{
    [Tooltip("Asteroide de la escena que se copia (con AsteroideRompible).")]
    [SerializeField] private AsteroideRompible plantilla;
    [Tooltip("Material aditivo para el fuego (brilla).")]
    [SerializeField] private Material materialFuego;
    [Tooltip("Segundos entre lanzamientos (mínimo y máximo).")]
    [SerializeField] private Vector2 intervalo = new Vector2(1.8f, 3.2f);
    [Tooltip("Probabilidad de que salgan dos a la vez.")]
    [Range(0f, 1f)] [SerializeField] private float probabilidadDoble = 0.3f;
    [Tooltip("Segundos de gracia al empezar el nivel antes del primero.")]
    [SerializeField] private float esperaInicial = 5f;
    [Tooltip("Distancia desde la que salen (m).")]
    [SerializeField] private float distancia = 60f;
    [Tooltip("Segundos que tardan en llegar al jugador.")]
    [SerializeField] private float tiempoLlegada = 3f;
    [SerializeField] private float escala = 1.4f;

    private ControladorMoto moto;
    private Rigidbody rbMoto;
    private float siguiente;
    private bool avisado;
    private int ultimoLado = -1;

    private void Start()
    {
        moto = FindAnyObjectByType<ControladorMoto>();
        rbMoto = moto != null ? moto.GetComponent<Rigidbody>() : null;
        siguiente = esperaInicial;
    }

    private void Update()
    {
        GestorCamino gestor = GestorCamino.Instancia;
        if (plantilla == null || moto == null || gestor == null) return;
        if (gestor.EnEspera || gestor.EstadoActual != GestorCamino.Estado.Jugando || !moto.ControlActivo) return;

        siguiente -= Time.deltaTime;
        if (siguiente > 0f) return;
        siguiente = Random.Range(intervalo.x, intervalo.y);

        Lanzar();
        if (Random.value < probabilidadDoble) Lanzar();

        if (!avisado)
        {
            avisado = true;
            gestor.Avisar("¡Bolas de fuego! Esquívalas o dispárales");
        }
    }

    private void Lanzar()
    {
        Transform t = moto.transform;
        Vector3 velocidadMoto = rbMoto != null ? rbMoto.linearVelocity : Vector3.zero;
        Vector3 adelante = Vector3.ProjectOnPlane(t.forward, Vector3.up).normalized;
        if (adelante.sqrMagnitude < 0.01f) adelante = Vector3.forward;
        Vector3 derecha = Vector3.Cross(Vector3.up, adelante);

        // Elige un lado distinto al anterior: frente, izquierda, derecha, arriba o abajo.
        int lado = Random.Range(0, 5);
        if (lado == ultimoLado) lado = (lado + 1 + Random.Range(0, 4)) % 5;
        ultimoLado = lado;

        Vector3 destino = t.position + velocidadMoto * tiempoLlegada;
        Vector3 desde;
        switch (lado)
        {
            case 1: desde = destino - derecha * distancia + adelante * Random.Range(5f, 20f) + Vector3.up * Random.Range(-6f, 6f); break;
            case 2: desde = destino + derecha * distancia + adelante * Random.Range(5f, 20f) + Vector3.up * Random.Range(-6f, 6f); break;
            case 3: desde = destino + Vector3.up * distancia * 0.8f + adelante * Random.Range(10f, 25f) + derecha * Random.Range(-8f, 8f); break;
            case 4: desde = destino - Vector3.up * distancia * 0.8f + adelante * Random.Range(10f, 25f) + derecha * Random.Range(-8f, 8f); break;
            default: desde = destino + adelante * distancia + derecha * Random.Range(-12f, 12f) + Vector3.up * Random.Range(-6f, 6f); break;
        }
        // Un poco de puntería imperfecta para que se puedan esquivar.
        destino += Random.insideUnitSphere * 1.5f;

        var asteroide = Instantiate(plantilla, desde, Random.rotation);
        asteroide.name = "Bola_Fuego";
        // Tamaños variados: algunas bolas de fuego son enormes.
        float tam = Random.value < 0.25f ? escala * Random.Range(1.8f, 2.4f) : escala * Random.Range(0.9f, 1.3f);
        asteroide.transform.localScale = Vector3.one * tam;
        asteroide.gameObject.SetActive(true);
        asteroide.Lanzar((destino - desde) / tiempoLlegada, tiempoLlegada + 3f);
        PintarDeFuego(asteroide.gameObject);
    }

    /// <summary>Roca al rojo vivo, con luz naranja y una estela de llamas detrás.</summary>
    private void PintarDeFuego(GameObject roca)
    {
        var rend = roca.GetComponent<Renderer>();
        if (rend != null)
        {
            Material m = rend.material; // copia propia
            m.SetColor("_BaseColor", new Color(0.35f, 0.12f, 0.05f));
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", new Color(1f, 0.35f, 0.05f) * 2.2f);
        }

        var luz = new GameObject("Brillo").AddComponent<Light>();
        luz.transform.SetParent(roca.transform, false);
        luz.type = LightType.Point;
        luz.color = new Color(1f, 0.5f, 0.15f);
        luz.range = 16f;
        luz.intensity = 7f;
        luz.shadows = LightShadows.None;

        var fuego = new GameObject("Fuego");
        fuego.transform.SetParent(roca.transform, false);
        var ps = fuego.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var principal = ps.main;
        principal.loop = true;
        principal.simulationSpace = ParticleSystemSimulationSpace.World; // la estela queda atrás
        principal.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
        principal.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 1.2f);
        principal.startSize = new ParticleSystem.MinMaxCurve(1.6f * escala, 3f * escala);
        principal.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        principal.maxParticles = 300;

        var emision = ps.emission;
        emision.rateOverTime = 0f;
        emision.rateOverDistance = 3f;

        var forma = ps.shape;
        forma.shapeType = ParticleSystemShapeType.Sphere;
        forma.radius = 0.5f;

        var colorVida = ps.colorOverLifetime;
        colorVida.enabled = true;
        var degradado = new Gradient();
        degradado.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1f, 0.95f, 0.6f), 0f),
                new GradientColorKey(new Color(1f, 0.55f, 0.1f), 0.3f),
                new GradientColorKey(new Color(0.8f, 0.15f, 0.05f), 0.7f),
                new GradientColorKey(new Color(0.2f, 0.05f, 0.05f), 1f)
            },
            new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.7f, 0.4f), new GradientAlphaKey(0f, 1f) });
        colorVida.color = degradado;

        var tamVida = ps.sizeOverLifetime;
        tamVida.enabled = true;
        tamVida.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.2f));

        var render = fuego.GetComponent<ParticleSystemRenderer>();
        if (materialFuego != null) render.sharedMaterial = materialFuego;
        ps.Play();
    }
}
