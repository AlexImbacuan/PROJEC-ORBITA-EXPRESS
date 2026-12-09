using UnityEngine;

/// <summary>
/// Portal de llegada del espacio: un aro tecnológico con neón azul en vez del disco plano.
/// - Marco metálico grueso con bloques de tecnología y luces, que gira despacio.
/// - Aro de neón azul brillante y un aro interior más fino que gira al revés.
/// - Una película de luz muy suave en el centro que late.
/// - Humo azulado sutil que sale del aro.
/// Se arma por código al empezar, en la posición y orientación de este objeto (el aro mira hacia +Z).
/// Si este objeto tiene un MeshRenderer (el disco viejo), se oculta.
/// </summary>
public class PortalMeta : MonoBehaviour
{
    [SerializeField] private float radio = 13f;
    [SerializeField] private Color neon = new Color(0.08f, 0.45f, 1f);
    [Tooltip("Material del marco (metal oscuro).")]
    [SerializeField] private Material materialMarco;
    [Tooltip("Material aditivo para la película de luz.")]
    [SerializeField] private Material materialBrillo;
    [Tooltip("Material de partícula suave (no aditivo) para el humo.")]
    [SerializeField] private Material materialHumo;
    [SerializeField] private int bloques = 8;

    private Transform marco;
    private Transform aroInterior;
    private Material matNeon, matPelicula;

    private void Start()
    {
        var viejo = GetComponent<MeshRenderer>();
        if (viejo != null) viejo.enabled = false;

        var raiz = new GameObject("Portal").transform;
        raiz.SetPositionAndRotation(transform.position, Quaternion.LookRotation(Vector3.forward));

        matNeon = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        matNeon.SetColor("_BaseColor", neon);
        matNeon.EnableKeyword("_EMISSION");
        matNeon.SetColor("_EmissionColor", neon * 2f);

        Material marcoMat = materialMarco != null ? materialMarco : CrearMetal();

        // Marco grueso con bloques de tecnología (gira despacio).
        marco = new GameObject("Marco").transform;
        marco.SetParent(raiz, false);
        Anillo(marco, "Marco_Toro", radio + 1.1f, 0.9f, marcoMat);
        for (int i = 0; i < bloques; i++)
        {
            float ang = i * 360f / bloques;
            Quaternion giro = Quaternion.Euler(0f, 0f, ang);
            Vector3 pos = giro * Vector3.up * (radio + 1.1f);
            var bloque = Pieza(PrimitiveType.Cube, "Bloque", marco, pos, giro, new Vector3(2.6f, 1.8f, 2.4f), marcoMat);
            Pieza(PrimitiveType.Cube, "Luz", bloque, new Vector3(0f, -0.52f, -0.52f), Quaternion.identity, new Vector3(0.8f, 0.08f, 0.06f), matNeon);
            var luz = new GameObject("Luz_Punto").AddComponent<Light>();
            luz.transform.SetParent(bloque, false);
            luz.transform.localPosition = new Vector3(0f, -0.8f, -1.2f);
            luz.type = LightType.Point;
            luz.color = neon;
            luz.range = 9f;
            luz.intensity = 3f;
            luz.shadows = LightShadows.None;
        }

        // Neón principal y aro interior.
        Anillo(raiz, "Neon", radio, 0.32f, matNeon);
        aroInterior = new GameObject("Aro_Interior").transform;
        aroInterior.SetParent(raiz, false);
        Anillo(aroInterior, "Neon_Fino", radio - 1.3f, 0.1f, matNeon);
        for (int i = 0; i < 3; i++)
        {
            Quaternion giro = Quaternion.Euler(0f, 0f, i * 120f);
            Pieza(PrimitiveType.Cube, "Marca", aroInterior, giro * Vector3.up * (radio - 1.3f), giro, new Vector3(1.4f, 0.35f, 0.35f), matNeon);
        }

        // Película de luz en el centro.
        var pelicula = GameObject.CreatePrimitive(PrimitiveType.Quad);
        pelicula.name = "Pelicula";
        Destroy(pelicula.GetComponent<Collider>());
        pelicula.transform.SetParent(raiz, false);
        pelicula.transform.localScale = Vector3.one * radio * 2f;
        matPelicula = materialBrillo != null ? new Material(materialBrillo) : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        matPelicula.SetTexture("_BaseMap", CrearDegradadoRadial());
        matPelicula.SetColor("_BaseColor", new Color(neon.r, neon.g, neon.b, 0.15f));
        var r = pelicula.GetComponent<Renderer>();
        r.sharedMaterial = matPelicula;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        CrearHumo(raiz);
    }

