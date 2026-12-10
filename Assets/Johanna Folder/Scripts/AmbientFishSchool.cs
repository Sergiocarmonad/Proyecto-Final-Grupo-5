using UnityEngine;

// Peces de ambiente para darle vida al arrecife. Cada objeto con este script es un grupo que nada
// alrededor del jugador, siempre por fuera de la zona de juego. Solo decoran: no tienen colision,
// no salen en el radar y se quedan quietos cuando el juego esta en pausa.
public class AmbientFishSchool : MonoBehaviour
{
    [SerializeField] private GameObject _fishPrefab;
    [SerializeField, Min(1)] private int _count = 12;

    [Header("Recorrido alrededor del jugador")]
    [Tooltip("Donde queda el grupo, en grados: 90 = al frente de la camara al empezar, 0 = derecha, 180 = izquierda, 270 = atras")]
    [SerializeField] private float _centerAngle = 90f;
    [Tooltip("Cuanto se mueve hacia cada lado, en grados. 180 = da la vuelta completa")]
    [SerializeField, Range(5f, 180f)] private float _arcHalfAngle = 45f;
    [Tooltip("Distancia al jugador, en metros")]
    [SerializeField, Min(1f)] private float _radius = 21f;
    [Tooltip("Cuanto se acerca y se aleja mientras va y vuelve")]
    [SerializeField, Min(0f)] private float _radiusSwing = 3f;
    [SerializeField] private float _height = 3f;
    [SerializeField, Min(0f)] private float _heightSwing = 0.8f;
    [Tooltip("Velocidad del grupo en metros por segundo")]
    [SerializeField, Min(0.1f)] private float _speed = 1.5f;
    [SerializeField] private bool _clockwise;

    [Header("Grupo")]
    [Tooltip("Tamano del grupo: x = a los lados, y = arriba y abajo, z = adelante y atras")]
    [SerializeField] private Vector3 _spread = new Vector3(2.5f, 1f, 3.5f);
    [SerializeField, Min(0.01f)] private float _fishScale = 0.45f;
    [SerializeField, Range(0f, 0.5f)] private float _scaleVariation = 0.15f;
    [SerializeField, Min(0f)] private float _minHeightAboveFloor = 0.8f;
    [SerializeField] private int _seed = 1;

    public float Radius => _radius;
    public float RadiusSwing => _radiusSwing;
    public Vector3 Spread => _spread;

    private Transform[] _fish;
    private Vector3[] _offsets;
    private Vector3[] _lastPos;
    private float[] _noise;
    private Animator[] _anims;
    private float[] _animSpeed;
    private float _time;
    private float _omega;
    private float _minY = float.NegativeInfinity;

    private bool FullCircle => _arcHalfAngle >= 179.9f;

    private void Start()
    {
        if (_fishPrefab == null)
        {
            return;
        }

        var rnd = new System.Random(_seed);
        float R() => (float)rnd.NextDouble();

        // velocidad angular para que el grupo vaya a _speed metros por segundo
        if (FullCircle)
        {
            _omega = _speed / _radius;
        }
        else
        {
            float a = _radius * _arcHalfAngle * Mathf.Deg2Rad;
            float b = Mathf.Max(_radiusSwing, 0.01f);
            float perimeter = Mathf.PI * (3f * (a + b) - Mathf.Sqrt((3f * a + b) * (a + 3f * b)));
            _omega = 2f * Mathf.PI * _speed / perimeter;
        }
        _time = R() * 100f;

        _minY = FloorHeight() + _minHeightAboveFloor;

        _fish = new Transform[_count];
        _offsets = new Vector3[_count];
        _lastPos = new Vector3[_count];
        _noise = new float[_count];
        _anims = new Animator[_count];
        _animSpeed = new float[_count];

        for (int i = 0; i < _count; i++)
        {
            // posicion dentro del grupo: un ovalo, con mas peces hacia el centro
            Vector3 o;
            do
            {
                o = new Vector3(R() * 2f - 1f, R() * 2f - 1f, R() * 2f - 1f);
            } while (o.sqrMagnitude > 1f);
            _offsets[i] = i == 0 ? Vector3.zero : Vector3.Scale(o, _spread);
            _noise[i] = R() * 1000f;

            var fish = Instantiate(_fishPrefab, transform);
            fish.name = _fishPrefab.name + "_" + i;
            fish.transform.localScale = Vector3.one * _fishScale * (1f + (R() * 2f - 1f) * _scaleVariation);
            _fish[i] = fish.transform;

            var anim = fish.GetComponentInChildren<Animator>();
            if (anim != null)
            {
                // cada pez arranca la aleta en un momento distinto y con su propio ritmo
                _animSpeed[i] = 0.85f + R() * 0.45f;
                anim.speed = _animSpeed[i];
                anim.Play("Swim", 0, R());
            }
            _anims[i] = anim;
        }

        Place(0f, true);
    }

