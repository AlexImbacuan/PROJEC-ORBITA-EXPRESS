using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Luces de la moto para los niveles:
/// - Faro delantero (foco + lente que brilla). Se enciende con un parpadeo cuando se sube el conductor.
/// - Dos luces de stop rojas atrás: brillo suave con la moto encendida y fuertes al frenar
///   (tecla de frenar/retroceder o una frenada brusca).
/// Las luces cuelgan del "Modelo" (BalanceoFlotante), así siguen el flote y la inclinación.
/// Va en la raíz de la moto, junto al ControladorMoto. No usarlo en la cinemática de la pizzería:
/// esa crea su propio faro.
/// </summary>
[RequireComponent(typeof(ControladorMoto))]
public class LucesMoto : MonoBehaviour
{
    [Header("Faro delantero")]
    [Tooltip("Posición respecto a la moto (z = adelante). Es la carcasa ovalada del frente.")]
    [SerializeField] private Vector3 posicionFaro = new Vector3(0f, 0.84f, 0.95f);
    [SerializeField] private Vector2 tamanoLenteFaro = new Vector2(0.3f, 0.17f);
    [SerializeField] private Color colorFaro = new Color(1f, 0.95f, 0.82f);
    [SerializeField] private float intensidadFaro = 8f;
    [SerializeField] private float alcanceFaro = 30f;
    [SerializeField] private float anguloFaro = 55f;

    [Header("Luces de stop (traseras)")]
    [Tooltip("Posición de la luz derecha respecto a la moto (z negativo = atrás). La izquierda es su reflejo.")]
    [SerializeField] private Vector3 posicionStop = new Vector3(0.32f, 0.8f, -0.95f);
    [SerializeField] private Vector2 tamanoLenteStop = new Vector2(0.16f, 0.08f);
    [SerializeField] private Color colorStop = new Color(1f, 0.08f, 0.04f);
    [Tooltip("Brillo de las luces traseras sin frenar (0-1). Al frenar llegan a 1.")]
    [Range(0f, 1f)] [SerializeField] private float brilloStopEncendido = 0.3f;
    [Tooltip("Intensidad de la luz roja que ilumina el suelo detrás al frenar.")]
    [SerializeField] private float intensidadLuzStop = 2f;

    [Header("Frenado")]
    [Tooltip("Desaceleración (m/s²) a partir de la cual se considera que frena, aunque no se presione frenar.")]
    [SerializeField] private float desaceleracionFreno = 12f;

    [Header("Encendido")]
    [Tooltip("Las luces se encienden al subirse el conductor y se apagan al bajarse.")]
    [SerializeField] private bool encenderConConductor = true;
    [SerializeField] private float esperaEncendido = 0.35f;

    private ControladorMoto moto;
    private InputAction accionMover;

    private Light faro;
    private Material lenteFaro;
    private Light luzStop;
    private Material lenteStop;

    private bool encendida;
    private float nivelFaro;      // 0-1, lo maneja el parpadeo
    private float nivelStop;      // 0-1, suavizado
    private float velocidadAnterior;
    private Coroutine parpadeo;

    private void Start()
    {
        moto = GetComponent<ControladorMoto>();
        accionMover = InputSystem.actions != null ? InputSystem.actions.FindAction("Player/Move") : null;

        Transform padre = transform;
        Vector3 posReposo = Vector3.zero;
        Quaternion rotReposo = Quaternion.identity;
        var balanceo = GetComponentInChildren<BalanceoFlotante>();
        if (balanceo != null)
        {
            padre = balanceo.transform;
            posReposo = balanceo.PosicionReposo;
            rotReposo = balanceo.RotacionReposo;
        }
        Quaternion inversa = Quaternion.Inverse(rotReposo);

        // Faro.
        Transform raizFaro = CrearPunto("Faro", padre, inversa * (posicionFaro - posReposo), inversa * Quaternion.Euler(6f, 0f, 0f));
        lenteFaro = CrearLente(raizFaro, tamanoLenteFaro, new Color(0.25f, 0.25f, 0.27f));
        faro = CrearLuz(raizFaro, LightType.Spot, colorFaro, alcanceFaro, new Vector3(0f, 0f, 0.1f));
        faro.spotAngle = anguloFaro;
        faro.innerSpotAngle = anguloFaro * 0.5f;

        // Luces de stop (derecha e izquierda) y una luz roja compartida que ilumina hacia atrás.
        Material compartido = null;
        foreach (float lado in new[] { 1f, -1f })
        {
            Vector3 p = new Vector3(posicionStop.x * lado, posicionStop.y, posicionStop.z);
            Transform punto = CrearPunto(lado > 0 ? "Stop_Derecha" : "Stop_Izquierda", padre, inversa * (p - posReposo), inversa * Quaternion.Euler(0f, 180f, 0f));
            if (compartido == null) compartido = CrearLente(punto, tamanoLenteStop, new Color(0.35f, 0.05f, 0.04f));
            else AsignarLente(punto, tamanoLenteStop, compartido);
        }
        lenteStop = compartido;
        Transform centroAtras = CrearPunto("Luz_Stop", padre, inversa * (new Vector3(0f, posicionStop.y, posicionStop.z - 0.3f) - posReposo), Quaternion.identity);
        luzStop = CrearLuz(centroAtras, LightType.Point, colorStop, 4f, Vector3.zero);

        AplicarLuces();
    }

