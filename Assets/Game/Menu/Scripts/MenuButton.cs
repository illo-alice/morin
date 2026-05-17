using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MenuButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image _image;
    [SerializeField] private Button _button;
    [SerializeField] private string _id;

    public string Id => _id;
    public Button Button => _button;

    private Color _normalColor;
    private bool _hasNormalColor;

    private void Awake()
    {
        CacheNormalColor();
        Deselect();
    }

    private void OnEnable()
    {
        CacheNormalColor();
        Deselect();
    }

    private void OnDisable()
    {
        Deselect();
    }

    private void OnValidate()
    {
        _button = GetComponent<Button>();
        _image = GetComponent<Image>();
    }

    public void ResetVisual()
    {
        Deselect();
    }

    private void Deselect()
    {
        if (_image == null)
            return;

        CacheNormalColor();
        _image.color = _normalColor;
    }

    private void Select()
    {
        if (_image == null)
            return;

        CacheNormalColor();
        float alpha = Mathf.Max(_normalColor.a, 0.01f);
        _image.color = new Color(_normalColor.r, _normalColor.g, _normalColor.b, alpha);
    }

    private void CacheNormalColor()
    {
        if (_hasNormalColor || _image == null)
            return;

        _normalColor = _image.color;
        _hasNormalColor = true;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        Select();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        Deselect();
    }
}
