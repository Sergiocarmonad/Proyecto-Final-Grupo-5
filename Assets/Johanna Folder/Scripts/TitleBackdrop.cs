using Game.Player;
using Game.Weapons;
using UnityEngine;

// Fondo vivo del título: mientras se ven los menús de inicio, el arrecife sigue andando detrás
// (peces, plancton, rayos de luz) y la cámara gira muy despacio de lado a lado.
// No se ve el arma, no se puede disparar ni girar con el mouse, y como el nivel no ha empezado
// no hay enemigos ni basura. Al empezar a jugar todo vuelve a quedar como estaba.
public class TitleBackdrop : MonoBehaviour
{
    [Tooltip("Grados que gira la cámara hacia cada lado")]
    [SerializeField] private float _turnRange = 35f;
    [Tooltip("Segundos que tarda en ir y volver")]
    [SerializeField] private float _turnPeriod = 60f;

    private Camera _cam;
    private Quaternion _startRotation;
    private int _startMask;
    private float _time;
    private EdgeLookCameraController _edgeLook;
    private PlayerWeaponController _weapon;
    private WeaponWheelController _wheel;

    public bool Active { get; private set; }

    public void Begin()
    {
        if (Active) return;
        _cam = Camera.main;
        if (_cam == null) return;

        _edgeLook = FindFirstObjectByType<EdgeLookCameraController>();
        _weapon = FindFirstObjectByType<PlayerWeaponController>();
        _wheel = FindFirstObjectByType<WeaponWheelController>();

        _startRotation = _cam.transform.localRotation;
        _startMask = _cam.cullingMask;
        int viewModel = LayerMask.NameToLayer("ViewModel");
        if (viewModel >= 0) _cam.cullingMask &= ~(1 << viewModel); // sin arma

        // la rueda se apaga primero: al apagarse vuelve a activar el arma y la cámara
        if (_wheel != null) _wheel.enabled = false;
        if (_edgeLook != null) _edgeLook.SetRotationEnabled(false);
        if (_weapon != null) _weapon.SetInputBlocked(true);

        _time = 0f;
        Active = true;
    }

    public void End()
    {
        if (!Active) return;
        Active = false;
        if (_cam != null)
        {
            _cam.transform.localRotation = _startRotation;
            _cam.cullingMask = _startMask;
        }
        if (_wheel != null) _wheel.enabled = true;
        if (_weapon != null) _weapon.SetInputBlocked(false);
        if (_edgeLook != null) _edgeLook.SetRotationEnabled(true);
    }

    private void Update()
    {
        if (!Active || _cam == null) return;
        _time += Time.unscaledDeltaTime;
        float yaw = Mathf.Sin(_time * Mathf.PI * 2f / _turnPeriod) * _turnRange;
        _cam.transform.localRotation = _startRotation * Quaternion.Euler(0f, yaw, 0f);
    }
}
