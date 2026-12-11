using System.Collections;
using Game.Core;
using Game.Flow;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// pantallas del juego
public class MenuFlow : MonoBehaviour
{
    [Header("Screens")]
    [SerializeField] private GameObject _titleScreen;
    [SerializeField] private GameObject _howToPlayScreen;
    [SerializeField] private GameObject _creditsScreen;
    [SerializeField] private GameObject _settingsScreen;
    [SerializeField] private GameObject _pauseScreen;
    [SerializeField] private GameObject _gameOverScreen;
    [SerializeField] private GameObject _levelCompleteScreen;
    [SerializeField] private GameObject _gameCompleteScreen;

    [Header("Game")]
    [SerializeField] private LevelFlowController _levelFlowController;
    [SerializeField] private Canvas _hudCanvas;
    [SerializeField] private Button _hudPauseButton;
    [SerializeField] private FishBonusPopup _fishBonus;
    [SerializeField] private int _totalLevels = 4;

    [Header("Texts")]
    [SerializeField] private TMP_Text _levelTrashText;
    [SerializeField] private TMP_Text _levelHealthText;
    [SerializeField] private TMP_Text _levelBonusText;
    [SerializeField] private TMP_Text _totalTrashText;
    [SerializeField] private TMP_Text _totalHealthText;
    [SerializeField] private TMP_Text _totalPointsText;

    [Header("Level Complete")]
    [SerializeField] private RawImage _blurImage;
    [SerializeField] private int _blurSteps = 4;

    [Header("Audio")]
    [SerializeField] private AudioManager audioManager;

    // no se borran
    private static bool _startPlaying;
    private static int _totalTrash;
    private static int _totalTrashSpawned;
    private static int _totalPoints;

    private GameObject _settingsBackScreen;
    private TutorialFlow _tutorial;
    private LevelIntro _levelIntro;
    private ComicIntro _comic;
    private bool _introOpen;
    private bool _howToFromPause;
    private TitleBackdrop _backdrop;
    private bool _playing;
    private bool _paused;

    private void Awake()
    {
        _backdrop = GetComponent<TitleBackdrop>();
        if (_backdrop == null) _backdrop = gameObject.AddComponent<TitleBackdrop>();
        AddClick(_titleScreen, "Button_Play", ShowComic);
        AddClick(_titleScreen, "Button_Settings", OpenSettingsFromTitle);
        AddClick(_titleScreen, "Button_Credits", ShowCredits);
        AddClick(_titleScreen, "Button_Quit", QuitGame);

        AddClick(_howToPlayScreen, "Button_Start", HowToPlayButton);
        AddClick(_howToPlayScreen, "Icon_Play", HowToPlayButton);

        AddClick(_creditsScreen, "Button_Close", ShowTitle);
        AddClick(_settingsScreen, "Button_Close", CloseSettings);

        AddClick(_pauseScreen, "Button_Resume", Resume);
        AddClick(_pauseScreen, "Icon_Play", Resume);
        AddClick(_pauseScreen, "Button_Close", Resume);
        AddClick(_pauseScreen, "Button_HowToPlay", ShowHowToPlayFromPause);
        AddClick(_pauseScreen, "Icon_HowToPlay", ShowHowToPlayFromPause);
        AddClick(_pauseScreen, "Button_Settings", OpenSettingsFromPause);
        AddClick(_pauseScreen, "Icon_Settings", OpenSettingsFromPause);
        AddClick(_pauseScreen, "Button_MainMenu", GoToMainMenu);
        AddClick(_pauseScreen, "Icon_Menu", GoToMainMenu);

        AddClick(_gameOverScreen, "Button_Retry", Retry);
        AddClick(_gameOverScreen, "Icon_Restart", Retry);
        AddClick(_gameOverScreen, "Button_MainMenu", GoToMainMenu);
        AddClick(_gameOverScreen, "Icon_Menu", GoToMainMenu);

        AddClick(_levelCompleteScreen, "Button_NextLevel", NextLevel);
        AddClick(_levelCompleteScreen, "Icon_Play", NextLevel);

        AddClick(_gameCompleteScreen, "Button_MainMenu", GoToMainMenu);
        AddClick(_gameCompleteScreen, "Icon_Menu", GoToMainMenu);

        _hudPauseButton.onClick.AddListener(Pause);

        SetupVolume("Row_Music", "music_volume", 80f);
        SetupVolume("Row_SoundEffects", "sfx_volume", 80f);

        // tutorial (nivel cero): el pop-up va dentro del HUD
        TutorialFlow tutorialPrefab = Resources.Load<TutorialFlow>("TutorialPanel");
        if (tutorialPrefab != null)
        {
            Transform hud = _hudCanvas.transform.Find("HUD");
            _tutorial = Instantiate(tutorialPrefab, hud != null ? hud : _hudCanvas.transform, false);
        }

        // pantalla de inicio de nivel: va con las demás pantallas
        LevelIntro introPrefab = Resources.Load<LevelIntro>("LevelIntroScreen");
        if (introPrefab != null)
        {
            _levelIntro = Instantiate(introPrefab, transform, false);
            _levelIntro.gameObject.SetActive(false);
        }

        // cómic de inicio (la historia): sale al darle Play, antes de How To Play
        ComicIntro comicPrefab = Resources.Load<ComicIntro>("ComicIntroScreen");
        if (comicPrefab != null)
        {
            _comic = Instantiate(comicPrefab, transform, false);
            _comic.gameObject.SetActive(false);
        }
    }

