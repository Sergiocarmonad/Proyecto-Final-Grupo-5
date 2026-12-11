using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Transicion de burbujas (las que dibujo Eli): una pared de burbujas sube de abajo hacia arriba, sin fondo.
// Van en desorden pero sin amontonarse: salen de una base de panal y cada una se corre un poco al azar,
// con tamanos algo distintos y velocidades apenas diferentes.
// Cuando la pared tapa la pantalla se hace el cambio de atras, y luego terminan de salir por arriba.
// Vive en su propio canvas encima de todo y usa tiempo sin escala, asi funciona con el juego en pausa.
public class BubbleTransition : MonoBehaviour
{
    const float Cell = 165f;        // distancia entre burbujas (en pixeles de 1920x1080)
    const float Jitter = 0.3f;      // cuanto se corre cada una de su lugar en el panal
    const float Travel = 1.3f;      // segundos que tarda la pared en cruzar la pantalla
    const float Wave = 120f;        // el borde de arriba de la pared va en ola
    const float Below = 220f;       // la pared arranca un poco por debajo de la pantalla
    const float MaxDuration = 2.2f;
    const int SortOrder = 100;

    private RectTransform _area;
    private Image _blocker;
    private Sprite _sprite;
    private float _aspect = 1f;
    private readonly List<RectTransform> _bubbles = new List<RectTransform>();
    private readonly List<Image> _images = new List<Image>();
    private float[] _x = new float[0], _y = new float[0], _size = new float[0], _speedK = new float[0], _phase = new float[0], _spin = new float[0];
    private int _count;
    private float _width, _height, _wallHeight, _speed;

    public bool Playing { get; private set; }
    // momento en que la pared tapa toda la pantalla y duracion total (en segundos), para sincronizar lo de atras
    public float CoverTime { get; private set; }
    public float Duration { get; private set; }

    // crea la transicion como un objeto aparte (no dentro de otra pantalla, para que no se apague con ella)
    public static BubbleTransition Create(Sprite bubble)
    {
        var go = new GameObject("BubbleTransition", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.layer = LayerMask.NameToLayer("UI");
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortOrder;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var t = go.AddComponent<BubbleTransition>();
        t.Build(bubble);
        go.SetActive(false);
        return t;
    }

    private void Build(Sprite bubble)
    {
        _area = (RectTransform)transform;
        _sprite = bubble;
        if (bubble != null && bubble.rect.width > 0f) _aspect = bubble.rect.height / bubble.rect.width;

        // invisible: solo bloquea los clics mientras dura la transicion
        _blocker = NewImage("ClickBlocker", null);
        _blocker.color = new Color(0f, 0f, 0f, 0f);
        var b = _blocker.rectTransform;
        b.anchorMin = Vector2.zero; b.anchorMax = Vector2.one; b.offsetMin = Vector2.zero; b.offsetMax = Vector2.zero;
    }

    private Image NewImage(string name, Sprite sprite)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.layer = gameObject.layer;
        go.transform.SetParent(transform, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        return img;
    }

    // onCovered se llama cuando la pared tapa la pantalla; onDone al terminar. CoverTime y Duration
    // quedan listos al llamar Play, para que lo de atras se desvanezca al ritmo de las burbujas.
    public void Play(Action onCovered, Action onDone = null)
    {
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        Canvas.ForceUpdateCanvases();
        Layout();
        CoverTime = FindCoverTime();
        Duration = Mathf.Min((_height + Cell + _wallHeight + Below + Wave) / (_speed * 0.94f), MaxDuration);
        StopAllCoroutines();
        StartCoroutine(Run(CoverTime, Duration, onCovered, onDone));
    }

    // una pared de panal mas alta que la pantalla, con cada burbuja corrida un poco al azar
    private void Layout()
    {
        _width = _area.rect.width > 1f ? _area.rect.width : 1920f;
        _height = _area.rect.height > 1f ? _area.rect.height : 1080f;
        float dx = Cell, dy = Cell * 0.87f;
        int cols = Mathf.CeilToInt(_width / dx) + 3;
        int rows = Mathf.CeilToInt((_height + 400f) / dy) + 3;
        _count = cols * rows;
        _wallHeight = rows * dy;
        _speed = (_height + _wallHeight + 300f) / Travel;

        if (_x.Length < _count)
        {
            _x = new float[_count]; _y = new float[_count]; _size = new float[_count];
            _speedK = new float[_count]; _phase = new float[_count]; _spin = new float[_count];
        }
        while (_bubbles.Count < _count)
        {
            var img = NewImage("Bubble_" + _bubbles.Count, _sprite);
            img.preserveAspect = true;
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
            _bubbles.Add(rt);
            _images.Add(img);
        }

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                int i = r * cols + c;
                _x[i] = c * dx + (r % 2 == 1 ? dx * 0.5f : 0f) - dx + UnityEngine.Random.Range(-Jitter, Jitter) * dx;
                _y[i] = r * dy + UnityEngine.Random.Range(-Jitter, Jitter) * dy;
                _size[i] = Cell * (0.5f + 0.55f * Mathf.Pow(UnityEngine.Random.value, 0.8f));
                _speedK[i] = UnityEngine.Random.Range(0.94f, 1.06f);
                _phase[i] = UnityEngine.Random.value * Mathf.PI * 2f;
                _spin[i] = UnityEngine.Random.Range(-8f, 8f);
                _images[i].color = new Color(1f, 1f, 1f, UnityEngine.Random.Range(0.8f, 1f));
            }
        }
        for (int i = 0; i < _images.Count; i++) _images[i].enabled = false;