    private void Update()
    {
        if (_fish == null || Time.deltaTime <= 0f)
        {
            return;
        }

        _time += Time.deltaTime;
        Place(Time.deltaTime, false);
    }

    private Vector3 Center(float t)
    {
        float theta;
        float r;
        if (FullCircle)
        {
            theta = _centerAngle * Mathf.Deg2Rad + (_clockwise ? -1f : 1f) * _omega * t;
            r = _radius + _radiusSwing * (Mathf.PerlinNoise(t * 0.03f, _seed * 1.7f) * 2f - 1f);
        }
        else
        {
            // va y vuelve en un ovalo largo: de ida mas cerca y de vuelta mas lejos
            float dir = _clockwise ? -1f : 1f;
            theta = _centerAngle * Mathf.Deg2Rad + dir * _arcHalfAngle * Mathf.Deg2Rad * Mathf.Sin(_omega * t);
            r = _radius + _radiusSwing * Mathf.Cos(_omega * t);
        }
        float h = _height + _heightSwing * (Mathf.PerlinNoise(t * 0.06f, _seed * 3.1f) * 2f - 1f);
        return transform.position + new Vector3(Mathf.Cos(theta) * r, h, Mathf.Sin(theta) * r);
    }

    private void Place(float dt, bool snap)
    {
        Vector3 c = Center(_time);
        Vector3 ahead = Center(_time + 0.25f) - c;
        ahead.y = 0f;
        Vector3 fwd = ahead.sqrMagnitude > 1e-6f ? ahead.normalized : Vector3.forward;
        Vector3 right = Vector3.Cross(Vector3.up, fwd);
        float pace = ahead.magnitude / 0.25f / _speed;

        for (int i = 0; i < _fish.Length; i++)
        {
            float n = _noise[i];
            // cada pez se mueve un poco dentro del grupo para que no parezca una formacion rigida
            Vector3 drift = new Vector3(
                Mathf.PerlinNoise(_time * 0.17f, n) - 0.5f,
                (Mathf.PerlinNoise(n, _time * 0.13f) - 0.5f) * 0.6f,
                Mathf.PerlinNoise(_time * 0.11f + n, n * 0.5f) - 0.5f) * 1.2f;
            Vector3 o = _offsets[i] + drift;
            Vector3 p = c + right * o.x + Vector3.up * o.y + fwd * o.z;
            if (p.y < _minY)
            {
                p.y = _minY;
            }

            Transform f = _fish[i];
            if (snap)
            {
                f.SetPositionAndRotation(p, Quaternion.LookRotation(fwd));
            }
            else
            {
                Vector3 v = p - _lastPos[i];
                if (v.sqrMagnitude > 1e-8f)
                {
                    Quaternion target = Quaternion.LookRotation(v.normalized);
                    f.rotation = Quaternion.Slerp(f.rotation, target, 1f - Mathf.Exp(-4f * dt));
                }
                f.position = p;
            }
            _lastPos[i] = p;

            if (_anims[i] != null)
            {
                _anims[i].speed = _animSpeed[i] * Mathf.Clamp(pace, 0.6f, 1.4f);
            }
        }
    }

    // arena mas alta por donde pasa el grupo, para que nunca se meta en el suelo
    private float FloorHeight()
    {
        int mask = LayerMask.GetMask("Floor");
        if (mask == 0)
        {
            return float.NegativeInfinity;
        }

        float best = float.NegativeInfinity;
        float r0 = Mathf.Max(0.5f, _radius - _radiusSwing - _spread.x - 1f);
        float r1 = _radius + _radiusSwing + _spread.x + 1f;
        for (int k = 0; k < 48; k++)
        {
            float a = k * Mathf.PI * 2f / 48f;
            for (int j = 0; j <= 2; j++)
            {
                float r = Mathf.Lerp(r0, r1, j / 2f);
                Vector3 from = transform.position + new Vector3(Mathf.Cos(a) * r, 40f, Mathf.Sin(a) * r);
                if (Physics.Raycast(from, Vector3.down, out RaycastHit hit, 80f, mask, QueryTriggerInteraction.Ignore))
                {
                    best = Mathf.Max(best, hit.point.y);
                }
            }
        }
        return best;
    }
}
