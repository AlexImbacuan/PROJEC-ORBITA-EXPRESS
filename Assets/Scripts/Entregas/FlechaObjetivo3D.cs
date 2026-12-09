using TMPro;
using UnityEngine;

/// <summary>
/// Flecha 3D que flota sobre el repartidor (o su moto) y apunta al próximo destino,
/// con los metros que faltan debajo. Toma el objetivo de ProgresoRuta (recogida o entrega actual).
/// Se oculta al llegar. Va en cualquier objeto de la escena (por ejemplo el GestorEntregas).
/// </summary>
public class FlechaObjetivo3D : MonoBehaviour
{
    [SerializeField] private Color color = new Color(1f, 0.55f, 0.1f);
    [Tooltip("Altura de la flecha sobre el repartidor o la moto.")]
    [SerializeField] private float altura = 3.2f;
    [Tooltip("Altura cuando va a pie (la cámara está más cerca y más baja).")]
    [SerializeField] private float alturaAPie = 2.5f;
    [SerializeField] private float tamano = 1.2f;
    [Tooltip("A esta distancia (m) del destino la flecha se esconde: ya llegaste.")]
    [SerializeField] private float distanciaLlegada = 6f;
    [Tooltip("Solo se muestra cuando hay un objetivo forzado (por ejemplo la compuerta al final del espacio).")]
    [SerializeField] private bool soloConObjetivoForzado;

    private ConductorMoto repartidor;
    private ControladorMoto moto;
    private Camera camara;

    private Transform raiz;
    private Transform flecha;
    private TextMeshPro texto;
    private Material material;
    private float escalaVisible;
    private float rumbo;

    private void Start()
    {
        repartidor = FindAnyObjectByType<ConductorMoto>();
        moto = FindAnyObjectByType<ControladorMoto>();
        camara = Camera.main;
        Construir();
    }

    private void LateUpdate()
    {
        ProgresoRuta ruta = ProgresoRuta.Instancia;
        Transform ancla = repartidor != null && repartidor.Montado && moto != null ? moto.transform
                        : repartidor != null ? repartidor.transform : null;

        Vector3? objetivo = ruta != null && (!soloConObjetivoForzado || ruta.ObjetivoForzado.HasValue) ? ruta.Objetivo : null;
        bool visible = ancla != null && objetivo.HasValue;
        float metros = 0f;
        Vector3 hacia = Vector3.forward;
        if (visible)
        {
            hacia = objetivo.Value - ancla.position;
            hacia.y = 0f;
            metros = hacia.magnitude;
            visible = metros > distanciaLlegada;
        }

        escalaVisible = Mathf.MoveTowards(escalaVisible, visible ? 1f : 0f, Time.deltaTime * 4f);
        raiz.gameObject.SetActive(escalaVisible > 0.001f);
        if (escalaVisible <= 0.001f || ancla == null) return;

        float t = Time.time;
        bool montado = repartidor != null && repartidor.Montado;
        raiz.position = ancla.position + Vector3.up * ((montado ? altura : alturaAPie) + Mathf.Sin(t * 2.5f) * 0.12f);
        raiz.localScale = Vector3.one * escalaVisible * (montado ? 1f : 0.75f);

        if (hacia.sqrMagnitude > 0.01f)
        {
            float objetivoRumbo = Quaternion.LookRotation(hacia).eulerAngles.y;
            rumbo = Mathf.LerpAngle(rumbo, objetivoRumbo, 1f - Mathf.Exp(-10f * Time.deltaTime));
        }
        // La flecha apunta al destino, inclinada hacia la cámara para que siempre se le vea la cara
        // (si quedara acostada, desde atrás se vería de canto).
        Vector3 direccion = Quaternion.Euler(0f, rumbo, 0f) * Vector3.forward;
        Vector3 haciaCamara = camara != null ? (camara.transform.position - raiz.position).normalized : Vector3.up;
        Vector3 normal = (Vector3.up + haciaCamara * 0.9f).normalized;
        Vector3 frente = Vector3.ProjectOnPlane(direccion, normal);
        if (frente.sqrMagnitude < 0.001f) frente = Vector3.ProjectOnPlane(Vector3.up, normal);
        flecha.rotation = Quaternion.LookRotation(frente.normalized, normal);
        flecha.localPosition = flecha.localRotation * Vector3.forward * (0.15f * Mathf.Sin(t * 5f));
        material.SetColor("_EmissionColor", color * (0.7f + 0.3f * Mathf.Sin(t * 5f)));

        texto.text = $"{Mathf.RoundToInt(metros)} m";
        if (camara != null)
            texto.transform.rotation = Quaternion.LookRotation(texto.transform.position - camara.transform.position);
    }

