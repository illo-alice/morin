using UnityEngine;

public class WorldConfigBoot : MonoBehaviour, IVoidBootable
{
    [SerializeField] private int _bootSequenceNumber = 0;
    [SerializeField] private WorldConfig _config;
    [SerializeField] private bool _dontDestroyOnLoad = true;

    public static WorldConfigBoot Instance => G.TryGet<WorldConfigBoot>(out var instance) ? instance : null;
    public WorldConfig Config => _config;

    public int BootSequenceNumber => _bootSequenceNumber;

    private void Awake()
    {
        if (G.TryGet<WorldConfigBoot>(out var instance) && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        G.Register(this);
    }

    private void OnDestroy()
    {
        G.Unregister(this);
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
