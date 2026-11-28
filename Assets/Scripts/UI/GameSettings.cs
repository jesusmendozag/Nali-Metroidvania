using UnityEngine;

// Ajustes persistentes compartidos por el menú principal y el menú de pausa.
public static class GameSettings
{
    const string VOLUME_KEY = "volume";
    const string FULLSCREEN_KEY = "fullscreen";

    public const string ControlsText =
        "<align=left><line-height=118%>" +
        "<color=#9FD8C8>- BASICOS -</color>\n" +
        "<color=#F5C95A>MOVERSE</color><pos=30%>A / D  -  Flechas  -  Stick\n" +
        "<color=#F5C95A>SALTAR</color><pos=30%>Espacio  -  Boton A  (mantener = mas alto)\n" +
        "<color=#F5C95A>ATACAR</color><pos=30%>J  -  Clic izquierdo  -  Boton X\n" +
        "<color=#F5C95A>PISOTON</color><pos=30%>Cae encima de un enemigo\n" +
        "<color=#F5C95A>PAUSA</color><pos=30%>Esc  -  Start\n\n" +
        "<color=#9FD8C8>- NAHUALES -</color>\n" +
        "<color=#5CFF8C>QUETZAL</color><pos=30%>Espacio en el aire  -  Doble salto\n" +
        "<color=#FFC74D>JAGUAR</color><pos=30%>Manten J y suelta  -  Ataque fuerte\n" +
        "<color=#C79A6B>ARMADILLO</color><pos=30%>K  -  RB  -  Parry (bloquea y devuelve)\n" +
        "<color=#FF8CBF>AJOLOTE</color><pos=30%>H  -  LB  -  Curarse  (50 tonalli)\n" +
        "<color=#F2F2FF>AGUILA</color><pos=30%>L  -  Clic derecho  -  Y  -  Pluma  (25 tonalli)\n" +
        "<size=80%><color=#9FD8C8>El tonalli se recarga golpeando enemigos</color></size>";

    public static float Volume
    {
        get => PlayerPrefs.GetFloat(VOLUME_KEY, 0.8f);
        set { PlayerPrefs.SetFloat(VOLUME_KEY, value); AudioListener.volume = value; }
    }

    public static bool Fullscreen
    {
        get => PlayerPrefs.GetInt(FULLSCREEN_KEY, Screen.fullScreen ? 1 : 0) == 1;
        set { PlayerPrefs.SetInt(FULLSCREEN_KEY, value ? 1 : 0); Screen.fullScreen = value; }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Apply()
    {
        AudioListener.volume = Volume;
    }
}
