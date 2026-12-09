using System.Collections;
using System.Globalization;
using UnityEngine;

/// <summary>
/// Final del juego (nivel del espacio): al cruzar la meta, la moto aterriza sola en la plataforma
/// de la nave del cliente. El jugador se baja con E, camina hasta la compuerta y entrega la pizza:
/// la compuerta se abre, la caja entra, el repartidor celebra con su animación de victoria,
/// salen fuegos artificiales y el jefe lo felicita por su nombre. Después se gana el nivel.
/// Necesita un GestorCamino con "metaConLlegada" activado.
/// </summary>
public class LlegadaNave : MonoBehaviour
{
    [Header("Nave del cliente")]
    [SerializeField] private Transform puntoAterrizaje;
    [Tooltip("Hoja de la compuerta (sube al abrirse).")]
    [SerializeField] private Transform puerta;
    [Tooltip("Trigger frente a la compuerta: al entrar a pie se entrega la pizza.")]
    [SerializeField] private Collider zonaCompuerta;

    [Header("Ritmo")]
    [SerializeField] private float duracionAterrizaje = 3f;
    [Tooltip("Segundos de celebración antes de ganar el nivel.")]
    [SerializeField] private float duracionCelebracion = 4.5f;

    [Header("Jefe")]
    [SerializeField] private SubtituloMensaje subtitulo;
    [TextArea(2, 4)]
    [SerializeField] private string felicitacion = "¡{nombre}, lo lograste! Entregaste el último pedido del día. ¡Eres el mejor repartidor de la galaxia!";
    [SerializeField] private string nombrePorDefecto = "repartidor";

    [Header("Efectos")]
    [SerializeField] private Material materialBrillo;
    [SerializeField] private AudioClip sonidoFuegos;

    [Tooltip("A esta distancia (m) antes de la meta se avisa que el aterrizaje es automático.")]
    [SerializeField] private float distanciaAviso = 70f;

    private enum Fase { Volando, Aterrizando, Bajarse, Caminar, Entregado }
    private Fase fase = Fase.Volando;
    private Transform meta;
    private bool avisado;

    private ControladorVuelo vuelo;
    private ConductorMoto repartidor;
    private HUDCamino hud;
    private AudioSource fuente;

    private void Start()
    {
        // La pantalla final espera un poco más para ver la celebración.
        PantallaFinNivel.RetrasoVictoria = 1.5f;

        vuelo = FindAnyObjectByType<ControladorVuelo>();
        repartidor = FindAnyObjectByType<ConductorMoto>();
        hud = FindAnyObjectByType<HUDCamino>();
        fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false;

        if (zonaCompuerta != null)
        {
            zonaCompuerta.isTrigger = true;
            var aviso = zonaCompuerta.gameObject.AddComponent<AvisoZona>();
            aviso.alEntrar = AlLlegarALaCompuerta;
        }
        if (GestorCamino.Instancia != null) GestorCamino.Instancia.LlegoAMeta += AlCruzarMeta;
        foreach (ZonaCamino z in FindObjectsByType<ZonaCamino>())
            if (z.EsMeta) meta = z.transform;
    }

    private void OnDestroy()
    {
        if (GestorCamino.Instancia != null) GestorCamino.Instancia.LlegoAMeta -= AlCruzarMeta;
    }

    private void AlCruzarMeta()
    {
        if (fase != Fase.Volando || vuelo == null || puntoAterrizaje == null) return;
        fase = Fase.Aterrizando;
        StartCoroutine(Aterrizar());
    }

    private void Update()
    {
        // Ya cerca: se avisa que no hay que aterrizar a mano.
        if (fase == Fase.Volando && !avisado && meta != null && vuelo != null
            && meta.position.z - vuelo.transform.position.z < distanciaAviso && GestorCamino.Instancia != null)
        {
            avisado = true;
            GestorCamino.Instancia.Avisar("¡La nave del cliente! Cruza el aro de meta: aterrizas solo");
        }

        // Esperando que se baje de la moto.
        if (fase == Fase.Bajarse && repartidor != null && !repartidor.Montado)
        {
            fase = Fase.Caminar;
            if (hud != null)
            {
                hud.FijarAviso("Lleva la pizza a la compuerta de la nave");
                var controles = hud.transform.Find("Controles");
                var texto = controles != null ? controles.GetComponent<TMPro.TextMeshProUGUI>() : null;
                if (texto != null) texto.text = "Flechas o WASD: caminar   Shift: correr";
            }
        }
    }

    // ------------------------------------------------------------------ aterrizaje

