using UnityEngine;

/// <summary>
/// Efectos del nivel de espacio. La montaña no tiene este componente, así que allí no suena nada.
/// </summary>
public class SonidosNivel : MonoBehaviour
{
    public static SonidosNivel Instancia { get; private set; }

    [SerializeField] private AudioClip explosion;
    [SerializeField] private AudioClip golpe;
    [SerializeField, Range(0f, 1f)] private float volumenExplosion = 0.9f;
    [SerializeField, Range(0f, 1f)] private float volumenGolpe = 0.85f;

    private AudioSource fuente;

    private void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            enabled = false;
            return;
        }
        Instancia = this;

        fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.spatialBlend = 0f;
    }

    private void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }

    public void ReproducirExplosion()
    {
        if (explosion != null && fuente != null) fuente.PlayOneShot(explosion, volumenExplosion);
    }

    public void ReproducirGolpe()
    {
        if (golpe != null && fuente != null) fuente.PlayOneShot(golpe, volumenGolpe);
    }
}
