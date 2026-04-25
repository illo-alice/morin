using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class BackpackTabButton : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private BackpackTabbedScreen _screen;
    [SerializeField] private int _pageIndex;
    [SerializeField] private Image _targetImage;
    [SerializeField] private Color _normalColor = new(0.08f, 0.1f, 0.12f, 0.92f);
    [SerializeField] private Color _selectedColor = new(0.24f, 0.42f, 0.55f, 0.98f);

    private void Awake()
    {
        if (_targetImage == null)
            _targetImage = GetComponent<Image>();
    }

    public void SetSelected(bool selected)
    {
        if (_targetImage != null)
            _targetImage.color = selected ? _selectedColor : _normalColor;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (_screen != null)
            _screen.Show(_pageIndex);
    }
}
