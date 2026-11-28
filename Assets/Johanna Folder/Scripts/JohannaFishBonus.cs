using System.Collections;
using Game.Flow;
using Game.Reef;
using TMPro;
using UnityEngine;

// puntos por pez
public class JohannaFishBonus : MonoBehaviour
{
    [SerializeField] private FishSpawner _fishSpawner;
    [SerializeField] private LevelFlowController _levelFlowController;
    [SerializeField] private RectTransform _popupTemplate;
    [SerializeField] private RectTransform _canvas;
    [SerializeField] private int _pointsPerFish = 10;

    public int Points;

    private void OnEnable()
    {
        _fishSpawner.FishCaught += HandleFishCaught;
        _levelFlowController.LevelStarted += HandleLevelStarted;
    }

    private void OnDisable()
    {
        _fishSpawner.FishCaught -= HandleFishCaught;
        _levelFlowController.LevelStarted -= HandleLevelStarted;
    }

    private void HandleLevelStarted(LevelConfig config)
    {
        Points = 0;
    }

    private void HandleFishCaught(HarmfulFish fish)
    {
        AddBonus(fish.transform.position);
    }

    public void AddBonus(Vector3 position)
    {
        Points += _pointsPerFish;

        Vector3 screenPoint = Camera.main.WorldToScreenPoint(position);
        if (screenPoint.z < 0f) return;

        RectTransform popup = Instantiate(_popupTemplate, _canvas);
        popup.gameObject.SetActive(true);
        foreach (TMP_Text text in popup.GetComponentsInChildren<TMP_Text>())
        {
            text.text = "+" + _pointsPerFish;
        }

        Vector2 localPoint;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvas, screenPoint, null, out localPoint);

        // al ladito
        StartCoroutine(PlayPopup(popup, localPoint + new Vector2(70f, 30f)));
    }

    private IEnumerator PlayPopup(RectTransform popup, Vector2 start)
    {
        CanvasGroup group = popup.GetComponent<CanvasGroup>();
        float time = 0f;

        while (time < 1f)
        {
            time += Time.unscaledDeltaTime;
            popup.anchoredPosition = start + new Vector2(0f, 90f * time);

            float size = Mathf.Lerp(1.4f, 1f, time * 4f);
            popup.localScale = new Vector3(size, size, 1f);
            group.alpha = 1f - time * time;
            yield return null;
        }

        Destroy(popup.gameObject);
    }
}
