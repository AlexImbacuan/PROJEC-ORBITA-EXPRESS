using System.Collections;
using UnityEngine;

/// <summary>
/// Hace que la meta (la casa del cliente) se reconozca de lejos y celebre la llegada:
/// - Una pizza gigante flota, gira y brilla sobre la casa (se arma con primitivas).
/// - Al ganar el nivel salen fuegos artificiales con los colores de Órbita Express
///   y el cliente celebra (ClienteMeta).
/// Va en el objeto raíz de la meta (Meta_Cliente).
/// </summary>
public class MetaEntrega : MonoBehaviour
{
    [Header("Pizza flotante")]
    [Tooltip("Posición de la pizza respecto a la meta.")]
    [SerializeField] private Vector3 posicionPizza = new Vector3(0f, 9.5f, 12f);
    [SerializeField] private float diametroPizza = 3.2f;
    [Tooltip("Inclinación hacia el camino, para que se vea la cara de la pizza al acercarse.")]
    [SerializeField] private float inclinacion = 55f;
    [SerializeField] private float velocidadGiro = 45f;
    [SerializeField] private float amplitudFlote = 0.35f;
    [SerializeField] private float intensidadBrillo = 6f;

    [Header("Fuegos artificiales")]
    [Tooltip("Material de partícula aditivo (brilla).")]
    [SerializeField] private Material materialChispa;
    [SerializeField] private int estallidos = 6;
    [SerializeField] private float duracionFuegos = 3f;
    [Tooltip("Sonido de cada estallido (opcional).")]
    [SerializeField] private AudioClip sonidoEstallido;

    [Header("Cliente")]
    [SerializeField] private ClienteMeta cliente;

    private static readonly Color[] ColoresEmpresa =
    {
        new Color(1f, 0.55f, 0.1f),    // naranja
        new Color(1f, 0.82f, 0.25f),   // dorado
        new Color(0.35f, 0.65f, 1f),   // azul
        new Color(1f, 1f, 1f)          // blanco
    };

    private Transform pizza;
    private Transform pivoteGiro;
    private Light brillo;
    private AudioSource fuente;
    private bool celebrando;

    private void Start()
    {
        CrearPizza();

        fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.spatialBlend = 0.5f;
        fuente.maxDistance = 80f;

        if (GestorCamino.Instancia != null) GestorCamino.Instancia.NivelTerminado += AlTerminar;
    }

    private void OnDestroy()
    {
        if (GestorCamino.Instancia != null) GestorCamino.Instancia.NivelTerminado -= AlTerminar;
    }

    private void Update()
    {
        if (pizza == null) return;
        float t = Time.time;
        pizza.localPosition = posicionPizza + Vector3.up * (Mathf.Sin(t * 1.6f) * amplitudFlote);
        pivoteGiro.localRotation = Quaternion.Euler(0f, t * velocidadGiro * (celebrando ? 4f : 1f), 0f);
        if (brillo != null) brillo.intensity = intensidadBrillo * (0.85f + 0.15f * Mathf.Sin(t * 3f));
    }

    private void AlTerminar(bool gano)
    {
        if (!gano) return;
        celebrando = true;
        if (cliente != null) cliente.Celebrar();
        StartCoroutine(Fuegos());
    }

    // ------------------------------------------------------------------ fuegos artificiales

    private IEnumerator Fuegos()
    {
        for (int i = 0; i < estallidos; i++)
        {
            Vector3 centro = transform.TransformPoint(posicionPizza) +
                             new Vector3(Random.Range(-7f, 7f), Random.Range(-1f, 3f), Random.Range(-2f, 3f));
            Estallido(centro, ColoresEmpresa[i % ColoresEmpresa.Length]);
            yield return new WaitForSeconds(duracionFuegos / estallidos * Random.Range(0.6f, 1.3f));
        }
    }

