using System.Collections;
using UnityEngine;

/// <summary>
/// Sonidos del menú: música y viento de fondo en bucle, y los sonidos de los botones
/// (pasar por encima y hacer clic). Hay uno en el Canvas del menú.
/// </summary>
public class SonidosMenu : MonoBehaviour
{
    public static SonidosMenu Instancia { get; private set; }

    [Header("Fondo (en bucle)")]
    [SerializeField] private AudioClip musica;
    [Range(0f, 1f)] [SerializeField] private float volumenMusica = 0.45f;
    [SerializeField] private AudioClip ambiente;
    [Range(0f, 1f)] [SerializeField] private float volumenAmbiente = 0.25f;
    [Tooltip("Segundos que tarda en subir el volumen al abrir el menú.")]
    [SerializeField] private float subidaInicial = 2f;

    [Header("Botones")]
    [SerializeField] private AudioClip sonidoResaltar;
    [SerializeField] private AudioClip sonidoClic;
    [Range(0f, 1f)] [SerializeField] private float volumenBotones = 0.6f;

    private AudioSource fuenteMusica;
    private AudioSource fuenteAmbiente;
    private AudioSource fuenteBotones;

    private void Awake()
    {
        Instancia = this;
        fuenteMusica = CrearFuente(musica, true);
        fuenteAmbiente = CrearFuente(ambiente, true);
        fuenteBotones = CrearFuente(null, false);
        fuenteBotones.volume = 1f; // PlayOneShot se multiplica por este volumen
    }

    private void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }

    private void Start()
    {
        if (fuenteMusica.clip != null) { fuenteMusica.Play(); StartCoroutine(Volumen(fuenteMusica, 0f, volumenMusica, subidaInicial)); }
        if (fuenteAmbiente.clip != null) { fuenteAmbiente.Play(); StartCoroutine(Volumen(fuenteAmbiente, 0f, volumenAmbiente, subidaInicial)); }
    }

    public void Resaltar() => Sonar(sonidoResaltar, 0.75f);

    public void Clic() => Sonar(sonidoClic, 1f);

    /// <summary>Baja la música y el viento (por ejemplo antes de cambiar de escena).</summary>
    public void Apagar(float duracion)
    {
        StopAllCoroutines();
        StartCoroutine(Volumen(fuenteMusica, fuenteMusica.volume, 0f, duracion));
        StartCoroutine(Volumen(fuenteAmbiente, fuenteAmbiente.volume, 0f, duracion));
    }

    private void Sonar(AudioClip clip, float volumen)
    {
        if (clip == null) return;
        fuenteBotones.pitch = Random.Range(0.96f, 1.04f);
        fuenteBotones.PlayOneShot(clip, volumen * volumenBotones);
    }

    private AudioSource CrearFuente(AudioClip clip, bool enBucle)
    {
        var fuente = gameObject.AddComponent<AudioSource>();
        fuente.clip = clip;
        fuente.loop = enBucle;
        fuente.playOnAwake = false;
        fuente.spatialBlend = 0f;
        fuente.volume = 0f;
        return fuente;
    }

    private static IEnumerator Volumen(AudioSource fuente, float desde, float hasta, float duracion)
    {
        for (float t = 0f; t < duracion; t += Time.unscaledDeltaTime)
        {
            fuente.volume = Mathf.Lerp(desde, hasta, t / duracion);
            yield return null;
        }
        fuente.volume = hasta;
    }
}
