using UnityEngine;

// La camara flota un poquito, como un buzo suspendido en el agua: sube y baja muy despacio unos centimetros.
// Solo mueve la posicion (la rotacion sigue siendo de la camara del juego) y se queda quieta en pausa.
public class CameraFloat : MonoBehaviour
{
    [Tooltip("Cuanto sube y baja, en metros")]
    [SerializeField] private float _amplitude = 0.03f;
    [Tooltip("Segundos que tarda en subir y bajar una vez")]
    [SerializeField] private float _period = 4.5f;

    private Transform _cam;
    private Vector3 _base;

    private void Start()
    {
        if (Camera.main != null)
        {
            _cam = Camera.main.transform;
            _base = _cam.localPosition;
        }
    }

    private void LateUpdate()
    {
        if (_cam == null) return;
        float t = Time.time * Mathf.PI * 2f / _period;
        _cam.localPosition = _base + new Vector3(Mathf.Sin(t * 0.5f + 1.3f) * _amplitude * 0.5f, Mathf.Sin(t) * _amplitude, 0f);
    }

    private void OnDisable()
    {
        if (_cam != null) _cam.localPosition = _base;
    }
}