    private void Update()
    {
        bool debeEstar = !encenderConConductor || moto.ControlActivo;
        if (debeEstar != encendida)
        {
            encendida = debeEstar;
            if (parpadeo != null) StopCoroutine(parpadeo);
            if (encendida) parpadeo = StartCoroutine(Encender());
            else nivelFaro = 0f;
        }

        // ¿Frena? Por la tecla (mover hacia atrás) o por una desaceleración fuerte.
        float velocidad = moto.VelocidadAdelante;
        float desaceleracion = Time.deltaTime > 0f ? (velocidadAnterior - velocidad) / Time.deltaTime : 0f;
        velocidadAnterior = velocidad;
        bool teclaFreno = moto.ControlActivo && accionMover != null && accionMover.ReadValue<Vector2>().y < -0.1f;
        bool frenando = encendida && (teclaFreno || (velocidad > 1f && desaceleracion > desaceleracionFreno));

        float objetivo = !encendida ? 0f : (frenando ? 1f : brilloStopEncendido) * Mathf.Clamp01(nivelFaro * 2f);
        nivelStop = Mathf.Lerp(nivelStop, objetivo, 1f - Mathf.Exp(-18f * Time.deltaTime));

        AplicarLuces();
    }

    private IEnumerator Encender()
    {
        yield return new WaitForSeconds(esperaEncendido);
        float[] parpadeos = { 1f, 0.06f, 0f, 0.09f, 0.7f, 0.05f, 0f, 0.14f };
        for (int i = 0; i < parpadeos.Length; i += 2)
        {
            nivelFaro = parpadeos[i];
            yield return new WaitForSeconds(parpadeos[i + 1]);
        }
        for (float t = 0f; t < 0.25f; t += Time.deltaTime)
        {
            nivelFaro = t / 0.25f;
            yield return null;
        }
        nivelFaro = 1f;
    }

    private void AplicarLuces()
    {
        if (faro != null) faro.intensity = intensidadFaro * nivelFaro;
        if (lenteFaro != null) lenteFaro.SetColor("_EmissionColor", colorFaro * (4f * nivelFaro));
        if (luzStop != null) luzStop.intensity = intensidadLuzStop * nivelStop;
        if (lenteStop != null) lenteStop.SetColor("_EmissionColor", colorStop * (0.3f + 5f * nivelStop) * (nivelStop > 0.001f ? 1f : 0f));
    }

    // ------------------------------------------------------------------ ayudas

    private static Transform CrearPunto(string nombre, Transform padre, Vector3 posLocal, Quaternion rotLocal)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = posLocal;
        go.transform.localRotation = rotLocal;
        return go.transform;
    }

    private static Material CrearLente(Transform padre, Vector2 tamano, Color colorApagado)
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetColor("_BaseColor", colorApagado);
        material.SetFloat("_Smoothness", 0.9f);
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", Color.black);
        AsignarLente(padre, tamano, material);
        return material;
    }

    private static void AsignarLente(Transform padre, Vector2 tamano, Material material)
    {
        var lente = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        lente.name = "Lente";
        Destroy(lente.GetComponent<Collider>());
        lente.transform.SetParent(padre, false);
        lente.transform.localScale = new Vector3(tamano.x, tamano.y, 0.04f);
        lente.GetComponent<Renderer>().sharedMaterial = material;
    }

    private static Light CrearLuz(Transform padre, LightType tipo, Color color, float alcance, Vector3 posLocal)
    {
        var go = new GameObject("Luz");
        go.transform.SetParent(padre, false);
        go.transform.localPosition = posLocal;
        var luz = go.AddComponent<Light>();
        luz.type = tipo;
        luz.color = color;
        luz.range = alcance;
        luz.shadows = LightShadows.None;
        luz.intensity = 0f;
        return luz;
    }
}
