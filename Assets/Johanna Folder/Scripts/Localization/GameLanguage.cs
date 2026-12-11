using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public enum GameLanguageId
{
    English = 0,
    Spanish = 1
}

/// <summary>
/// Idioma del juego: ingles o espanol. La eleccion se guarda entre partidas.
/// Los textos de la UI estan escritos en ingles y aqui se traducen al espanol.
/// Al cargar cada escena se agrega solo LocalizedTMPText a los textos y LocalizedSprite
/// a las placas de titulo, asi que no hay que tocar las escenas ni los scripts de la UI.
/// </summary>
public static class GameLanguage
{
    const string PrefKey = "CoralRescue.Language";
    const string SpanishSpritesFolder = "LocalizedES/";

    static bool _loaded;
    static bool _hooked;
    static GameLanguageId _current;
    static List<(Regex regex, string spanish, string[] slots)> _patterns;

    public static event Action Changed;

    public static GameLanguageId Current
    {
        get
        {
            EnsureLoaded();
            return _current;
        }
    }

    public static void Set(GameLanguageId language)
    {
        EnsureLoaded();
        if (_current == language)
        {
            return;
        }

        _current = language;
        PlayerPrefs.SetInt(PrefKey, (int)language);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    /// <summary>
    /// Devuelve el texto en el idioma actual. Si no esta en la tabla, lo deja igual.
    /// </summary>
    public static string Translate(string english)
    {
        if (string.IsNullOrEmpty(english))
        {
            return english;
        }

        if (Current == GameLanguageId.English)
        {
            return EnglishFixes.TryGetValue(english, out string fixedText) ? fixedText : english;
        }

        if (Spanish.TryGetValue(english, out string spanish))
        {
            return spanish;
        }

        // Textos con numeros, por ejemplo "3 corals need cleaning!"
        foreach (var pattern in Patterns)
        {
            Match match = pattern.regex.Match(english);
            if (!match.Success)
            {
                continue;
            }

            var args = new object[pattern.slots.Length];
            for (int i = 0; i < pattern.slots.Length; i++)
            {
                args[i] = match.Groups["p" + i].Success ? match.Groups["p" + i].Value : string.Empty;
            }
            return string.Format(pattern.spanish, args);
        }

        return english;
    }

    public static bool HasSpanishSprite(Sprite sprite)
    {
        return sprite != null && SpanishSprites.Contains(SpriteKey(sprite));
    }

    public static Sprite LoadSpanishSprite(Sprite english)
    {
        return HasSpanishSprite(english) ? Resources.Load<Sprite>(SpanishSpritesFolder + SpriteKey(english)) : null;
    }

    static string SpriteKey(Sprite sprite)
    {
        return SpanishSprites.Contains(sprite.name) || sprite.texture == null ? sprite.name : sprite.texture.name;
    }

    static void EnsureLoaded()
    {
        if (_loaded)
        {
            return;
        }

        _loaded = true;
        _current = PlayerPrefs.GetInt(PrefKey, 0) == (int)GameLanguageId.Spanish
            ? GameLanguageId.Spanish
            : GameLanguageId.English;
    }

    static List<(Regex regex, string spanish, string[] slots)> Patterns
    {
        get
        {
            if (_patterns != null)
            {
                return _patterns;
            }

            _patterns = new List<(Regex, string, string[])>();
            foreach (KeyValuePair<string, string> entry in Spanish)
            {
                if (!entry.Key.Contains("{0}"))
                {
                    continue;
                }

                string expression = Regex.Escape(entry.Key);
                int slots = 0;
                for (int i = 0; i < 4; i++)
                {
                    string slot = Regex.Escape("{" + i + "}");
                    if (expression.Contains(slot))
                    {
                        expression = expression.Replace(slot, "(?<p" + i + ">.+?)");
                        slots = i + 1;
                    }
                }
                _patterns.Add((new Regex("^" + expression + "$"), entry.Value, new string[slots]));
            }
            return _patterns;
        }
    }

    // ------------------------------------------------------------------ montaje automatico
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        _loaded = false;
        _hooked = false;
        Changed = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (!_hooked)
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            _hooked = true;
        }

        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            AttachTo(SceneManager.GetSceneAt(i));
        }
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AttachTo(scene);
    }

    static void AttachTo(Scene scene)
    {
        if (!scene.isLoaded)
        {
            return;
        }

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.GetComponent<LocalizedTMPText>() == null)
                {
                    text.gameObject.AddComponent<LocalizedTMPText>();
                }
            }

            foreach (Image image in root.GetComponentsInChildren<Image>(true))
            {
                if (HasSpanishSprite(image.sprite) && image.GetComponent<LocalizedSprite>() == null)
                {
                    image.gameObject.AddComponent<LocalizedSprite>();
                }
            }
        }
    }

    // ------------------------------------------------------------------ tablas
    // Imagenes con el texto dibujado (placas de titulo y la etiqueta de vida del HUD):
    // su version en espanol esta en Resources/LocalizedES
    static readonly HashSet<string> SpanishSprites = new HashSet<string>
    {
        "settings_plate", "credits_plate", "htp_plate", "pause_plate", "go_plate", "lc_plate", "gc_plate",
        "hud_health_label"
    };

    // Textos que en el juego quedaron en espanol aunque el idioma sea ingles
    static readonly Dictionary<string, string> EnglishFixes = new Dictionary<string, string>
    {
        { "Un enemigo se aproxima", "An enemy is approaching!" }
    };

    static readonly Dictionary<string, string> Spanish = new Dictionary<string, string>
    {
        // Menu principal y botones
        { "Play", "Jugar" },
        { "Settings", "Ajustes" },
        { "Credits", "Créditos" },
        { "Quit", "Salir" },
        { "Start", "Empezar" },
        { "Retry", "Reintentar" },
        { "Main Menu", "Menú principal" },
        { "Resume", "Continuar" },
        { "Next Level", "Siguiente nivel" },
        { "How to Play", "Cómo jugar" },
        { "Back", "Volver" },
        { "Generation Final Project", "Proyecto final de Generation" },

        // Creditos
        { "Narrative & UI Art", "Narrativa y arte de UI" },
        { "UI Design & Programming, GDD", "Diseño y programación de UI y GDD" },
        { "Programming & VFX", "Programación y VFX" },
        { "Level Design", "Diseño de niveles" },
        { "Sound, PM & DevOps", "Sonido, PM y DevOps" },
        { "Group 5 - Generation Final Project", "Grupo 5 - Proyecto final de Generation" },

        // Ajustes
        { "MUSIC", "MÚSICA" },
        { "SOUND EFFECTS", "EFECTOS DE SONIDO" },
        { "LANGUAGE", "IDIOMA" },

        // Como jugar
        { "GOAL", "OBJETIVO" },
        { "CONTROLS", "CONTROLES" },
        { "Clean the coral", "Limpia el coral" },
        { "Spray the oil off the corals", "Quita el petróleo de los corales con el spray" },
        { "Catch the trash", "Atrapa la basura" },
        { "Don't let falling trash hit the reef", "No dejes que la basura caiga al arrecife" },
        { "Stop the lionfish", "Detén al pez león" },
        { "Catch them before they attack the coral", "Atrápalos antes de que ataquen el coral" },
        { "Face the octopus", "Enfrenta al pulpo" },
        { "Watch out for its ink!", "¡Cuidado con su tinta!" },
        { "Change tool", "Cambiar herramienta" },
        { "Hold TAB, point at a tool and let go", "Mantén TAB, apunta a una herramienta y suelta" },
        { "Use tool", "Usar herramienta" },
        { "Aim with the mouse and left click", "Apunta con el mouse y haz clic izquierdo" },
        { "Reload", "Recargar" },
        { "Press R or right click", "Presiona R o clic derecho" },
        { "Look around", "Mirar alrededor" },
        { "Move the mouse to the screen edges", "Lleva el mouse a los bordes de la pantalla" },

        // Fin de nivel y de partida
        { "The reef ran out of health", "El arrecife se quedó sin vida" },
        { "Trash Collected", "Basura recogida" },
        { "Health Lost", "Vida perdida" },
        { "Bonus Points", "Puntos extra" },
        { "Total Trash", "Basura total" },
        { "Reef Health", "Vida del arrecife" },
        { "Total Points", "Puntos totales" },

        // HUD
        { "Spray", "Limpiar" },
        { "Collect", "Recoger" },
        { "Hunt", "Cazar" },
        { "Release TAB to equip", "Suelta TAB para equipar" },
        { "Coral getting dirty!", "¡Un coral se está ensuciando!" },
        { "A coral needs cleaning!", "¡Un coral necesita limpieza!" },
        { "{0} corals need cleaning!", "¡{0} corales necesitan limpieza!" },
        { "Coral getting dirty: {0}", "Coral ensuciándose: {0}" },
        { "{0} corals dirty! Latest: {1}", "¡{0} corales sucios! Último: {1}" },
        { "{0} coral zone(s) getting dirty!", "¡{0} zona(s) de coral ensuciándose!" },
        { "Unknown Zone", "Zona desconocida" },
        { "An enemy is approaching!", "¡Se acerca un enemigo!" },
        { "Un enemigo se aproxima", "¡Se acerca un enemigo!" },

        // Tutorial (nivel cero)
        { "Skip tutorial", "Saltar tutorial" },
        { "Welcome, diver!", "¡Bienvenido, buzo!" },
        { "The reef needs your help. Let's learn the basics.", "El arrecife necesita tu ayuda. Aprendamos lo básico." },
        { "Move the mouse to the edges of the screen to turn.", "Lleva el mouse a los bordes de la pantalla para girar." },
        { "Collect the trash", "Recoge la basura" },
        { "Trash is falling! Point at it and click to pick it up.", "¡Está cayendo basura! Apúntale y haz clic para recogerla." },
        { "Change tools", "Cambia de herramienta" },
        { "Hold TAB, move the mouse to Spray and let go of TAB.", "Mantén TAB, lleva el mouse a Limpiar y suelta TAB." },
        { "Oil hit a coral! Hold click on it until it's clean.", "¡Le cayó petróleo a un coral! Mantén el clic sobre él hasta que quede limpio." },
        { "Grab the harpoon", "Toma el arpón" },
        { "Hold TAB again and choose Hunt.", "Mantén TAB otra vez y elige Cazar." },
        { "A lionfish is hurting the reef. Aim at it and click.", "Un pez león está dañando el arrecife. Apúntale y haz clic." },
        { "Press R or right click to reload.", "Presiona R o clic derecho para recargar." },
        { "All set!", "¡Todo listo!" },
        { "Protect the reef until time runs out. Good luck!", "Protege el arrecife hasta que se acabe el tiempo. ¡Suerte!" },
        { "Nice!", "¡Muy bien!" },
        { "Can't find it? Check the radar.", "¿No lo encuentras? Mira el radar." },
        { "Out of ammo! Press R to reload.", "¡Sin munición! Presiona R para recargar." },
        { "Ink!", "¡Tinta!" },
        { "Switch to Spray and spray anywhere on the screen to clean it.", "Cambia a Limpiar y rocía cualquier parte de la pantalla para quitarla." },
        { "Watch out for its ink! Spray to clean it", "¡Cuidado con su tinta! Límpiala con el spray" },

        // Inicio de nivel
        { "Trash is falling!", "¡Está cayendo basura!" },
        { "Collect it before it hits the reef.", "Recógela antes de que toque el arrecife." },
        { "Oil is falling on the corals!", "¡Está cayendo petróleo sobre los corales!" },
        { "Clean them with the Spray before they get too dirty.", "Límpialos con el spray antes de que se ensucien demasiado." },
        { "Lionfish are coming!", "¡Llegan los peces león!" },
        { "They hurt the coral. Catch them with the Harpoon.", "Dañan el coral. Atrápalos con el arpón." },
        { "The octopus is coming!", "¡Se acerca el pulpo!" },
        { "Hit it 3 times with the Harpoon and spray away its ink.", "Dale 3 veces con el arpón y quita su tinta con el spray." },
        { "Protect the reef for {0}", "Protege el arrecife durante {0}" },
        { "Let's go!", "¡Vamos!" },
        // Cómic de inicio
        { "In the Colombian Caribbean lives an old diver who has protected the reef all his life.", "En el Caribe colombiano vive un viejo buzo que ha cuidado el arrecife toda su vida." },
        { "One morning, the phone rang with bad news.", "Una mañana, el teléfono sonó con malas noticias." },
        { "The reef is getting sick: trash, oil and invasive lionfish are destroying it.", "El arrecife se está enfermando: la basura, el petróleo y el pez león invasor lo están destruyendo." },
        { "And the pollution woke up a giant octopus from the deep.", "Y la contaminación despertó a un pulpo gigante de las profundidades." },
        { "If the reef runs out of life, it will be lost forever.", "Si el arrecife se queda sin vida, se perderá para siempre." },
        { "RING!\nRING!", "¡RING!\n¡RING!" },
        { "Time to\ndive in!", "¡A\nbucear!" },
        { "Next", "Siguiente" },
        { "Let's dive!", "¡A bucear!" },
        { "Skip ›", "Saltar ›" }
    };
}