    private void OnEnable()
    {
        _levelFlowController.LevelLost += HandleLevelLost;
        _levelFlowController.VictorySequenceStarted += HandleVictory;
    }

    private void OnDisable()
    {
        _levelFlowController.LevelLost -= HandleLevelLost;
        _levelFlowController.VictorySequenceStarted -= HandleVictory;
    }

    private void Start()
    {
        if (_startPlaying)
        {
            _startPlaying = false;
            StartGame();
        }
        else
        {
            ShowTitle();
        }
    }

    private void Update()
    {
        // en el editor de Unity la tecla Escape suelta el mouse; si se volvio al juego se encierra otra vez
        if (Keyboard.current.escapeKey.wasReleasedThisFrame && _playing && !_paused && !_introOpen)
            StartCoroutine(ConfineCursor());

        if (!Keyboard.current.escapeKey.wasPressedThisFrame) return;
        if (_introOpen) return; // en la pantalla de inicio de nivel no se pausa

        if (_paused && _settingsScreen.activeSelf) CloseSettings();
        else if (_paused && _howToPlayScreen.activeSelf) HowToPlayButton();
        else if (_paused) Resume();
        else if (_playing) Pause();
    }

    private void Show(GameObject screen)
    {
        _titleScreen.SetActive(screen == _titleScreen);
        _howToPlayScreen.SetActive(screen == _howToPlayScreen);
        _creditsScreen.SetActive(screen == _creditsScreen);
        _settingsScreen.SetActive(screen == _settingsScreen);
        _pauseScreen.SetActive(screen == _pauseScreen);
        _gameOverScreen.SetActive(screen == _gameOverScreen);
        _levelCompleteScreen.SetActive(screen == _levelCompleteScreen);
        _gameCompleteScreen.SetActive(screen == _gameCompleteScreen);
        if (_levelIntro != null) _levelIntro.gameObject.SetActive(screen == _levelIntro.gameObject);
        if (_comic != null) _comic.gameObject.SetActive(screen == _comic.gameObject);

        bool menuOpen = screen != null;
        _hudCanvas.enabled = !menuOpen;

        // congelar el juego (en los menús de inicio no: ahí el arrecife sigue vivo detrás)
        bool liveBackdrop = _backdrop != null && _backdrop.Active;
        // "Reef Saved!" también se congela: el juego queda quieto detrás con la viñeta, como en Game Over
        if (menuOpen && screen != _levelCompleteScreen && !liveBackdrop)
        {
            Time.timeScale = 0f;
        }
        else
        {
            Time.timeScale = 1f;
        }

        if (menuOpen)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            // al volver al juego el mouse se encierra otra vez en la ventana; si queda suelto se sale
            // por el borde y la camara gira lento o se detiene
            Cursor.lockState = CursorLockMode.Confined;
            Cursor.visible = true;
        }
    }

    // se repite unos frames porque el editor suelta el mouse justo despues de la tecla
    private IEnumerator ConfineCursor()
    {
        for (int i = 0; i < 5; i++)
        {
            if (!_playing || _paused) yield break;
            Cursor.lockState = CursorLockMode.Confined;
            Cursor.visible = true;
            yield return null;
        }
    }

    bool _isPlaying = false;
    private void ShowTitle()
    {
        if (_backdrop != null) _backdrop.Begin();
        Show(_titleScreen);
        audioManager.StopGameplayMusic();
        audioManager.StartMenuAudio();
        if (_isPlaying == false)
        {
            _isPlaying = true;
            audioManager.PlayMenuMusic();
        }
    }

    // Play: primero el cómic con la historia y al terminar (o al saltarlo) How To Play
    private void ShowComic()
    {
        if (_comic == null || _comic.Count == 0)
        {
            ShowHowToPlay();
            return;
        }
        Show(_comic.gameObject);
        _comic.Play(ShowHowToPlay);
    }

    private void ShowHowToPlay()
    {
        _howToFromPause = false;
        SetHowToPlayButton("Start");
        // desde el título se ve el arrecife vivo detrás; si no, el fondo azul
        SetHowToPlayBackground(_backdrop == null || !_backdrop.Active);
        Show(_howToPlayScreen);
    }

    // desde la pausa se puede volver a ver cómo jugar; el botón de abajo regresa a la pausa
    private void ShowHowToPlayFromPause()
    {
        _howToFromPause = true;
        SetHowToPlayButton("Back");
        SetHowToPlayBackground(false);
        Show(_howToPlayScreen);
    }

    private void HowToPlayButton()
    {
        if (_howToFromPause)
        {
            _howToFromPause = false;
            Show(_pauseScreen);
        }
        else
        {
            StartGame();
        }
    }

    // desde la pausa se ve el juego detrás con la viñeta, como en Ajustes
    private void SetHowToPlayBackground(bool solid)
    {
        Transform background = _howToPlayScreen.transform.Find("Background");
        if (background != null) background.gameObject.SetActive(solid);
    }

    private void SetHowToPlayButton(string text)
    {
        Transform label = _howToPlayScreen.transform.Find("Button_Start/Label");
        if (label != null) label.GetComponent<TMP_Text>().text = text;
    }

    private void ShowCredits()
    {
        Show(_creditsScreen);
    }

    private void OpenSettingsFromTitle()
    {
        OpenSettings(_titleScreen);
    }

    private void OpenSettingsFromPause()
    {
        OpenSettings(_pauseScreen);
    }

    private void OpenSettings(GameObject backScreen)
    {
        _settingsBackScreen = backScreen;

        // desde pausa se ve el juego
        // Ajustes ya trae su propia viñeta (BackgroundVignette): el fondo solo se usa si no la tiene,
        // así desde el título no quedan dos viñetas encima y se ve igual que Créditos
        bool hasVignette = _settingsScreen.transform.Find("BackgroundVignette") != null;
        _settingsScreen.transform.Find("Background").gameObject.SetActive(backScreen != _pauseScreen && !hasVignette);
        Show(_settingsScreen);
    }

    private void CloseSettings()
    {
        Show(_settingsBackScreen);
    }

    private void StartGame()
    {
        if (_backdrop != null) _backdrop.End();
        Show(null);
        _playing = true;
        _paused = false;

        // la primera vez se juega el tutorial y al terminar arranca el nivel 1
        audioManager.StopMenuMusic();
        audioManager.StartGameplayAudio();
        if (_tutorial != null && _tutorial.ShouldRun) _tutorial.Begin(BeginLevel);
        else BeginLevel();

    }

    // arranca el nivel y lo deja quieto mientras se muestra la pantalla de inicio de nivel
    private void BeginLevel()
    {
        _levelFlowController.StartLevel();
        if (_levelIntro == null) return;

        _introOpen = true;
        Show(_levelIntro.gameObject);
        _levelIntro.Play(LevelProgress.CurrentLevelIndex, _levelFlowController.Duration, () =>
        {
            _introOpen = false;
            Show(null);
        });
    }

    private void Pause()
    {
        if (!_playing || _paused) return;
        _paused = true;
        Show(_pauseScreen);
    }

    private void Resume()
    {
        if (!_paused) return;
        _paused = false;
        Show(null);
    }

    private void HandleLevelLost(LevelConfig config)
    {
        _playing = false;
        _paused = false;
        Show(_gameOverScreen);
    }

    private void HandleVictory(LevelResult result)
    {
        _playing = false;
        _paused = false;

        // los puntos extra son solo por los peces león atrapados en el nivel
        int bonus = _fishBonus != null ? _fishBonus.Points : 0;
        float healthPercent = (1f - result.HealthMissingNormalized) * 100f;
        _totalTrash += result.TrashCollected;
        _totalTrashSpawned += result.TotalTrash;
        _totalPoints += bonus;

        if (LevelProgress.CurrentLevelIndex >= _totalLevels)
        {
            _totalTrashText.text = _totalTrash + "/" + _totalTrashSpawned;
            // vida del arrecife: cómo quedó al terminar el último nivel
            _totalHealthText.text = Mathf.RoundToInt(healthPercent) + "%";
            _totalPointsText.text = _totalPoints.ToString();
            Show(_gameCompleteScreen);
        }
        else
        {
            _levelTrashText.text = result.TrashCollected + "/" + result.TotalTrash;
            _levelHealthText.text = Mathf.RoundToInt(result.HealthMissingNormalized * 100f) + "%";
            _levelBonusText.text = "+" + bonus;
            StartCoroutine(ShowLevelComplete());
        }
    }

    private IEnumerator ShowLevelComplete()
    {
        // foto sin HUD
        _hudCanvas.enabled = false;
        yield return new WaitForEndOfFrame();

        Texture2D photo = ScreenCapture.CaptureScreenshotAsTexture();
        _blurImage.texture = UIBlur.Make(photo, _blurSteps);
        _blurImage.enabled = true;
        Destroy(photo);
        Show(_levelCompleteScreen);
    }

    private void NextLevel()
    {
        LevelProgress.SetLevel(LevelProgress.CurrentLevelIndex + 1);
        _startPlaying = true;
        ReloadScene();
    }

    private void Retry()
    {
        _startPlaying = true;
        ReloadScene();
    }

    private void GoToMainMenu()
    {
        LevelProgress.Reset();
        _totalTrash = 0;
        _totalTrashSpawned = 0;
        _totalPoints = 0;
        _startPlaying = false;
        ReloadScene();
    }

    private void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void ReloadScene()
    {
        audioManager.StopGameplayMusic();
        audioManager.StopMenuMusic();
        Time.timeScale = 1f;
        Scene scene = SceneManager.GetActiveScene();

        // en el editor
#if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
        SceneManager.LoadScene(scene.name);
#endif
    }

    // falta Wwise
    private void SetupVolume(string rowName, string saveKey, float startValue)
    {
        Transform row = _settingsScreen.transform.Find(rowName);
        Slider slider = row.GetComponentInChildren<Slider>(true);

        slider.value = PlayerPrefs.GetFloat(saveKey, startValue);
        slider.onValueChanged.AddListener(value => PlayerPrefs.SetFloat(saveKey, value));
        AddClick(row.gameObject, "Button_Minus", () => slider.value -= 10f);
        AddClick(row.gameObject, "Button_Plus", () => slider.value += 10f);
    }

    private void AddClick(GameObject screen, string buttonName, UnityAction action)
    {
        foreach (Button button in screen.GetComponentsInChildren<Button>(true))
        {
            if (button.name == buttonName) button.onClick.AddListener(action);
        }
    }
}
