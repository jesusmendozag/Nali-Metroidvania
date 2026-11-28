using UnityEngine;

// Ajustes persistentes compartidos por el menú principal y el menú de pausa.
public static class GameSettings
{
    const string VOLUME_KEY = "volume";
    const string FULLSCREEN_KEY = "fullscreen";

    public const string ControlsText =
        "<align=left><line-height=130%>" +
        "<color=#F5C95A>MOVERSE</color><pos=36%>A / D  -  Flechas  -  Stick\n" +
        "<color=#F5C95A>SALTAR</color><pos=36%>Espacio  -  Boton A\n" +
        "<pos=36%><size=75%><color=#9FD8C8>Manten pulsado = salto mas alto</color></size>\n" +
        "<color=#F5C95A>ATACAR</color><pos=36%>J  -  Clic izquierdo  -  Boton X\n" +
        "<color=#F5C95A>PISOTON</color><pos=36%>Cae encima de un enemigo\n" +
        "<color=#F5C95A>PAUSA</color><pos=36%>Esc  -  Start";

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
