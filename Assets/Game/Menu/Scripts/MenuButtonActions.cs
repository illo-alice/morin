using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class MenuButtonActions : MonoBehaviour
{
    private const string NewGameButtonId = "new_game";
    private const string NewGameBackButtonId = "new_game_back";
    private const string ContinueButtonId = "continue";
    private const string LoadGameButtonId = "load_game";
    private const string SettingsButtonId = "settings";
    private const string ExitButtonId = "exit";
    private const string RandomSeedButtonId = "random_seed";
    private const string StartGameButtonId = "start_game";

    [SerializeField] private MenuButtonsManager _buttonsManager;
    [SerializeField] private MenuPanelSwitcher _panelSwitcher;
    [SerializeField] private TMP_InputField _worldSeedInput;
    [SerializeField] private TMP_InputField _saveNameInput;
    [SerializeField] private MenuLoadGamePanel _loadGamePanel;
    [SerializeField] private MenuSettingsPanel _settingsPanel;

    private string _gameSceneName = "SampleScene";
    
    private void Awake()
    {
        if (_buttonsManager == null)
            _buttonsManager = FindFirstObjectByType<MenuButtonsManager>();

        if (_panelSwitcher == null)
            _panelSwitcher = FindFirstObjectByType<MenuPanelSwitcher>();

        if (_loadGamePanel == null)
            _loadGamePanel = FindFirstObjectByType<MenuLoadGamePanel>(FindObjectsInactive.Include);

        if (_settingsPanel == null)
            _settingsPanel = FindFirstObjectByType<MenuSettingsPanel>(FindObjectsInactive.Include);

        _loadGamePanel?.Configure(PlaySelectedSave, OpenMainPanel);
        _settingsPanel?.Configure(OpenMainPanel);
    }

    private void OnEnable()
    {
        if (_buttonsManager == null)
            return;

        _buttonsManager.AddListener(NewGameButtonId, OpenNewGamePanel);
        _buttonsManager.AddListener(NewGameBackButtonId, OpenMainPanel);
        _buttonsManager.AddListener(ContinueButtonId, ContinueGame);
        _buttonsManager.AddListener(LoadGameButtonId, OpenLoadGamePanel);
        _buttonsManager.AddListener(SettingsButtonId, OpenSettingsPanel);
        _buttonsManager.AddListener(ExitButtonId, ExitGame);
        _buttonsManager.AddListener(RandomSeedButtonId, FillRandomWorldSeed);
        _buttonsManager.AddListener(StartGameButtonId, StartGame);
        RefreshContinueButton();
    }

    private void OnDisable()
    {
        if (_buttonsManager == null)
            return;

        _buttonsManager.RemoveListener(NewGameButtonId, OpenNewGamePanel);
        _buttonsManager.RemoveListener(NewGameBackButtonId, OpenMainPanel);
        _buttonsManager.RemoveListener(ContinueButtonId, ContinueGame);
        _buttonsManager.RemoveListener(LoadGameButtonId, OpenLoadGamePanel);
        _buttonsManager.RemoveListener(SettingsButtonId, OpenSettingsPanel);
        _buttonsManager.RemoveListener(ExitButtonId, ExitGame);
        _buttonsManager.RemoveListener(RandomSeedButtonId, FillRandomWorldSeed);
        _buttonsManager.RemoveListener(StartGameButtonId, StartGame);
    }

    private async void StartGame()
    {
        var seed = ParseSeed();
        var seedText = GetSeedText(seed);
        var saveName = GetSaveName();
        WorldParameters.runtimeSeed = seed;
        SaveSlotRegistry.CreateNewSave(seed, saveName, seedText);

        await SceneSwap.LoadSceneAsync(_gameSceneName, LoadSceneMode.Single);
    }

    private void ContinueGame()
    {
        if (!SaveSlotRegistry.TryGetLatestSave(out var latestSave))
        {
            RefreshContinueButton();
            return;
        }

        PlaySelectedSave(latestSave);
    }

    private async void PlaySelectedSave(SaveSlotInfo save)
    {
        SaveSlotRegistry.SelectSave(save);
        PrepareSelectedSaveForSceneLoad();
        await SceneSwap.LoadSceneAsync(_gameSceneName, LoadSceneMode.Single);
    }

    private static void PrepareSelectedSaveForSceneLoad()
    {
        SaveManager.EnsureInstance().PreloadSelectedSave();
    }
    
    private void OpenNewGamePanel()
    {
        _panelSwitcher?.ShowNewGamePanel();
    }

    private void OpenLoadGamePanel()
    {
        RefreshContinueButton();

        if (_loadGamePanel == null)
            return;

        _loadGamePanel.Refresh();
        _panelSwitcher?.ShowPanel(_loadGamePanel.gameObject);
    }

    private void OpenSettingsPanel()
    {
        RefreshContinueButton();

        if (_settingsPanel == null)
            return;

        _settingsPanel.Refresh();
        _panelSwitcher?.ShowPanel(_settingsPanel.gameObject);
    }

    private void OpenMainPanel()
    {
        RefreshContinueButton();
        _panelSwitcher?.ShowMainPanel();
    }

    private void ExitGame()
    {
#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void FillRandomWorldSeed()
    {
        if (_worldSeedInput == null)
            return;

        _worldSeedInput.text = SaveSlotRegistry.FormatSeed(Random.Range(0, 100000000));
    }

    private int ParseSeed()
    {
        if (_worldSeedInput != null && int.TryParse(_worldSeedInput.text, out var seed))
            return Mathf.Clamp(seed, 0, 99999999);

        seed = Random.Range(0, 100000000);

        if (_worldSeedInput != null)
            _worldSeedInput.text = SaveSlotRegistry.FormatSeed(seed);

        return seed;
    }

    private string GetSeedText(int seed)
    {
        if (_worldSeedInput == null || string.IsNullOrWhiteSpace(_worldSeedInput.text))
            return SaveSlotRegistry.FormatSeed(seed);

        return SaveSlotRegistry.FormatSeedText(_worldSeedInput.text);
    }

    private string GetSaveName()
    {
        return _saveNameInput != null ? _saveNameInput.text?.Trim() : null;
    }

    private void RefreshContinueButton()
    {
        _buttonsManager?.SetButtonActive(ContinueButtonId, SaveSlotRegistry.HasAnySave());
    }
}
