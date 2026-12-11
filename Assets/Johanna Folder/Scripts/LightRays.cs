using UnityEngine;

// Rayos de luz que bajan desde la superficie del agua. Cada hijo es un rayo: gira para mirar hacia la camara
// (solo de lado), se mece un poco y su brillo sube y baja despacio. Solo decoran: no tienen colision.
public class LightRays : MonoBehaviour
{
    [Tooltip("Grados que se mece cada rayo")]
    [SerializeField] private float _sway = 3f;
    [SerializeField] private float _swaySpeed = 0.25f;
    [Tooltip("Inclinacion de los rayos, como si el sol estuviera de lado")]
    [SerializeField] private float _tilt = 12f;
    [Tooltip("Cuanto sube y baja el brillo (0 = fijo, 1 = se apaga del todo)")]
    [SerializeField, Range(0f, 1f)] private float _pulse = 0.4f;
    [SerializeField] private float _pulseSpeed = 0.3f;

    private Transform[] _rays;
    private Renderer[] _renderers;
    private Color[] _baseColor;
    private float[] _seed;
    private MaterialPropertyBlock _block;
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    private void Start()
    {
        int n = transform.childCount;
        _rays = new Transform[n];
        _renderers = new Renderer[n];
        _baseColor = new Color[n];
        _seed = new float[n];
        _block = new MaterialPropertyBlock();
        for (int i = 0; i < n; i++)
        {
            _rays[i] = transform.GetChild(i);
            _renderers[i] = _rays[i].GetComponent<Renderer>();
            var mat = _renderers[i] != null ? _renderers[i].sharedMaterial : null;
            _baseColor[i] = mat != null && mat.HasProperty(BaseColor) ? mat.GetColor(BaseColor) : Color.white;
            // cada rayo se mece y brilla a su propio ritmo
            _seed[i] = i * 1.618f + 0.37f;
        }
    }

    private void Update()
    {
        var cam = Camera.main;
        if (cam == null || _rays == null)
        {
            return;
        }

        float t = Time.time;
        Vector3 eye = cam.transform.position;
        for (int i = 0; i < _rays.Length; i++)
        {
            Transform ray = _rays[i];
            if (ray == null) continue;

            // de frente a la camara, girando solo alrededor del eje vertical, y un poco inclinado
            Vector3 away = ray.position - eye;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) continue;
            float roll = _tilt + _sway * Mathf.Sin(t * _swaySpeed + _seed[i]);
            ray.rotation = Quaternion.LookRotation(away.normalized, Vector3.up) * Quaternion.Euler(0f, 0f, roll);

            if (_renderers[i] != null)
            {
                float k = 1f - _pulse + _pulse * (0.5f + 0.5f * Mathf.Sin(t * _pulseSpeed * (0.8f + 0.1f * i) + _seed[i] * 2f));
                Color c = _baseColor[i];
                c.a *= k;
                _renderers[i].GetPropertyBlock(_block);
                _block.SetColor(BaseColor, c);
                _renderers[i].SetPropertyBlock(_block);
            }
        }
    }
}
