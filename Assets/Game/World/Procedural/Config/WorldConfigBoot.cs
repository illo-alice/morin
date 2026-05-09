using UnityEngine;

public class WorldConfigBoot : MonoBehaviour, IBootable
{
    [SerializeField] private int _bootSequenceNumber = 0;
    [SerializeField] private WorldConfig _config;
    [SerializeField] private bool _dontDestroyOnLoad = true;

    public static WorldConfigBoot Instance { get; private set; }
    public WorldConfig Config => _config;

    public int BootSequenceNumber => _bootSequenceNumber;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void Boot()
    {
        if (_config == null)
        {
            Debug.LogError($"{nameof(WorldConfigBoot)} requires a {nameof(WorldConfig)} asset.", this);
            return;
        }

        WorldParameters.Initialize(_config);

        if (_dontDestroyOnLoad)
            DontDestroyOnLoad(gameObject);
    }
}
