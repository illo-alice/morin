using UnityEngine;

public class BootEnd : MonoBehaviour, IBootable
{
    [SerializeField] private PreGeneratorBoot _preGeneratorBoot;
    [SerializeField] private int _bootSequenceNumber;
    
    public int BootSequenceNumber => _bootSequenceNumber;
    
    public void Boot()
    {
        _preGeneratorBoot.ClearAllocatedForData();
    }
}
