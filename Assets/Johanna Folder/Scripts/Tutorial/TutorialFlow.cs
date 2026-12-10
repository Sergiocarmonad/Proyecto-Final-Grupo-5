using System;
using System.Collections;
using System.Collections.Generic;
using Game.Core;
using Game.Flow;
using Game.Player;
using Game.Reef;
using Game.Weapons;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// tutorial (nivel cero): la primera vez que se juega enseña los controles paso a paso
// y al terminar (o al saltarlo) arranca el nivel 1. Cada paso avanza cuando la jugadora hace la acción.
// No cambia los scripts del juego: usa el LevelFlowController con un nivel sin amenazas
// y pone la basura, el petróleo y el pez cuando toca.
public class TutorialFlow : MonoBehaviour
{
    const string DoneKey = "CoralRescue.TutorialDone";
    const string InkTipKey = "CoralRescue.InkTipDone";
    const int TotalSteps = 7;

    // medidas del cuadro: el alto se ajusta al texto
    const float PadTop = 16f, TitleHeight = 46f, HintGap = 6f, PadBottom = 20f, MinPanel = 120f, SkipGap = 10f;

    [Header("Niveles")]
    [SerializeField] private LevelConfig _tutorialLevel;   // nivel cero: sin amenazas solas y con mucho tiempo
    [SerializeField] private LevelConfig _trashFrom;       // de aquí sale la basura (nivel 1)
    [SerializeField] private LevelConfig _fishFrom;        // de aquí sale el pez (nivel 3)

    [Header("Pasos")]
    [SerializeField] private float _lookDegrees = 120f;
    [SerializeField] private float _oilAmount = 0.5f;
    [SerializeField] private float _trashDistance = 7f;
    [SerializeField] private float _radarHintDelay = 7f;
    [SerializeField] private float _niceSeconds = 1.2f;

    [Header("UI")]
    [SerializeField] private RectTransform _popup;
    [SerializeField] private CanvasGroup _group;
    [SerializeField] private RectTransform _panelBg;   // panel azul (se estira con el texto)
    [SerializeField] private RectTransform _badge;     // salvavidas con el icono
    [SerializeField] private CanvasGroup _dim;          // viñeta oscura de las pantallas de lectura
    [SerializeField] private TMP_Text _title;
    [SerializeField] private TMP_Text _body;
    [SerializeField] private TMP_Text _hint;
    [SerializeField] private TMP_Text _counter;
    [SerializeField] private TMP_Text _key;
    [SerializeField] private Image _icon;
    [SerializeField] private Button _skipButton;
    [SerializeField] private Sprite _iconStar;
    [SerializeField] private Sprite _iconTrash;
    [SerializeField] private Sprite _iconSpray;
    [SerializeField] private Sprite _iconFish;

    // escena
    private LevelFlowController _levelFlow;
    private ReefHealth _reef;
    private TrashSpawner _trash;
    private OilSpillSpawner _oil;
    private FishSpawner _fish;
    private PlayerWeaponController _weapons;
    private WeaponWheelController _wheel;
    private EdgeLookCameraController _look;
    private GameObject _timerPanel;
    private CollectWeapon _collectWeapon;
    private CleanWeapon _cleanWeapon;
    private HuntingWeapon _huntWeapon;

    private TMP_Text _skipLabel;
    private Action _onFinished;
    private Coroutine _routine;
    private Coroutine _pop;
    private bool _trashSpawned;
    private bool _fishSpawned;
    private bool _fishCaught;
    private float _popAlpha = 1f;
    private float _fade = 1f;
    private float _dimTarget;

    // aviso de la tinta del pulpo (nivel 4): sale la primera vez que cae tinta y se quita al limpiarla
    private ScreenInkController _ink;
    private bool _tipActive;

    // textos en inglés del paso actual (se traducen al mostrarlos)
    private int _step;
    private string _titleText;
    private string _bodyText;
    private string _hintText;

    public bool IsRunning { get; private set; }

    public static bool IsDone => PlayerPrefs.GetInt(DoneKey, 0) == 1;

    public bool ShouldRun => !IsDone && _tutorialLevel != null && LevelProgress.CurrentLevelIndex <= LevelProgress.FirstLevelIndex;

    // para volver a verlo (Tools > UI > Volver a mostrar el tutorial)
    public static void ResetDone()
    {
        PlayerPrefs.DeleteKey(DoneKey);
        PlayerPrefs.DeleteKey(InkTipKey);
        PlayerPrefs.Save();
    }