        // las grandes se dibujan encima de las pequenas (solo cambia el orden de dibujo, no donde salen)
        var order = new int[_count];
        for (int i = 0; i < _count; i++) order[i] = i;
        var sizes = new float[_count];
        Array.Copy(_size, sizes, _count);
        Array.Sort(sizes, order);
        foreach (int i in order) _bubbles[i].SetAsLastSibling();
    }

    // la pantalla queda tapada cuando el borde de arriba ya paso el techo y el de abajo aun no salio del piso
    private float FindCoverTime()
    {
        float topPassed = (_height + Wave + Below) / _speed;
        float bottomLeaves = (_wallHeight + Below - Wave) / _speed;
        return (topPassed + bottomLeaves) * 0.5f;
    }

    private IEnumerator Run(float cover, float end, Action onCovered, Action onDone)
    {
        Playing = true;
        _blocker.raycastTarget = true;

        float time = 0f;
        bool covered = false;
        while (time < end)
        {
            // si un cuadro tarda mucho (por ejemplo al arrancar el nivel) la animacion no salta
            time += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);

            for (int i = 0; i < _count; i++)
            {
                float s = _size[i];
                float wave = Wave * Mathf.Sin(_x[i] / _width * Mathf.PI * 2f + 0.6f);
                float y = -_wallHeight - Below + _speed * _speedK[i] * time + _y[i] + wave;
                bool visible = y > -s && y < _height + s;
                _images[i].enabled = visible;
                if (!visible) continue;

                float x = _x[i] + 10f * Mathf.Sin(_phase[i] + time * 6f);
                float pulse = 1f + 0.04f * Mathf.Sin(_phase[i] * 2f + time * 8f);
                _bubbles[i].anchoredPosition = new Vector2(x, y);
                _bubbles[i].sizeDelta = new Vector2(s * pulse, s * _aspect / pulse);
                _bubbles[i].localRotation = Quaternion.Euler(0f, 0f, _spin[i] * Mathf.Sin(_phase[i] + time * 3f));
            }

            if (!covered && time >= cover)
            {
                covered = true;
                onCovered?.Invoke();
            }
            yield return null;
        }

        if (!covered) onCovered?.Invoke();
        _blocker.raycastTarget = false;
        Playing = false;
        gameObject.SetActive(false);
        onDone?.Invoke();
    }
}