    private void Construir()
    {
        raiz = new GameObject("Flecha_Objetivo").transform;
        flecha = new GameObject("Flecha").transform;
        flecha.SetParent(raiz, false);

        material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetColor("_BaseColor", color);
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", color * 0.7f);
        material.SetFloat("_Cull", 0f); // se ve por ambos lados

        var malla = new GameObject("Malla", typeof(MeshFilter), typeof(MeshRenderer));
        malla.transform.SetParent(flecha, false);
        malla.transform.localScale = Vector3.one * tamano;
        malla.GetComponent<MeshFilter>().sharedMesh = CrearMallaFlecha();
        var render = malla.GetComponent<MeshRenderer>();
        render.sharedMaterial = material;
        render.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        texto = new GameObject("Metros").AddComponent<TextMeshPro>();
        texto.transform.SetParent(raiz, false);
        texto.transform.localPosition = Vector3.up * 0.8f;
        texto.fontSize = 3.2f;
        texto.fontStyle = FontStyles.Bold;
        texto.alignment = TextAlignmentOptions.Center;
        texto.color = Color.white;
        texto.outlineWidth = 0.25f;
        texto.outlineColor = new Color32(20, 18, 30, 255);
        texto.rectTransform.sizeDelta = new Vector2(6f, 1.5f);
        texto.textWrappingMode = TextWrappingModes.NoWrap;
    }

    /// <summary>Flecha plana con grosor, apuntando a +Z (cola rectangular y punta triangular).</summary>
    private static Mesh CrearMallaFlecha()
    {
        Vector2[] contorno =
        {
            new Vector2(-0.16f, -0.6f), new Vector2(0.16f, -0.6f), new Vector2(0.16f, 0.05f),
            new Vector2(0.45f, 0.05f), new Vector2(0f, 0.65f), new Vector2(-0.45f, 0.05f), new Vector2(-0.16f, 0.05f)
        };
        int[] tapa = { 0, 2, 1, 0, 6, 2, 5, 4, 3 }; // cola (2 triángulos) + punta
        const float grosor = 0.14f;

        var vertices = new System.Collections.Generic.List<Vector3>();
        var triangulos = new System.Collections.Generic.List<int>();

        // Caras de arriba y de abajo.
        foreach (float y in new[] { grosor * 0.5f, -grosor * 0.5f })
        {
            int b = vertices.Count;
            foreach (Vector2 p in contorno) vertices.Add(new Vector3(p.x, y, p.y));
            for (int i = 0; i < tapa.Length; i += 3)
            {
                if (y > 0f) { triangulos.Add(b + tapa[i]); triangulos.Add(b + tapa[i + 1]); triangulos.Add(b + tapa[i + 2]); }
                else { triangulos.Add(b + tapa[i]); triangulos.Add(b + tapa[i + 2]); triangulos.Add(b + tapa[i + 1]); }
            }
        }

        // Lados.
        for (int i = 0; i < contorno.Length; i++)
        {
            Vector2 a = contorno[i], c = contorno[(i + 1) % contorno.Length];
            int b = vertices.Count;
            vertices.Add(new Vector3(a.x, grosor * 0.5f, a.y));
            vertices.Add(new Vector3(c.x, grosor * 0.5f, c.y));
            vertices.Add(new Vector3(c.x, -grosor * 0.5f, c.y));
            vertices.Add(new Vector3(a.x, -grosor * 0.5f, a.y));
            triangulos.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
        }

        var malla = new Mesh { name = "Flecha" };
        malla.SetVertices(vertices);
        malla.SetTriangles(triangulos, 0);
        malla.RecalculateNormals();
        malla.RecalculateBounds();
        return malla;
    }
}