    private void Estallido(Vector3 posicion, Color color)
    {
        var go = new GameObject("Estallido");
        go.transform.position = posicion;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var principal = ps.main;
        principal.duration = 0.2f;
        principal.loop = false;
        principal.startLifetime = new ParticleSystem.MinMaxCurve(1f, 1.6f);
        principal.startSpeed = new ParticleSystem.MinMaxCurve(6f, 10f);
        principal.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
        principal.startColor = new ParticleSystem.MinMaxGradient(color, Color.Lerp(color, Color.white, 0.5f));
        principal.gravityModifier = 0.5f;
        principal.simulationSpace = ParticleSystemSimulationSpace.World;
        principal.stopAction = ParticleSystemStopAction.Destroy;

        var emision = ps.emission;
        emision.rateOverTime = 0f;
        emision.SetBursts(new[] { new ParticleSystem.Burst(0f, 90) });

        var forma = ps.shape;
        forma.shapeType = ParticleSystemShapeType.Sphere;
        forma.radius = 0.2f;

        // Frenan en el aire y se apagan desvaneciéndose.
        var limite = ps.limitVelocityOverLifetime;
        limite.enabled = true;
        limite.limit = 2.5f;
        limite.dampen = 0.12f;

        var colorVida = ps.colorOverLifetime;
        colorVida.enabled = true;
        var degradado = new Gradient();
        degradado.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.55f), new GradientAlphaKey(0f, 1f) });
        colorVida.color = degradado;

        var tamVida = ps.sizeOverLifetime;
        tamVida.enabled = true;
        tamVida.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));

        var render = go.GetComponent<ParticleSystemRenderer>();
        if (materialChispa != null) render.sharedMaterial = materialChispa;

        // Un destello de luz del color del estallido.
        var luz = go.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = color;
        luz.range = 18f;
        luz.intensity = 0f;
        luz.shadows = LightShadows.None;
        StartCoroutine(Destello(luz));

        ps.Play();
        if (sonidoEstallido != null) fuente.PlayOneShot(sonidoEstallido, Random.Range(0.6f, 0.9f));
    }

    private static IEnumerator Destello(Light luz)
    {
        for (float t = 0f; t < 0.8f && luz != null; t += Time.deltaTime)
        {
            luz.intensity = 12f * (1f - t / 0.8f);
            yield return null;
        }
        if (luz != null) luz.intensity = 0f;
    }

    // ------------------------------------------------------------------ pizza

    private void CrearPizza()
    {
        pizza = new GameObject("Pizza_Flotante").transform;
        pizza.SetParent(transform, false);
        pizza.localPosition = posicionPizza;

        // La pizza queda inclinada mirando al camino y gira sobre su propio centro,
        // así siempre se le ve la cara (con el queso y los peperonis).
        var inclinacionPivote = new GameObject("Inclinacion").transform;
        inclinacionPivote.SetParent(pizza, false);
        inclinacionPivote.localRotation = Quaternion.Euler(-inclinacion, 0f, 0f);

        pivoteGiro = new GameObject("Giro").transform;
        pivoteGiro.SetParent(inclinacionPivote, false);
        Transform inclinada = pivoteGiro;

        float r = diametroPizza * 0.5f;
        Material masa = Mat(new Color(0.86f, 0.55f, 0.24f), new Color(0.5f, 0.25f, 0.08f), 0.2f);
        Material queso = Mat(new Color(1f, 0.82f, 0.3f), new Color(1f, 0.62f, 0.18f) * 1.8f, 0.45f);
        Material peperoni = Mat(new Color(0.75f, 0.12f, 0.08f), new Color(0.7f, 0.06f, 0.03f), 0.5f);
        Material albahaca = Mat(new Color(0.2f, 0.55f, 0.2f), Color.black, 0.3f);

        Pieza(PrimitiveType.Cylinder, "Masa", inclinada, Vector3.zero, new Vector3(diametroPizza, 0.09f, diametroPizza), masa);
        Pieza(PrimitiveType.Cylinder, "Queso", inclinada, new Vector3(0f, 0.06f, 0f), new Vector3(diametroPizza * 0.86f, 0.04f, diametroPizza * 0.86f), queso);

        // Peperonis en dos anillos.
        for (int i = 0; i < 9; i++)
        {
            bool interior = i >= 6;
            float ang = interior ? i * 120f + 30f : i * 60f;
            float dist = r * (interior ? 0.28f : 0.6f);
            Vector3 p = Quaternion.Euler(0f, ang, 0f) * Vector3.forward * dist + Vector3.up * 0.1f;
            Pieza(PrimitiveType.Cylinder, "Peperoni", inclinada, p, new Vector3(r * 0.32f, 0.03f, r * 0.32f), peperoni);
        }
        for (int i = 0; i < 5; i++)
        {
            Vector3 p = Quaternion.Euler(0f, i * 72f + 36f, 0f) * Vector3.forward * (r * 0.45f) + Vector3.up * 0.12f;
            var hoja = Pieza(PrimitiveType.Sphere, "Albahaca", inclinada, p, new Vector3(r * 0.14f, 0.03f, r * 0.08f), albahaca);
            hoja.localRotation = Quaternion.Euler(0f, i * 72f, 0f);
        }

        // Brillo cálido que ilumina la casa y se ve de lejos entre la nieve.
        var luzGo = new GameObject("Brillo");
        luzGo.transform.SetParent(pizza, false);
        luzGo.transform.localPosition = new Vector3(0f, -0.5f, -1.5f);
        brillo = luzGo.AddComponent<Light>();
        brillo.type = LightType.Point;
        brillo.color = new Color(1f, 0.65f, 0.25f);
        brillo.range = 16f;
        brillo.intensity = intensidadBrillo;
        brillo.shadows = LightShadows.None;
    }

    private static Transform Pieza(PrimitiveType tipo, string nombre, Transform padre, Vector3 pos, Vector3 escala, Material mat)
    {
        var go = GameObject.CreatePrimitive(tipo);
        go.name = nombre;
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localScale = escala;
        var render = go.GetComponent<Renderer>();
        render.sharedMaterial = mat;
        render.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go.transform;
    }

    private static Material Mat(Color color, Color emision, float suavidad)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", suavidad);
        if (emision.maxColorComponent > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emision);
        }
        return m;
    }
}
