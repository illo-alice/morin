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
    private const string ExitButtonId = "exit";
    private const string RandomSeedButtonId = "random_seed";
    private const string StartGameButtonId = "start_game";

    [SerializeField] private MenuButtonsManager _buttonsManager;
    [SerializeField] private MenuPanelSwitcher _panelSwitcher;
    [SerializeField] private TMP_InputField _worldSeedInput;

    private string _gameSceneName = "SampleScene";
    
    private void Awake()
    {
        if (_buttonsManager == null)
            _buttonsManager = FindFirstObjectByType<MenuButtonsManager>();

        if (_panelSwitcher == null)
            _panelSwitcher = FindFirstObjectByType<MenuPanelSwitcher>();
    }

    private void OnEnable()
    {
        if (_buttonsManager == null)
            return;

        _buttonsManager.AddListener(NewGameButtonId, OpenNewGamePanel);
        _buttonsManager.AddListener(NewGameBackButtonId, OpenMainPanel);
        _buttonsManager.AddListener(ContinueButtonId, ContinueGame);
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
        _buttonsManager.RemoveListener(ExitButtonId, ExitGame);
        _buttonsManager.RemoveListener(RandomSeedButtonId, FillRandomWorldSeed);
        _buttonsManager.RemoveListener(StartGameButtonId, StartGame);
    }

    private async void StartGame()
    {
        var seed = ParseSeed();
        WorldParameters.runtimeSeed = seed;
        SaveSlotRegistry.CreateNewSave(seed);

        await SceneSwap.LoadSceneAsync(_gameSceneName, LoadSceneMode.Single);
    }

    private async void ContinueGame()
    {
        if (!SaveSlotRegistry.SelectLatestSave())
        {
            RefreshContinueButton();
            return;
        }

        await SceneSwap.LoadSceneAsync(_gameSceneName, LoadSceneMode.Single);
    }
    
    private void OpenNewGamePanel()
    {
        _panelSwitcher?.ShowNewGamePanel();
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

        _worldSeedInput.text = Random.Range(0, 100000000).ToString("D8");
    }

    private int ParseSeed()
    {
        if (_worldSeedInput != null && int.TryParse(_worldSeedInput.text, out var seed))
            return seed;

        seed = Random.Range(0, 100000000);

        if (_worldSeedInput != null)
            _worldSeedInput.text = seed.ToString("D8");

        return seed;
    }

    private void RefreshContinueButton()
    {
        _buttonsManager?.SetButtonActive(ContinueButtonId, SaveSlotRegistry.HasAnySave());
    }
}
