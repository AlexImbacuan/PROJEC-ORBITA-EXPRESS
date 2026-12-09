using UnityEngine;

/// <summary>
/// Piezas visuales que comparten los niveles para marcar y celebrar entregas:
/// una pizza decorativa (armada con primitivas) y un estallido de fuegos artificiales.
/// </summary>
public static class EfectosEntrega
{
    /// <summary>Colores de Órbita Express para los fuegos artificiales.</summary>
    public static readonly Color[] ColoresEmpresa =
    {
        new Color(1f, 0.55f, 0.1f),    // naranja
        new Color(1f, 0.82f, 0.25f),   // dorado
        new Color(0.35f, 0.65f, 1f),   // azul
        new Color(1f, 1f, 1f)          // blanco
    };

    /// <summary>
    /// Crea una pizza (masa, queso, peperonis y albahaca) acostada en el plano XZ del objeto que devuelve.
    /// Gira ese objeto sobre su eje Y para que la pizza dé vueltas.
    /// </summary>
    public static Transform CrearPizza(Transform padre, float diametro)
    {
        var raiz = new GameObject("Pizza").transform;
        raiz.SetParent(padre, false);

        float r = diametro * 0.5f;
        Material masa = Mat(new Color(0.86f, 0.55f, 0.24f), new Color(0.5f, 0.25f, 0.08f), 0.2f);
        Material queso = Mat(new Color(1f, 0.82f, 0.3f), new Color(1f, 0.62f, 0.18f) * 1.8f, 0.45f);
        Material peperoni = Mat(new Color(0.75f, 0.12f, 0.08f), new Color(0.7f, 0.06f, 0.03f), 0.5f);
        Material albahaca = Mat(new Color(0.2f, 0.55f, 0.2f), Color.black, 0.3f);

        Pieza(PrimitiveType.Cylinder, "Masa", raiz, Vector3.zero, new Vector3(diametro, 0.09f, diametro), masa);
        Pieza(PrimitiveType.Cylinder, "Queso", raiz, new Vector3(0f, 0.06f, 0f), new Vector3(diametro * 0.86f, 0.04f, diametro * 0.86f), queso);

        for (int i = 0; i < 9; i++)
        {
            bool interior = i >= 6;
            float ang = interior ? i * 120f + 30f : i * 60f;
            float dist = r * (interior ? 0.28f : 0.6f);
            Vector3 p = Quaternion.Euler(0f, ang, 0f) * Vector3.forward * dist + Vector3.up * 0.1f;
            Pieza(PrimitiveType.Cylinder, "Peperoni", raiz, p, new Vector3(r * 0.32f, 0.03f, r * 0.32f), peperoni);
        }
        for (int i = 0; i < 5; i++)
        {
            Vector3 p = Quaternion.Euler(0f, i * 72f + 36f, 0f) * Vector3.forward * (r * 0.45f) + Vector3.up * 0.12f;
            var hoja = Pieza(PrimitiveType.Sphere, "Albahaca", raiz, p, new Vector3(r * 0.14f, 0.03f, r * 0.08f), albahaca);
            hoja.localRotation = Quaternion.Euler(0f, i * 72f, 0f);
        }
        return raiz;
    }

    /// <summary>Un estallido de fuego artificial que se destruye solo. Escala 1 = como en la meta del camino.</summary>
    public static void Estallido(Vector3 posicion, Color color, Material material, float escala = 1f)
    {
        var go = new GameObject("Estallido");
        go.transform.position = posicion;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var principal = ps.main;
        principal.duration = 0.2f;
        principal.loop = false;
        principal.startLifetime = new ParticleSystem.MinMaxCurve(1f, 1.6f);
        principal.startSpeed = new ParticleSystem.MinMaxCurve(6f * escala, 10f * escala);
        principal.startSize = new ParticleSystem.MinMaxCurve(0.25f * escala, 0.45f * escala);
        principal.startColor = new ParticleSystem.MinMaxGradient(color, Color.Lerp(color, Color.white, 0.5f));
        principal.gravityModifier = 0.5f;
        principal.simulationSpace = ParticleSystemSimulationSpace.World;
        principal.stopAction = ParticleSystemStopAction.Destroy;

        var emision = ps.emission;
        emision.rateOverTime = 0f;
        emision.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.RoundToInt(90 * Mathf.Max(0.5f, escala))) });

        var forma = ps.shape;
        forma.shapeType = ParticleSystemShapeType.Sphere;
        forma.radius = 0.2f;

        // Frenan en el aire y se apagan desvaneciéndose.
        var limite = ps.limitVelocityOverLifetime;
        limite.enabled = true;
        limite.limit = 2.5f * escala;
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
        if (material != null) render.sharedMaterial = material;

        // Un destello de luz del color del estallido, que se apaga solo.
        var luz = go.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = color;
        luz.range = 18f * escala;
        luz.intensity = 0f;
        luz.shadows = LightShadows.None;
        go.AddComponent<DestelloLuz>();

        ps.Play();
    }

    private static Transform Pieza(PrimitiveType tipo, string nombre, Transform padre, Vector3 pos, Vector3 escala, Material mat)
    {
        var go = GameObject.CreatePrimitive(tipo);
        go.name = nombre;
        Object.Destroy(go.GetComponent<Collider>());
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