    private void Awake()
    {
        if (_skipButton != null)
        {
            _skipButton.onClick.AddListener(Skip);
            // el texto del botón se traduce como el resto de la UI
            Transform label = _skipButton.transform.Find("Label");
            if (label != null)
            {
                _skipLabel = label.GetComponent<TMP_Text>();
                if (label.GetComponent<LocalizedTMPText>() == null) label.gameObject.AddComponent<LocalizedTMPText>();
            }
        }

        if (_popup != null) _popup.gameObject.SetActive(false);
        if (_dim != null) _dim.alpha = 0f;
    }

    private void Start()
    {
        _ink = FindFirstObjectByType<ScreenInkController>();
        if (_ink != null)
        {
            _ink.InkSplashed += HandleInkSplashed;
            _ink.InkCleaned += HandleInkCleaned;
        }
    }

    private void OnDestroy()
    {
        Unhook();
        if (_ink != null)
        {
            _ink.InkSplashed -= HandleInkSplashed;
            _ink.InkCleaned -= HandleInkCleaned;
        }
    }

    // con la rueda abierta el pop-up casi desaparece para no tapar la herramienta de arriba
    private void Update()
    {
        if ((!IsRunning && !_tipActive) || _group == null) return;

        float target = _wheel != null && _wheel.IsOpen ? 0.15f : 1f;
        _fade = Mathf.MoveTowards(_fade, target, Time.unscaledDeltaTime * 6f);
        _group.alpha = _popAlpha * _fade;

        // la viñeta solo en la bienvenida y el final; en los pasos de acción se quita para ver el juego
        if (_dim != null) _dim.alpha = Mathf.MoveTowards(_dim.alpha, _dimTarget, Time.unscaledDeltaTime * 3f);
    }

    public void Begin(Action onFinished)
    {
        _onFinished = onFinished;
        if (!FindScene())
        {
            Done();
            return;
        }

        IsRunning = true;
        _levelFlow.StartLevel(_tutorialLevel);
        if (_reef != null) _reef.SetDamageBlocked(true);       // aquí no se pierde
        if (_timerPanel != null) _timerPanel.SetActive(false); // sin tiempo
        _popup.gameObject.SetActive(true);
        GameLanguage.Changed += Render;
        _routine = StartCoroutine(Run());
    }

    public void Skip()
    {
        Finish();
    }

    // ------------------------------------------------------------------ pasos
    private IEnumerator Run()
    {
        yield return Info("Welcome, diver!", "The reef needs your help. Let's learn the basics.", _iconStar, 4f);

        Show(1, "Look around", "Move the mouse to the edges of the screen to turn.", null, "MOUSE");
        yield return WaitLook();
        yield return Nice();

        Equip(_collectWeapon);
        Show(2, "Collect the trash", "Trash is falling! Point at it and click to pick it up.", _iconTrash, null);
        yield return WaitTrash();
        yield return Nice();

        Show(3, "Change tools", "Hold TAB, move the mouse to Spray and let go of TAB.", null, "TAB");
        yield return WaitWeapon(_cleanWeapon);
        yield return Nice();

        Show(4, "Clean the coral", "Oil hit a coral! Hold click on it until it's clean.", _iconSpray, null);
        yield return WaitCoral();
        yield return Nice();

        Show(5, "Grab the harpoon", "Hold TAB again and choose Hunt.", null, "TAB");
        yield return WaitWeapon(_huntWeapon);
        yield return Nice();

        Show(6, "Stop the lionfish", "A lionfish is hurting the reef. Aim at it and click.", _iconFish, null);
        yield return WaitFish();
        yield return Nice();

        // si ya recargó en el paso anterior no hace falta
        if (ActiveCanReload())
        {
            Show(7, "Reload", "Press R or right click to reload.", null, "R");
            yield return WaitReload();
            yield return Nice();
        }

        // al final el botón ya no es para saltar: con él se empieza el nivel 1
        Show(0, "All set!", "Protect the reef until time runs out. Good luck!", _iconStar, null);
        if (_skipLabel != null) _skipLabel.text = "Start";
        Relayout();
        while (IsRunning)
        {
            yield return null;
        }
    }

    private IEnumerator Info(string title, string body, Sprite icon, float seconds)
    {
        Show(0, title, body, icon, null);
        yield return new WaitForSeconds(seconds);
    }

    private IEnumerator Nice()
    {
        _titleText = "Nice!";
        _bodyText = null;
        _hintText = null;
        SetIcon(_iconStar, null);
        Render();
        PopIn();
        yield return new WaitForSeconds(_niceSeconds);
    }

