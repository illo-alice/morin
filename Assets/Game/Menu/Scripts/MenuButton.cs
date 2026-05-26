using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using System.Globalization;

public class MenuButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image _image;
    [SerializeField] private Button _button;
    [SerializeField] private string _id;
    [SerializeField] private TMP_Text _label;

    public string Id => _id;
    public Button Button => _button;

    private Color _normalColor;
    private bool _hasNormalColor;

    private void Awake()
    {
        CacheNormalColor();
        RefreshLabel();
        Deselect();
    }

    private void OnEnable()
    {
        CacheNormalColor();
        GameLocalization.LanguageChanged += RefreshLabel;
        RefreshLabel();
        Deselect();
    }

    private void OnDisable()
    {
        GameLocalization.LanguageChanged -= RefreshLabel;
        Deselect();
    }

    private void OnValidate()
    {
        _button = GetComponent<Button>();
        _image = GetComponent<Image>();
        _label = GetComponentInChildren<TMP_Text>(true);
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

    private void RefreshLabel()
    {
        if (_label == null)
            _label = GetComponentInChildren<TMP_Text>(true);

        if (_label == null)
            return;

        var label = GetLabelForId(_id);

        if (!string.IsNullOrWhiteSpace(label))
            GameLocalization.SetText(_label, label);
    }

    private static string GetLabelForId(string id)
    {
        return id switch
        {
            "new_game" => "NEW GAME",
            "new_game_back" => "BACK",
            "continue" => "CONTINUE",
            "load_game" => "LOAD GAME",
            "settings" => "SETTINGS",
            "exit" => "EXIT",
            "random_seed" => "RANDOM SEED",
            "start_game" => "START GAME",
            "play_selected_save" => "CONTINUE",
            "reset" => "RESET",
            "delete_slot" => "DELETE",
            _ => BuildFallbackLabel(id)
        };
    }

    private static string BuildFallbackLabel(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return null;

        return id.Replace('_', ' ').ToUpper(CultureInfo.InvariantCulture);
    }
}