    private void Update()
    {
        if (marco != null) marco.Rotate(0f, 0f, 6f * Time.deltaTime, Space.Self);
        if (aroInterior != null) aroInterior.Rotate(0f, 0f, -25f * Time.deltaTime, Space.Self);
        float pulso = 0.5f + 0.5f * Mathf.Sin(Time.time * 2.2f);
        if (matNeon != null) matNeon.SetColor("_EmissionColor", neon * (1.5f + 0.9f * pulso));
        if (matPelicula != null) matPelicula.SetColor("_BaseColor", new Color(neon.r, neon.g, neon.b, 0.08f + 0.1f * pulso));
    }

    // ------------------------------------------------------------------ piezas

    private void CrearHumo(Transform raiz)
    {
        var go = new GameObject("Humo");
        go.transform.SetParent(raiz, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var principal = ps.main;
        principal.loop = true;
        principal.prewarm = true;
        principal.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5f);
        principal.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.8f);
        principal.startSize = new ParticleSystem.MinMaxCurve(3f, 6f);
        principal.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        principal.startColor = new Color(0.45f, 0.65f, 1f, 0.2f);
        principal.simulationSpace = ParticleSystemSimulationSpace.World;
        principal.maxParticles = 160;

        var emision = ps.emission;
        emision.rateOverTime = 22f;

        var forma = ps.shape;
        forma.shapeType = ParticleSystemShapeType.Donut;
        forma.radius = radio;
        forma.donutRadius = 0.8f;

        var colorVida = ps.colorOverLifetime;
        colorVida.enabled = true;
        var degradado = new Gradient();
        degradado.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) });
        colorVida.color = degradado;

        var tamVida = ps.sizeOverLifetime;
        tamVida.enabled = true;
        tamVida.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.4f));

        var giro = ps.rotationOverLifetime;
        giro.enabled = true;
        giro.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);

        var render = go.GetComponent<ParticleSystemRenderer>();
        if (materialHumo != null) render.sharedMaterial = materialHumo;
        ps.Play();
    }

    /// <summary>Toroide (aro con grosor) en el plano XY de su padre.</summary>
    private static void Anillo(Transform padre, string nombre, float radio, float grosor, Material mat)
    {
        var go = new GameObject(nombre, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(padre, false);
        go.GetComponent<MeshFilter>().sharedMesh = CrearToro(radio, grosor, 72, 12);
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private static Mesh CrearToro(float radio, float grosor, int segmentos, int lados)
    {
        var vertices = new Vector3[(segmentos + 1) * (lados + 1)];
        var normales = new Vector3[vertices.Length];
        var triangulos = new int[segmentos * lados * 6];
        int v = 0;
        for (int i = 0; i <= segmentos; i++)
        {
            float a = i * Mathf.PI * 2f / segmentos;
            Vector3 centro = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * radio;
            Vector3 afuera = centro.normalized;
            for (int j = 0; j <= lados; j++)
            {
                float b = j * Mathf.PI * 2f / lados;
                Vector3 n = afuera * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b);
                vertices[v] = centro + n * grosor;
                normales[v] = n;
                v++;
            }
        }
        int t = 0;
        for (int i = 0; i < segmentos; i++)
            for (int j = 0; j < lados; j++)
            {
                int a0 = i * (lados + 1) + j, a1 = a0 + 1, b0 = a0 + lados + 1, b1 = b0 + 1;
                triangulos[t++] = a0; triangulos[t++] = b0; triangulos[t++] = a1;
                triangulos[t++] = a1; triangulos[t++] = b0; triangulos[t++] = b1;
            }
        var malla = new Mesh { name = "Toro" };
        malla.vertices = vertices;
        malla.normals = normales;
        malla.triangles = triangulos;
        malla.RecalculateBounds();
        return malla;
    }

    private static Transform Pieza(PrimitiveType tipo, string nombre, Transform padre, Vector3 pos, Quaternion rot, Vector3 escala, Material mat)
    {
        var go = GameObject.CreatePrimitive(tipo);
        go.name = nombre;
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        go.transform.localScale = escala;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go.transform;
    }

    private static Material CrearMetal()
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", new Color(0.16f, 0.18f, 0.22f));
        m.SetFloat("_Metallic", 0.8f);
        m.SetFloat("_Smoothness", 0.6f);
        return m;
    }

    private static Texture2D CrearDegradadoRadial()
    {
        const int n = 128;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = new Vector2(x + 0.5f - n / 2f, y + 0.5f - n / 2f).magnitude / (n / 2f);
                float a = d < 1f ? Mathf.Pow(d, 3f) * (1f - Mathf.Pow(d, 12f)) : 0f; // más fuerte hacia el borde
                px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return tex;
    }
}