    private IEnumerator WaitLook()
    {
        if (_look == null) yield break;

        float yaw = _look.Yaw, pitch = _look.Pitch, turned = 0f;
        while (turned < _lookDegrees)
        {
            yield return null;
            turned += Mathf.Abs(Mathf.DeltaAngle(yaw, _look.Yaw)) + Mathf.Abs(_look.Pitch - pitch);
            yaw = _look.Yaw;
            pitch = _look.Pitch;
        }
    }

    private IEnumerator WaitTrash()
    {
        List<TrashSpawnOption> options = TrashOptions();
        if (_trash == null || options.Count == 0) yield break;

        _trashSpawned = false;
        _trash.TrashSpawned += HandleTrashSpawned;
        _trash.StartSpawning(options, 0.5f, 999f, 999f, 1);

        float time = 0f;
        while (_trash.CollectedCount < 1)
        {
            time += Time.deltaTime;
            if (!_trashSpawned && time > 3f) break; // no hay basura para poner
            if (time > _radarHintDelay) SetHint("Can't find it? Check the radar.");
            yield return null;
        }

        _trash.TrashSpawned -= HandleTrashSpawned;
    }

    private IEnumerator WaitWeapon(WeaponBase weapon)
    {
        if (_weapons == null || weapon == null) yield break;

        while (!ReferenceEquals(_weapons.ActiveWeapon, weapon))
        {
            yield return null;
        }
    }

    private IEnumerator WaitCoral()
    {
        CoralZone zone = PickCoral();
        if (zone == null) yield break;

        zone.StartDirtying(_oilAmount);

        float time = 0f;
        while (!zone.IsClean)
        {
            time += Time.deltaTime;
            if (IsEmpty(_cleanWeapon)) SetHint("Out of ammo! Press R to reload.");
            else if (time > _radarHintDelay) SetHint("Can't find it? Check the radar.");
            else SetHint(null);
            yield return null;
        }
    }

    private IEnumerator WaitFish()
    {
        if (_fish == null) yield break;

        _fishSpawned = false;
        _fishCaught = false;
        _fish.FishSpawned += HandleFishSpawned;
        _fish.FishCaught += HandleFishCaught;
        _fish.ConfigureAndStart(0.5f, 999f, 999f, 1, FishConfigToUse());

        float time = 0f;
        while (!_fishCaught)
        {
            time += Time.deltaTime;
            if (!_fishSpawned && time > 3f) break; // no hay pez para poner
            if (IsEmpty(_huntWeapon)) SetHint("Out of ammo! Press R to reload.");
            else if (time > _radarHintDelay) SetHint("Can't find it? Check the radar.");
            else SetHint(null);
            yield return null;
        }

        _fish.FishSpawned -= HandleFishSpawned;
        _fish.FishCaught -= HandleFishCaught;
    }

    private IEnumerator WaitReload()
    {
        while (ActiveCanReload() && !ActiveWeapon().IsReloading)
        {
            yield return null;
        }
    }

    // ------------------------------------------------------------------ eventos
    private void HandleTrashSpawned(TrashItem item)
    {
        _trashSpawned = true;
        _trash.StopSpawning(false); // solo una

        // que caiga delante de la cámara para que se vea
        Camera cam = Camera.main;
        if (cam == null) return;
        Vector3 forward = cam.transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
        Vector3 spot = cam.transform.position + forward.normalized * _trashDistance;
        item.transform.position = new Vector3(spot.x, cam.transform.position.y + 4f, spot.z);
    }

    private void HandleFishSpawned(HarmfulFish fish)
    {
        _fishSpawned = true;
        _fish.StopSpawning(false); // solo uno
    }

    private void HandleFishCaught(HarmfulFish fish)
    {
        _fishCaught = true;
    }

    // ------------------------------------------------------------------ aviso de la tinta
    private void HandleInkSplashed()
    {
        if (IsRunning || _tipActive || _popup == null || PlayerPrefs.GetInt(InkTipKey, 0) == 1) return;

        _tipActive = true;
        if (_skipButton != null) _skipButton.gameObject.SetActive(false); // aquí no hay nada que saltar
        _popup.gameObject.SetActive(true);
        GameLanguage.Changed += Render;
        Show(0, "Ink!", "Switch to Spray and spray anywhere on the screen to clean it.", _iconSpray, null);
        _dimTarget = 0f; // sin viñeta: hay que ver el juego
    }

    private void HandleInkCleaned()
    {
        if (!_tipActive) return;

        PlayerPrefs.SetInt(InkTipKey, 1);
        PlayerPrefs.Save();
        StartCoroutine(CloseTip());
    }

