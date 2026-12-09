using UnityEngine;

/// <summary>
/// Audio general del juego: música de fondo, sonido ambiente y efectos.
/// Se crea solo y sobrevive a los cambios de escena, así la música no se corta al pasar de nivel.
/// Los clips y volúmenes se configuran en ConfiguracionJuego.
/// </summary>
public class AudioJuego : MonoBehaviour
{
    private static AudioJuego instancia;

    private AudioSource musica;
    private AudioSource ambiente;
    private AudioSource efectos;

    public static AudioJuego Asegurar()
    {
        if (instancia != null) return instancia;

        var objeto = new GameObject("AudioJuego");
        DontDestroyOnLoad(objeto);
        instancia = objeto.AddComponent<AudioJuego>();
        return instancia;
    }

    private void Awake()
    {
        musica = CrearFuente(true);
        ambiente = CrearFuente(true);
        efectos = CrearFuente(false);
    }

    private AudioSource CrearFuente(bool repetir)
    {
        AudioSource fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.loop = repetir;
        fuente.spatialBlend = 0f;
        return fuente;
    }

    /// <summary>Pone la música y el ambiente que corresponden a la escena que acaba de cargar.</summary>
    public void ConfigurarEscena(string escena, ConfiguracionJuego cfg)
    {
        if (cfg.Musica != null && cfg.TieneMusica(escena))
        {
            // Si ya sonaba la misma música (venimos de otro nivel), no se reinicia.
            if (musica.clip != cfg.Musica) musica.clip = cfg.Musica;
            musica.volume = cfg.VolumenMusica;
            if (!musica.isPlaying) musica.Play();
        }
        else
        {
            musica.Stop();
        }

        ConfiguracionJuego.Ambiente amb = cfg.AmbienteDe(escena);
        if (amb != null && amb.clip != null)
        {
            if (ambiente.clip != amb.clip) ambiente.clip = amb.clip;
            ambiente.volume = amb.volumen;
            if (!ambiente.isPlaying) ambiente.Play();
        }
        else
        {
            ambiente.Stop();
        }
    }

    private static void Efecto(AudioClip clip, float volumen)
    {
        if (clip == null) return;
        Asegurar().efectos.PlayOneShot(clip, volumen);
    }

    public static void Golpe()
    {
        ConfiguracionJuego c = ConfiguracionJuego.Actual;
        if (c != null) Efecto(c.Golpe, c.VolumenGolpe);
    }

    public static void Explosion()
    {
        ConfiguracionJuego c = ConfiguracionJuego.Actual;
        if (c != null) Efecto(c.Explosion, c.VolumenExplosion);
    }

    /// <summary>Aviso de mensaje (celular): pedidos recogidos y entregados.</summary>
    public static void Aviso()
    {
        ConfiguracionJuego c = ConfiguracionJuego.Actual;
        if (c != null) Efecto(c.Aviso, c.VolumenAviso);
    }

    public static void Victoria()
    {
        ConfiguracionJuego c = ConfiguracionJuego.Actual;
        if (c != null) Efecto(c.Victoria, c.VolumenVictoria);
    }
}
