using UnityEngine;

public class WorldConfigBoot : MonoBehaviour, IBootable
{
    [SerializeField] private WorldConfig _config;
    [SerializeField] private bool _dontDestroyOnLoad = true;

    public WorldConfig Config => _config;

    public int BootSequenceNumber => 0;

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
