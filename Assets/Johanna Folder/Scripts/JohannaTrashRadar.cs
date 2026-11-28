using System.Collections.Generic;
using Game.Radar;
using Game.Reef;
using UnityEngine;
using UnityEngine.UI;

// basura en radar
public class JohannaTrashRadar : MonoBehaviour
{
    [SerializeField] private TrashSpawner _trashSpawner;
    [SerializeField] private RadarController _radarController;
    [SerializeField] private Transform _radarOrigin;
    [SerializeField] private RectTransform _radarArea;
    [SerializeField] private Sprite _icon;
    [SerializeField] private float _iconSize = 24f;
    [SerializeField] private float _edgePadding = 32f;

    private List<TrashItem> _trash = new List<TrashItem>();
    private List<Image> _icons = new List<Image>();

    private void OnEnable()
    {
        _trashSpawner.TrashSpawned += HandleTrashSpawned;
        _trashSpawner.TrashCollected += HandleTrashCollected;
    }

    private void OnDisable()
    {
        _trashSpawner.TrashSpawned -= HandleTrashSpawned;
        _trashSpawner.TrashCollected -= HandleTrashCollected;
    }

    private void HandleTrashSpawned(TrashItem item)
    {
        _trash.Add(item);
    }

    private void HandleTrashCollected(TrashItem item, int total)
    {
        _trash.Remove(item);
    }

    private void Update()
    {
        // quitar las viejas
        for (int i = _trash.Count - 1; i >= 0; i--)
        {
            if (!_trash[i].gameObject.activeInHierarchy) _trash.RemoveAt(i);
        }

        while (_icons.Count < _trash.Count)
        {
            _icons.Add(CreateIcon());
        }

        float radius = _radarArea.rect.width / 2f - _edgePadding;
        Vector3 forward = _radarOrigin.forward;
        forward.y = 0f;

        for (int i = 0; i < _icons.Count; i++)
        {
            if (i >= _trash.Count)
            {
                _icons[i].gameObject.SetActive(false);
                continue;
            }

            _icons[i].gameObject.SetActive(true);

            // igual que Julian
            Vector3 offset = _trash[i].transform.position - _radarOrigin.position;
            offset.y = 0f;
            float distance = Mathf.Clamp01(offset.magnitude / _radarController.RadarRange) * radius;
            float angle = Vector3.SignedAngle(forward, offset, Vector3.up) * Mathf.Deg2Rad;
            _icons[i].rectTransform.anchoredPosition = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * distance;

            // late cayendo
            float size = 1f;
            if (_trash[i].State == ObligationState.Inactive) size = 1f + Mathf.PingPong(Time.time, 0.3f);
            _icons[i].transform.localScale = new Vector3(size, size, 1f);
        }
    }

    private Image CreateIcon()
    {
        GameObject iconObject = new GameObject("J_TrashBlip");
        iconObject.transform.SetParent(_radarArea, false);

        Image image = iconObject.AddComponent<Image>();
        image.sprite = _icon;
        image.preserveAspect = true;
        image.raycastTarget = false;
        image.rectTransform.sizeDelta = new Vector2(_iconSize, _iconSize);
        return image;
    }
}
