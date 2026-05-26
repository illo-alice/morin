using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

public class MenuPanelSwitcher : MonoBehaviour
{
    [SerializeField] private MenuButtonsManager _buttonsManager;
    [SerializeField] private GameObject _mainPanel;
    [SerializeField] private GameObject _newGamePanel;
    [SerializeField] private bool _hidePanelsOnAwake = true;
    [SerializeField] private float _panelScaleDuration = 0.2f;
    [SerializeField] private Ease _panelHideEase = Ease.InBack;
    [SerializeField] private Ease _panelShowEase = Ease.OutBack;

    private Sequence _panelTransition;
    private Vector3 _mainPanelScale = Vector3.one;
    private Vector3 _newGamePanelScale = Vector3.one;
    private GameObject _currentPanel;

    private void Awake()
    {
        if (_buttonsManager == null)
            _buttonsManager = FindFirstObjectByType<MenuButtonsManager>();

        CachePanelScales();

        if (!_hidePanelsOnAwake)
            return;

        if (_mainPanel != null)
            _mainPanel.SetActive(false);

        if (_newGamePanel != null)
            _newGamePanel.SetActive(false);
    }

    private void OnDestroy()
    {
        _panelTransition?.Kill();
    }

    public void ShowMainPanel()
    {
        SwitchPanel(_mainPanel);
    }

    public void ShowNewGamePanel()
    {
        SwitchPanel(_newGamePanel);
    }

    public void ShowPanel(GameObject targetPanel)
    {
        SwitchPanel(targetPanel);
    }

    private void SwitchPanel(GameObject targetPanel)
    {
        if (targetPanel == null)
            return;

        _buttonsManager?.ResetButtonsVisual();
        ClearSelectedUiObject();

        if (_currentPanel == targetPanel && targetPanel.activeSelf)
            return;

        _panelTransition?.Kill();

        GameObject previousPanel = ResolvePreviousPanel(targetPanel);

        if (_panelScaleDuration <= 0f)
        {
            HidePanel(previousPanel);
            ShowPanelImmediately(targetPanel);
            return;
        }

        _panelTransition = DOTween.Sequence();

        if (previousPanel != null)
        {
            _panelTransition.Append(previousPanel.transform
                .DOScale(Vector3.zero, _panelScaleDuration)
                .SetEase(_panelHideEase));
            _panelTransition.AppendCallback(() => HidePanel(previousPanel));
        }

        _panelTransition.AppendCallback(() =>
        {
            targetPanel.SetActive(true);
            targetPanel.transform.localScale = Vector3.zero;
        });

        _panelTransition.Append(targetPanel.transform
            .DOScale(GetPanelScale(targetPanel), _panelScaleDuration)
            .SetEase(_panelShowEase));

        _panelTransition.OnComplete(() =>
        {
            _currentPanel = targetPanel;
            _panelTransition = null;
        });
    }

    private GameObject ResolvePreviousPanel(GameObject targetPanel)
    {
        if (_currentPanel != null && _currentPanel != targetPanel && _currentPanel.activeSelf)
            return _currentPanel;

        if (_mainPanel != null && _mainPanel != targetPanel && _mainPanel.activeSelf)
            return _mainPanel;

        if (_newGamePanel != null && _newGamePanel != targetPanel && _newGamePanel.activeSelf)
            return _newGamePanel;

        return null;
    }

    private void HidePanel(GameObject panel)
    {
        if (panel == null)
            return;

        panel.SetActive(false);
        panel.transform.localScale = GetPanelScale(panel);
    }

    private void ShowPanelImmediately(GameObject panel)
    {
        panel.SetActive(true);
        panel.transform.localScale = GetPanelScale(panel);
        _currentPanel = panel;
    }

    private void CachePanelScales()
    {
        if (_mainPanel != null)
            _mainPanelScale = _mainPanel.transform.localScale;

        if (_newGamePanel != null)
            _newGamePanelScale = _newGamePanel.transform.localScale;
    }

    private Vector3 GetPanelScale(GameObject panel)
    {
        if (panel == _mainPanel)
            return _mainPanelScale;

        if (panel == _newGamePanel)
            return _newGamePanelScale;

        return Vector3.one;
    }

    private void ClearSelectedUiObject()
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }
}
