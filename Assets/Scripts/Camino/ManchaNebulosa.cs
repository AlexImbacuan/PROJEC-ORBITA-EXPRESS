using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Nebulosas del corredor: cambia algunos aros de guía (no todos) por manchas de gas.
/// Cada nebulosa "sopla" cada tanto: se hincha, brilla más y empuja de lado a quien esté cerca,
/// lo que puede tirarlo contra los asteroides. No tienen choque. El aro de la meta se queda.
/// </summary>
public class ManchaNebulosa : MonoBehaviour
{
    [SerializeField] private Material material;
    [SerializeField, Min(1)] private int capas = 6;

    [Header("Cuáles aros")]
    [Tooltip("Pone una nebulosa cada tantos aros (1 = en todos). Los demás aros se ocultan igual.")]
    [SerializeField, Min(1)] private int cadaCuantosAros = 3;

    [Header("Soplido")]
    [Tooltip("Segundos entre soplidos de una misma nebulosa.")]
    [SerializeField] private float periodo = 4.5f;
    [Tooltip("Lo que dura cada soplido.")]
    [SerializeField] private float duracionSoplido = 1.4f;
    [Tooltip("Hasta qué distancia del centro empuja (m).")]
    [SerializeField] private float radioEmpuje = 16f;
    [Tooltip("Fuerza del empuje (m/s² en el centro).")]
    [SerializeField] private float fuerzaEmpuje = 26f;

    private class Nube
    {
        public Transform raiz;
        public Vector3 origen;
        public float fase;
        public float giro;
        public float desfase;           // para que no soplen todas a la vez
        public Vector3 sentido;         // hacia dónde empuja (de lado)
        public readonly List<MeshRenderer> velos = new List<MeshRenderer>();
        public readonly List<Color> tintes = new List<Color>();
        public float soplido;           // 0-1 este frame
    }

    private readonly List<Nube> nubes = new List<Nube>();
    private MaterialPropertyBlock bloque;
    private Rigidbody jugador;
    private float reloj;

    private static readonly Color[] Tintes =
    {
        new Color(0.62f, 0.28f, 1f, 0.42f),
        new Color(0.95f, 0.28f, 0.75f, 0.36f),
        new Color(0.3f, 0.75f, 1f, 0.28f),
        new Color(0.48f, 0.18f, 0.9f, 0.4f),
    };

    private void Awake()
    {
        bloque = new MaterialPropertyBlock();
        if (material == null) return;

        var aros = new List<MeshFilter>();
        foreach (var filtro in FindObjectsByType<MeshFilter>())
            if (filtro.name.StartsWith("Aro_") && filtro.name != "Aro_Meta") aros.Add(filtro);
        aros.Sort((a, b) => a.transform.position.z.CompareTo(b.transform.position.z));

        for (int i = 0; i < aros.Count; i++)
        {
            var rend = aros[i].GetComponent<MeshRenderer>();
            if (rend != null) rend.enabled = false;
            if (i % cadaCuantosAros == 1 % cadaCuantosAros) Crear(aros[i].transform.position, nubes.Count);
        }
    }

    private void Start()
    {
        var vuelo = FindAnyObjectByType<ControladorVuelo>();
        if (vuelo != null) jugador = vuelo.GetComponent<Rigidbody>();
    }

    private void Update()
    {
        bool enEspera = GestorCamino.Instancia != null && GestorCamino.Instancia.EnEspera;
        if (!enEspera) reloj += Time.deltaTime;

        float corredor = AnilloOscilante.Desplazamiento;
        float alto = AnilloOscilante.DesplazamientoVertical;
        foreach (Nube n in nubes)
        {
            float localX = Mathf.Clamp(n.origen.x + Mathf.Sin(reloj * 0.55f + n.fase) * 5f, -10f, 10f);
            n.raiz.position = new Vector3(localX + corredor, n.origen.y + alto, n.origen.z);
            n.raiz.Rotate(0f, n.giro * (1f + n.soplido * 6f) * Time.deltaTime, 0f, Space.World);

            // Soplido: sube rápido y baja suave.
            float t = Mathf.Repeat(reloj + n.desfase, periodo);
            n.soplido = t < duracionSoplido && !enEspera ? Mathf.Sin(t / duracionSoplido * Mathf.PI) : 0f;

            n.raiz.localScale = Vector3.one * (1f + 0.35f * n.soplido);
            for (int i = 0; i < n.velos.Count; i++)
            {
                Color c = n.tintes[i];
                c.a = Mathf.Clamp01(c.a * (1f + 1.2f * n.soplido));
                bloque.SetColor("_BaseColor", c);
                n.velos[i].SetPropertyBlock(bloque);
            }
        }
    }

    private void FixedUpdate()
    {
        if (jugador == null) return;
        foreach (Nube n in nubes)
        {
            if (n.soplido <= 0.01f) continue;
            Vector3 hacia = jugador.position - n.raiz.position;
            float distancia = hacia.magnitude;
            if (distancia > radioEmpuje) continue;

            // Empuja de lado (y un poco hacia afuera del centro): como una ráfaga de viento.
            Vector3 afuera = Vector3.ProjectOnPlane(hacia, Vector3.forward);
            Vector3 direccion = (n.sentido + (afuera.sqrMagnitude > 0.01f ? afuera.normalized * 0.5f : Vector3.zero)).normalized;
            float cerca = 1f - distancia / radioEmpuje;
            jugador.AddForce(direccion * (fuerzaEmpuje * n.soplido * (0.4f + 0.6f * cerca)), ForceMode.Acceleration);
        }
    }

    private void Crear(Vector3 centro, int indice)
    {
        var azar = new System.Random(Mathf.RoundToInt(centro.z * 10f));
        var raiz = new GameObject("Nebulosa");
        raiz.transform.SetPositionAndRotation(centro, Quaternion.Euler(0f, (float)azar.NextDouble() * 360f, 0f));

        var nube = new Nube
        {
            raiz = raiz.transform,
            origen = centro,
            fase = centro.z * 0.17f,
            giro = 4f + (float)azar.NextDouble() * 3f,
            desfase = indice * 1.7f,
            sentido = (indice % 2 == 0 ? Vector3.right : Vector3.left) + Vector3.up * Rango(azar, -0.3f, 0.3f)
        };

        for (int i = 0; i < capas; i++)
        {
            var velo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            var choque = velo.GetComponent<Collider>();
            if (choque != null) DestroyImmediate(choque);

            velo.name = "Velo";
            velo.transform.SetParent(raiz.transform, false);
            velo.transform.localPosition = new Vector3(
                Rango(azar, -3.4f, 3.4f),
                Rango(azar, -3.4f, 3.4f),
                Rango(azar, -2.2f, 2.2f));
            velo.transform.localRotation = Quaternion.Euler(
                Rango(azar, -28f, 28f),
                i * (180f / capas) + Rango(azar, -14f, 14f),
                Rango(azar, -20f, 20f));

            float lado = Rango(azar, 22f, 32f);
            velo.transform.localScale = new Vector3(lado, lado * Rango(azar, 0.72f, 1.25f), 1f);

            var rend = velo.GetComponent<MeshRenderer>();
            rend.sharedMaterial = material;
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rend.receiveShadows = false;

            Color tinte = Tintes[i % Tintes.Length];
            tinte.a *= Rango(azar, 0.85f, 1.1f);
            nube.velos.Add(rend);
            nube.tintes.Add(tinte);
        }
        nubes.Add(nube);
    }

    private static float Rango(System.Random azar, float minimo, float maximo)
    {
        return minimo + (float)azar.NextDouble() * (maximo - minimo);
    }
}
