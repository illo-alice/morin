using UnityEngine;
using UnityEngine.Serialization;

public class GameContentBoot : MonoBehaviour, IBootable
{
    [SerializeField] private int _bootSequenceNumber = -100;
    [FormerlySerializedAs("_database")]
    [SerializeField] private CMS _cms;

    public int BootSequenceNumber => _bootSequenceNumber;

    public void Boot()
    {
        CMS.Initialize(_cms);
    }
}
