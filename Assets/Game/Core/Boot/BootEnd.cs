using UnityEngine;

public class BootEnd : MonoBehaviour, IVoidBootable
{
    [SerializeField] private PreGeneratorBoot _preGeneratorBoot;
    [SerializeField] private int _bootSequenceNumber = 9;
    
    public int BootSequenceNumber => _bootSequenceNumber;
    
    public void Boot()
    {
        _preGeneratorBoot.ClearAllocatedForData();
    }
}
