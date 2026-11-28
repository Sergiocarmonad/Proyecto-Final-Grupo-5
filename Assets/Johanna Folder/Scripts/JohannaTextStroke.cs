using TMPro;
using UnityEngine;

// borde del texto
[ExecuteAlways]
public class JohannaTextStroke : MonoBehaviour
{
    [SerializeField] private TMP_Text _source;

    private TextMeshProUGUI _text;

    private void LateUpdate()
    {
        if (_source == null) return;
        if (_text == null) _text = GetComponent<TextMeshProUGUI>();

        _text.enabled = _source.enabled && _source.gameObject.activeInHierarchy;
        _text.text = _source.text;
        _text.fontSize = _source.fontSize;
        _text.alignment = _source.alignment;

        RectTransform rect = GetComponent<RectTransform>();
        rect.anchorMin = _source.rectTransform.anchorMin;
        rect.anchorMax = _source.rectTransform.anchorMax;
        rect.pivot = _source.rectTransform.pivot;
        rect.sizeDelta = _source.rectTransform.sizeDelta;
        rect.anchoredPosition = _source.rectTransform.anchoredPosition;

        // siempre detrás
        int sourceIndex = _source.transform.GetSiblingIndex();
        if (transform.GetSiblingIndex() > sourceIndex)
        {
            transform.SetSiblingIndex(sourceIndex);
        }
    }
}