    private IEnumerator CloseTip()
    {
        yield return Nice();
        _tipActive = false;
        GameLanguage.Changed -= Render;
        _popup.gameObject.SetActive(false);
        if (_skipButton != null) _skipButton.gameObject.SetActive(true);
    }

    // ------------------------------------------------------------------ final
    private void Finish()
    {
        if (!IsRunning) return;
        IsRunning = false;

        PlayerPrefs.SetInt(DoneKey, 1);
        PlayerPrefs.Save();

        if (_routine != null) StopCoroutine(_routine);
        Unhook();

        // quitar lo que puso el tutorial antes de empezar el nivel 1
        if (_trash != null) _trash.StopSpawning(true);
        if (_fish != null) _fish.StopSpawning(true);
        if (_oil != null) _oil.StopSpawning(true);
        if (_timerPanel != null) _timerPanel.SetActive(true);
        Equip(_collectWeapon);
        _popup.gameObject.SetActive(false);
        if (_dim != null) _dim.alpha = 0f;

        Done();
    }

    private void Done()
    {
        Action done = _onFinished;
        _onFinished = null;
        done?.Invoke();
    }

    private void Unhook()
    {
        GameLanguage.Changed -= Render;
        if (_trash != null) _trash.TrashSpawned -= HandleTrashSpawned;
        if (_fish != null)
        {
            _fish.FishSpawned -= HandleFishSpawned;
            _fish.FishCaught -= HandleFishCaught;
        }
    }

    // ------------------------------------------------------------------ pop-up
    private void Show(int step, string title, string body, Sprite icon, string key)
    {
        _step = step;
        _dimTarget = step == 0 ? 1f : 0f;
        _titleText = title;
        _bodyText = body;
        _hintText = null;
        SetIcon(icon, key);
        Render();
        PopIn();
    }

    private void SetHint(string hint)
    {
        if (_hintText == hint) return;
        _hintText = hint;
        Render();
    }

    private void SetIcon(Sprite icon, string key)
    {
        if (_icon != null)
        {
            _icon.sprite = icon;
            _icon.enabled = icon != null;
        }

        if (_key != null)
        {
            _key.text = key ?? "";
            _key.gameObject.SetActive(!string.IsNullOrEmpty(key));
        }
    }

    private void Render()
    {
        if (_title != null) _title.text = GameLanguage.Translate(_titleText);
        SetText(_body, _bodyText);
        SetText(_hint, _hintText);
        if (_counter != null) _counter.text = _step > 0 ? _step + "/" + TotalSteps : "";
        Relayout();
    }

    // el cuadro crece solo lo que necesita el texto (una o dos líneas, con o sin pista)
    private void Relayout()
    {
        if (_panelBg == null) return;

        // alto del texto: título + cuerpo + pista
        float content = TitleHeight + PreferredHeight(_body);
        if (_hint != null && _hint.gameObject.activeSelf) content += HintGap + PreferredHeight(_hint);
        float panel = Mathf.Max(MinPanel, PadTop + content + PadBottom);

        // si sobra espacio (panel mínimo) el texto queda centrado
        float y = PadTop + (panel - PadTop - content - PadBottom) * 0.5f;
        SetTop(_title, y, TitleHeight);
        y += TitleHeight;
        y += PlaceText(_body, y);
        if (_hint != null && _hint.gameObject.activeSelf) y += HintGap + PlaceText(_hint, y + HintGap);

        _panelBg.sizeDelta = new Vector2(_panelBg.sizeDelta.x, panel);
        if (_badge != null) _badge.anchoredPosition = new Vector2(_badge.anchoredPosition.x, -panel * 0.5f);
        if (_skipButton != null)
        {
            RectTransform skip = (RectTransform)_skipButton.transform;
            skip.anchoredPosition = new Vector2(skip.anchoredPosition.x, -(panel + SkipGap));
        }
    }

    private static float PreferredHeight(TMP_Text text)
    {
        if (text == null || !text.gameObject.activeSelf) return 0f;
        return text.GetPreferredValues(text.text, text.rectTransform.sizeDelta.x, 0f).y;
    }

    private static float PlaceText(TMP_Text text, float top)
    {
        float height = PreferredHeight(text);
        if (height > 0f) SetTop(text, top, height);
        return height;
    }

