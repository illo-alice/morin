using System;
using System.Globalization;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public sealed class MenuSaveSlotView : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private Image _background;
    [SerializeField] private TextMeshProUGUI _titleText;
    [SerializeField] private TextMeshProUGUI _detailsText;
    [SerializeField] private Image _screenshotImage;
    [SerializeField] private GameObject _screenshotPlaceholder;
    [SerializeField] private Color _normalColor = new(1f, 1f, 1f, 0.04f);
    [SerializeField] private Color _selectedColor = new(1f, 1f, 1f, 0.16f);

    private Texture2D _screenshotTexture;
    private Sprite _screenshotSprite;
    private UnityAction _onClick;

    public Image Background => _background;
    public Button Button => _button;

    private void OnValidate()
    {
        if (_button == null)
            _button = GetComponent<Button>();

        if (_background == null)
            _background = GetComponent<Image>();
    }

    private void OnDestroy()
    {
        ClearScreenshot();
    }

    public void Bind(SaveSlotInfo save, int number, UnityAction onClick)
    {
        if (_button == null)
            _button = GetComponent<Button>();

        if (_background == null)
            _background = GetComponent<Image>();

        if (_titleText != null)
            _titleText.text = string.IsNullOrWhiteSpace(save.name) ? FormatSaveName(number) : save.name;

        if (_detailsText != null)
            _detailsText.text = FormatDetails(save);

        BindScreenshot(save.screenshotPath);
        SetClick(onClick);
    }

    public void SetSelected(bool selected)
    {
        if (_background != null)
            _background.color = selected ? _selectedColor : _normalColor;
    }

    private void SetClick(UnityAction onClick)
    {
        if (_button == null)
            return;

        if (_onClick != null)
            _button.onClick.RemoveListener(_onClick);

        _onClick = onClick;

        if (_onClick != null)
            _button.onClick.AddListener(_onClick);
    }

    private void BindScreenshot(string path)
    {
        ClearScreenshot();

        var hasScreenshot = !string.IsNullOrWhiteSpace(path) && File.Exists(path);

        if (_screenshotImage != null)
            _screenshotImage.enabled = hasScreenshot;

        if (_screenshotPlaceholder != null)
            _screenshotPlaceholder.SetActive(!hasScreenshot);

        if (!hasScreenshot || _screenshotImage == null)
            return;

        var bytes = File.ReadAllBytes(path);
        _screenshotTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false);

        if (!_screenshotTexture.LoadImage(bytes))
        {
            ClearScreenshot();
            return;
        }

        _screenshotSprite = Sprite.Create(
            _screenshotTexture,
            new Rect(0f, 0f, _screenshotTexture.width, _screenshotTexture.height),
            new Vector2(0.5f, 0.5f));

        _screenshotImage.sprite = _screenshotSprite;
        _screenshotImage.preserveAspect = true;
    }

    private void ClearScreenshot()
    {
        if (_screenshotImage != null)
            _screenshotImage.sprite = null;

        if (_screenshotSprite != null)
            Destroy(_screenshotSprite);

        if (_screenshotTexture != null)
            Destroy(_screenshotTexture);

        _screenshotSprite = null;
        _screenshotTexture = null;
    }

    private static string FormatDetails(SaveSlotInfo save)
    {
        var savedAt = save.savedAtUtc;

        if (DateTime.TryParse(save.savedAtUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dateTime))
            savedAt = dateTime.ToLocalTime().ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);

        return GameLocalization.IsRussian
            ? $"{savedAt}\nЗЕРНО {save.worldSeedText}"
            : $"{savedAt}\nSEED {save.worldSeedText}";
    }

    private static string FormatSaveName(int number)
    {
        return GameLocalization.IsRussian ? $"СОХРАНЕНИЕ {number}" : $"SAVE {number}";
    }
}
