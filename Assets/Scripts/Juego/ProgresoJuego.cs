using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Avance del jugador durante una partida: orden de los niveles y resultado de cada uno.
/// Vive solo en memoria; se reinicia al volver al menú principal.
/// </summary>
public static class ProgresoJuego
{
    public struct Resultado
    {
        public int estrellas; // 1-5
        public int puntos;
    }

    private static readonly Dictionary<string, Resultado> resultados = new Dictionary<string, Resultado>();

    /// <summary>Empieza una partida nueva.</summary>
    public static void Reiniciar() => resultados.Clear();

    /// <summary>Guarda (o reemplaza, si se repite el nivel) el resultado de un nivel.</summary>
    public static void Registrar(string escena, int estrellas, int puntos)
    {
        resultados[escena] = new Resultado { estrellas = Mathf.Clamp(estrellas, 1, 5), puntos = puntos };
    }

    public static int PuntosTotales
    {
        get
        {
            int total = 0;
            foreach (Resultado r in resultados.Values) total += r.puntos;
            return total;
        }
    }

    public static float EstrellasPromedio
    {
        get
        {
            if (resultados.Count == 0) return 0f;
            float suma = 0f;
            foreach (Resultado r in resultados.Values) suma += r.estrellas;
            return suma / resultados.Count;
        }
    }

    /// <summary>Posición de la escena en el orden de niveles, o -1 si no es un nivel.</summary>
    public static int IndiceDe(string escena)
    {
        ConfiguracionJuego cfg = ConfiguracionJuego.Actual;
        if (cfg == null) return -1;
        for (int i = 0; i < cfg.Niveles.Count; i++)
            if (cfg.Niveles[i].escena == escena) return i;
        return -1;
    }

    /// <summary>
    /// Nivel al que pertenece una escena. Una copia de prueba como "NivelEspacio_Final"
    /// cuenta como "NivelEspacio" (música, pantalla final, número de nivel).
    /// </summary>
    public static string NivelDe(string escena)
    {
        if (IndiceDe(escena) >= 0) return escena;
        ConfiguracionJuego cfg = ConfiguracionJuego.Actual;
        if (cfg == null) return escena;
        foreach (var nivel in cfg.Niveles)
            if (!string.IsNullOrEmpty(nivel.escena) && escena.StartsWith(nivel.escena + "_")) return nivel.escena;
        return escena;
    }

    public static int TotalNiveles => ConfiguracionJuego.Actual != null ? ConfiguracionJuego.Actual.Niveles.Count : 0;

    /// <summary>Escena del nivel que sigue, o null si esta es la última (o no es un nivel).</summary>
    public static string SiguienteNivel(string escena)
    {
        int i = IndiceDe(escena);
        if (i < 0 || i + 1 >= TotalNiveles) return null;
        return ConfiguracionJuego.Actual.Niveles[i + 1].escena;
    }

    public static string TituloDe(string escena)
    {
        int i = IndiceDe(escena);
        return i < 0 ? escena : ConfiguracionJuego.Actual.Niveles[i].titulo;
    }
}