    private static void SetTop(TMP_Text text, float top, float height)
    {
        if (text == null) return;
        RectTransform rt = text.rectTransform;
        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, -top);
        rt.sizeDelta = new Vector2(rt.sizeDelta.x, height);
    }

    private static void SetText(TMP_Text text, string english)
    {
        if (text == null) return;
        bool show = !string.IsNullOrEmpty(english);
        text.text = show ? GameLanguage.Translate(english) : "";
        text.gameObject.SetActive(show);
    }

    private void PopIn()
    {
        if (_pop != null) StopCoroutine(_pop);
        _pop = StartCoroutine(PlayPop());
    }

    private IEnumerator PlayPop()
    {
        float time = 0f;
        while (time < 1f)
        {
            time = Mathf.Min(1f, time + Time.unscaledDeltaTime / 0.25f);
            // sale un poquito más grande y vuelve (como una burbuja)
            float s = 1f + 0.08f * Mathf.Sin(time * Mathf.PI) - 0.1f * (1f - time);
            _popup.localScale = new Vector3(s, s, 1f);
            _popAlpha = Mathf.Min(1f, time * 2f);
            yield return null;
        }

        _popup.localScale = Vector3.one;
        _popAlpha = 1f;
    }

    // ------------------------------------------------------------------ ayudas
    private bool FindScene()
    {
        _levelFlow = FindFirstObjectByType<LevelFlowController>();
        if (_levelFlow == null || _popup == null) return false;

        _reef = FindFirstObjectByType<ReefHealth>();
        _trash = FindFirstObjectByType<TrashSpawner>();
        _oil = FindFirstObjectByType<OilSpillSpawner>();
        _fish = FindFirstObjectByType<FishSpawner>();
        _weapons = FindFirstObjectByType<PlayerWeaponController>();
        _look = FindFirstObjectByType<EdgeLookCameraController>();

        Transform timer = transform.parent != null ? transform.parent.Find("J_TimerPanel") : null;
        _timerPanel = timer != null ? timer.gameObject : null;

        _wheel = FindFirstObjectByType<WeaponWheelController>();
        if (_wheel != null)
        {
            foreach (WeaponBase weapon in _wheel.Weapons)
            {
                if (weapon is CollectWeapon collect) _collectWeapon = collect;
                else if (weapon is CleanWeapon clean) _cleanWeapon = clean;
                else if (weapon is HuntingWeapon hunt) _huntWeapon = hunt;
            }
        }

        return true;
    }

    private void Equip(WeaponBase weapon)
    {
        if (_weapons != null && weapon != null) _weapons.EquipWeapon(weapon);
    }

    private WeaponBase ActiveWeapon()
    {
        return _weapons != null ? _weapons.ActiveWeapon as WeaponBase : null;
    }

    private bool ActiveCanReload()
    {
        WeaponBase weapon = ActiveWeapon();
        return weapon != null && weapon.UsesAmmo && weapon.CurrentAmmo < weapon.MaxAmmo;
    }

    private static bool IsEmpty(WeaponBase weapon)
    {
        return weapon != null && weapon.IsActive && weapon.UsesAmmo && weapon.CurrentAmmo <= 0 && !weapon.IsReloading;
    }

    private List<TrashSpawnOption> TrashOptions()
    {
        var options = new List<TrashSpawnOption>();
        if (_trashFrom == null || _trashFrom.TrashTypes == null) return options;

        foreach (TrashSpawnEntry entry in _trashFrom.TrashTypes)
        {
            if (entry != null && entry.TrashType != null) options.Add(new TrashSpawnOption(entry.TrashType, entry.Weight));
        }

        return options;
    }

    private FishConfig FishConfigToUse()
    {
        if (_fishFrom == null || _fishFrom.FishTypes == null) return null;

        foreach (FishSpawnEntry entry in _fishFrom.FishTypes)
        {
            if (entry != null && entry.FishConfig != null) return entry.FishConfig;
        }

        return null;
    }

    // el coral que más queda al frente de la cámara, para que se vea sin buscarlo
    private CoralZone PickCoral()
    {
        if (_oil == null || _oil.CoralZones == null) return null;

        Camera cam = Camera.main;
        Vector3 forward = cam != null ? cam.transform.forward : Vector3.forward;
        Vector3 origin = cam != null ? cam.transform.position : Vector3.zero;
        forward.y = 0f;

        CoralZone best = null;
        float bestDot = float.MinValue;
        foreach (CoralZone zone in _oil.CoralZones)
        {
            if (zone == null || !zone.isActiveAndEnabled || !zone.IsClean) continue;

            Vector3 toZone = zone.transform.position - origin;
            toZone.y = 0f;
            float dot = Vector3.Dot(forward.normalized, toZone.normalized);
            if (dot > bestDot)
            {
                bestDot = dot;
                best = zone;
            }
        }

        return best;
    }
}