    private IEnumerator Aterrizar()
    {
        var cuerpo = vuelo.GetComponent<Rigidbody>();
        vuelo.enabled = false;
        var disparos = vuelo.GetComponent<DisparosVuelo>();
        if (disparos != null) disparos.enabled = false;
        if (cuerpo != null)
        {
            cuerpo.linearVelocity = Vector3.zero;
            cuerpo.angularVelocity = Vector3.zero;
            cuerpo.isKinematic = true;
        }

        var seguimiento = FindAnyObjectByType<CamaraSeguimiento>();
        if (seguimiento != null) seguimiento.enabled = false;
        Camera camara = Camera.main;

        Transform moto = vuelo.transform;
        Vector3 inicio = moto.position;
        Quaternion rotInicio = moto.rotation;
        Vector3 posado = puntoAterrizaje.position + Vector3.up * 0.55f;
        Vector3 control = new Vector3(posado.x, posado.y + 7f, Mathf.Lerp(inicio.z, posado.z, 0.6f));
        Quaternion rotFinal = Quaternion.LookRotation(puntoAterrizaje.forward.sqrMagnitude > 0f ? puntoAterrizaje.forward : Vector3.forward);

        Vector3 camInicio = camara != null ? camara.transform.position : Vector3.zero;
        Quaternion camRotInicio = camara != null ? camara.transform.rotation : Quaternion.identity;
        Vector3 camPlano = posado + new Vector3(-13f, 7f, -10f);

        for (float t = 0f; t < duracionAterrizaje; t += Time.deltaTime)
        {
            float k = t / duracionAterrizaje;
            float e = Mathf.SmoothStep(0f, 1f, k);
            Vector3 pos = Bezier(inicio, control, posado, e);
            Quaternion rot = Quaternion.Slerp(rotInicio, rotFinal, Mathf.SmoothStep(0f, 1f, k * 1.3f));
            moto.SetPositionAndRotation(pos, rot);
            if (cuerpo != null) { cuerpo.position = pos; cuerpo.rotation = rot; }

            if (camara != null)
            {
                float c = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k * 1.3f));
                camara.transform.position = Vector3.Lerp(camInicio, camPlano, c);
                Quaternion mira = Quaternion.LookRotation((pos + Vector3.up) - camara.transform.position);
                camara.transform.rotation = Quaternion.Slerp(camRotInicio, mira, c);
            }
            yield return null;
        }

        // Rebote al posarse.
        for (float t = 0f; t < 0.6f; t += Time.deltaTime)
        {
            float rebote = Mathf.Sin(t / 0.6f * Mathf.PI * 2f) * Mathf.Exp(-t * 6f) * 0.2f;
            moto.position = posado + Vector3.up * rebote;
            if (cuerpo != null) cuerpo.position = moto.position;
            yield return null;
        }

        // Cámara normal otra vez, detrás del repartidor; ya puede bajarse.
        if (seguimiento != null)
        {
            seguimiento.enabled = true;
            seguimiento.Colocar();
        }
        if (repartidor != null) repartidor.EntradaBloqueada = false;
        var ruta = ProgresoRuta.Instancia;
        if (ruta != null && zonaCompuerta != null)
        {
            ruta.ObjetivoForzado = zonaCompuerta.bounds.center;
            ruta.NombreForzado = "VE A LA COMPUERTA DE LA NAVE";
        }
        if (hud != null) hud.FijarAviso("Presiona E para bajarte de la moto");
        fase = Fase.Bajarse;
    }

    // ------------------------------------------------------------------ entrega

    private void AlLlegarALaCompuerta(Collider otro)
    {
        if (fase != Fase.Caminar) return;
        var quien = otro.GetComponentInParent<ConductorMoto>();
        if (quien == null || quien.Montado) return;
        fase = Fase.Entregado;
        StartCoroutine(Entregar());
    }

    private IEnumerator Entregar()
    {
        if (hud != null) hud.FijarAviso(null);
        var ruta = ProgresoRuta.Instancia;
        if (ruta != null) { ruta.ObjetivoForzado = null; ruta.NombreForzado = null; }

        // Quieto y mirando a la cámara para celebrar.
        Transform cuerpo = repartidor.transform;
        repartidor.EntradaBloqueada = true;
        var caminar = repartidor.GetComponent<ControladorRepartidor>();
        if (caminar != null) caminar.enabled = false;
        var animator = repartidor.GetComponent<Animator>();

        var seguimiento = FindAnyObjectByType<CamaraSeguimiento>();
        if (seguimiento != null) seguimiento.enabled = false;
        Camera camara = Camera.main;

        // Plano de frente: la cámara entre el repartidor y la plataforma, con la compuerta detrás de él.
        Vector3 haciaAfuera = puerta != null ? Vector3.ProjectOnPlane(cuerpo.position - puerta.position, Vector3.up).normalized : -cuerpo.forward;
        if (haciaAfuera.sqrMagnitude < 0.01f) haciaAfuera = Vector3.back;
        Vector3 camDestino = cuerpo.position + haciaAfuera * 5.5f + Vector3.up * 2f;
        Vector3 camInicio = camara != null ? camara.transform.position : Vector3.zero;
        Quaternion camRotInicio = camara != null ? camara.transform.rotation : Quaternion.identity;

        // La compuerta se abre y la caja entra.
        StartCoroutine(AbrirPuerta());
        StartCoroutine(CajaEntra(cuerpo.position + Vector3.up * 1.3f));

        Quaternion girarA = Quaternion.LookRotation(haciaAfuera);
        for (float t = 0f; t < 0.8f; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / 0.8f);
            cuerpo.rotation = Quaternion.Slerp(cuerpo.rotation, girarA, k);
            MoverCamara(camara, camInicio, camRotInicio, camDestino, cuerpo.position + Vector3.up * 1.2f, k);
            yield return null;
        }

        // ¡Victoria!
        if (animator != null)
        {
            animator.SetFloat("Velocidad", 0f);
            animator.SetTrigger("Victoria");
        }
        if (GestorCamino.Instancia != null) GestorCamino.Instancia.Avisar("¡Pizza entregada!");
        StartCoroutine(Fuegos(puerta != null ? puerta.position + Vector3.up * 6f : cuerpo.position + Vector3.up * 8f));
        if (subtitulo != null)
        {
            AudioJuego.Aviso();
            StartCoroutine(subtitulo.Mostrar("Jefe", Texto(felicitacion), 0.6f));
        }

        for (float t = 0f; t < duracionCelebracion; t += Time.deltaTime)
        {
            if (camara != null)
            {
                // La cámara se aleja despacio, como en un final de película.
                camara.transform.position += (haciaAfuera * 0.5f + Vector3.up * 0.25f) * Time.deltaTime;
                camara.transform.rotation = Quaternion.Slerp(camara.transform.rotation,
                    Quaternion.LookRotation(cuerpo.position + Vector3.up * 1.2f - camara.transform.position), 3f * Time.deltaTime);
            }
            yield return null;
        }

        if (GestorCamino.Instancia != null) GestorCamino.Instancia.Ganar();
    }

    private IEnumerator AbrirPuerta()
    {
        if (puerta == null) yield break;
        // Primero se hunde un poco en la pared y luego sube escondiéndose dentro de la torre.
        Vector3 cerrada = puerta.position;
        Vector3 adentro = cerrada + puerta.forward * 0.45f;
        Vector3 abierta = adentro + Vector3.up * (puerta.lossyScale.y * 0.95f);
        for (float t = 0f; t < 0.25f; t += Time.deltaTime)
        {
            puerta.position = Vector3.Lerp(cerrada, adentro, t / 0.25f);
            yield return null;
        }
        for (float t = 0f; t < 0.8f; t += Time.deltaTime)
        {
            puerta.position = Vector3.Lerp(adentro, abierta, Mathf.SmoothStep(0f, 1f, t / 0.8f));
            yield return null;
        }
        puerta.position = abierta;
    }

    private IEnumerator CajaEntra(Vector3 desde)
    {
        var caja = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(caja.GetComponent<Collider>());
        caja.name = "Caja_Pizza";
        caja.transform.localScale = new Vector3(0.9f, 0.15f, 0.9f);
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.SetColor("_BaseColor", new Color(0.82f, 0.62f, 0.38f));
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", new Color(0.4f, 0.22f, 0.06f));
        caja.GetComponent<Renderer>().sharedMaterial = mat;

        Vector3 hacia = puerta != null ? puerta.position + puerta.forward * -0.1f + Vector3.forward * 2f : desde + Vector3.forward * 3f;
        yield return new WaitForSeconds(0.3f);
        for (float t = 0f; t < 1.3f; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / 1.3f);
            caja.transform.position = Vector3.Lerp(desde, hacia, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 1f;
            caja.transform.rotation = Quaternion.Euler(0f, k * 360f, 0f);
            caja.transform.localScale = new Vector3(0.9f, 0.15f, 0.9f) * Mathf.Lerp(1f, 0.3f, k * k);
            yield return null;
        }
        Destroy(caja);
    }

    private IEnumerator Fuegos(Vector3 centro)
    {
        for (int i = 0; i < 8; i++)
        {
            Vector3 p = centro + new Vector3(Random.Range(-12f, 12f), Random.Range(0f, 8f), Random.Range(-6f, 6f));
            EfectosEntrega.Estallido(p, EfectosEntrega.ColoresEmpresa[i % EfectosEntrega.ColoresEmpresa.Length], materialBrillo);
            if (sonidoFuegos != null) fuente.PlayOneShot(sonidoFuegos, 0.8f);
            yield return new WaitForSeconds(Random.Range(0.25f, 0.5f));
        }
    }

    private static void MoverCamara(Camera camara, Vector3 desde, Quaternion rotDesde, Vector3 hacia, Vector3 mirar, float k)
    {
        if (camara == null) return;
        camara.transform.position = Vector3.Lerp(desde, hacia, k);
        camara.transform.rotation = Quaternion.Slerp(rotDesde, Quaternion.LookRotation(mirar - camara.transform.position), k);
    }

    private static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, float t)
    {
        float u = 1f - t;
        return u * u * a + 2f * u * t * b + t * t * c;
    }

    private string Texto(string plantilla)
    {
        string nombre = DatosJugador.Nombre;
        nombre = string.IsNullOrEmpty(nombre)
            ? nombrePorDefecto
            : CultureInfo.CurrentCulture.TextInfo.ToTitleCase(nombre.Trim().ToLowerInvariant());
        return plantilla.Replace("{nombre}", nombre);
    }
}
