using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Configuración central del juego: orden de los niveles y audio general.
/// Es un asset que vive en Assets/Resources/ConfiguracionJuego.asset (se carga solo, no hay que
/// ponerlo en ninguna escena). Para cambiar el orden de niveles, reordenen la lista "Niveles".
/// </summary>
[CreateAssetMenu(menuName = "Órbita Express/Configuración del juego", fileName = "ConfiguracionJuego")]
public class ConfiguracionJuego : ScriptableObject
{
    [Serializable]
    public class Nivel
    {
        [Tooltip("Nombre exacto de la escena (debe estar en Build Profiles).")]
        public string escena;
        [Tooltip("Nombre que se muestra al jugador.")]
        public string titulo;
    }

    [Serializable]
    public class Ambiente
    {
        public string escena;
        public AudioClip clip;
        [Range(0f, 1f)] public float volumen = 0.25f;
    }

    [Header("Orden de niveles (el último cierra el turno)")]
    [SerializeField] private string escenaMenu = "MenuPrincipal";
    [SerializeField] private List<Nivel> niveles = new List<Nivel>();

    [Header("Música de fondo")]
    [SerializeField] private AudioClip musica;
    [Range(0f, 1f)] [SerializeField] private float volumenMusica = 0.35f;
    [Tooltip("Escenas donde suena la música. No incluyas las que ya traen la suya (cinemáticas, espacio).")]
    [SerializeField] private List<string> escenasConMusica = new List<string>();

    [Header("Sonido ambiente por escena")]
    [SerializeField] private List<Ambiente> ambientes = new List<Ambiente>();

    [Header("Efectos")]
    [SerializeField] private AudioClip golpe;
    [SerializeField] private AudioClip explosion;
    [SerializeField] private AudioClip aviso;
    [SerializeField] private AudioClip victoria;
    [Range(0f, 1f)] [SerializeField] private float volumenGolpe = 0.85f;
    [Range(0f, 1f)] [SerializeField] private float volumenExplosion = 0.9f;
    [Range(0f, 1f)] [SerializeField] private float volumenAviso = 0.7f;
    [Range(0f, 1f)] [SerializeField] private float volumenVictoria = 0.8f;

    public string EscenaMenu => escenaMenu;
    public IReadOnlyList<Nivel> Niveles => niveles;
    public AudioClip Musica => musica;
    public float VolumenMusica => volumenMusica;
    public AudioClip Golpe => golpe;
    public AudioClip Explosion => explosion;
    public AudioClip Aviso => aviso;
    public AudioClip Victoria => victoria;
    public float VolumenGolpe => volumenGolpe;
    public float VolumenExplosion => volumenExplosion;
    public float VolumenAviso => volumenAviso;
    public float VolumenVictoria => volumenVictoria;

    public bool TieneMusica(string escena) => escenasConMusica.Contains(escena);

    public Ambiente AmbienteDe(string escena)
    {
        foreach (Ambiente a in ambientes)
            if (a.escena == escena) return a;
        return null;
    }

    private static ConfiguracionJuego actual;

    /// <summary>La configuración cargada desde Resources (null si falta el asset).</summary>
    public static ConfiguracionJuego Actual
    {
        get
        {
            if (actual == null) actual = Resources.Load<ConfiguracionJuego>("ConfiguracionJuego");
            return actual;
        }
    }
}
