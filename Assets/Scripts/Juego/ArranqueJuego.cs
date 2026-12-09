using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Arranca solo con el juego (no va en ninguna escena). Cada vez que carga una escena:
/// - pone la música y el ambiente que le tocan (AudioJuego),
/// - reinicia el avance si es el menú principal,
/// - si la escena está en la lista de niveles de ConfiguracionJuego, le agrega la pantalla de
///   fin de nivel (PantallaFinNivel) y, en los niveles de entregas, los sonidos de la ruta.
/// Así los niveles no necesitan ningún objeto extra y nadie tiene que tocar las escenas de otros.
/// </summary>
public static class ArranqueJuego
{
    private static bool avisoFaltaConfig;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Iniciar()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;
        SceneManager.sceneLoaded += AlCargarEscena;
        Configurar(SceneManager.GetActiveScene()); // la escena inicial ya estaba cargada
    }

    private static void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        if (modo == LoadSceneMode.Single) Configurar(escena);
    }

    private static void Configurar(Scene escena)
    {
        ConfiguracionJuego cfg = ConfiguracionJuego.Actual;
        if (cfg == null)
        {
            if (!avisoFaltaConfig)
            {
                avisoFaltaConfig = true;
                Debug.LogWarning("Falta Assets/Resources/ConfiguracionJuego.asset: no habrá música ni pantalla de fin de nivel.");
            }
            return;
        }

        string nivel = ProgresoJuego.NivelDe(escena.name); // las copias de prueba cuentan como su nivel
        AudioJuego.Asegurar().ConfigurarEscena(nivel, cfg);

        if (escena.name == cfg.EscenaMenu) ProgresoJuego.Reiniciar();

        if (ProgresoJuego.IndiceDe(nivel) < 0) return;

        new GameObject("FinDeNivel").AddComponent<PantallaFinNivel>();
        new GameObject("SonidosRuta").AddComponent<SonidosRuta>();
    }
}
