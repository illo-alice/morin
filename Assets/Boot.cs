using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Boot : MonoBehaviour
{
    private List<IBootable>  _bootables;

    private void Awake()
    {
        _bootables = GetComponentsInChildren<IBootable>().ToList();

        _bootables.Sort((first, second) =>
        {
            if (first.BootSequenceNumber > second.BootSequenceNumber)
            {
                return 1;
            }
            if (first.BootSequenceNumber < second.BootSequenceNumber)
            {
                return -1;
            }

            return 0;
        });

        foreach (var bootable in _bootables)
        {
            bootable.Boot();
        }
    }
}

public interface IBootable
{
    int BootSequenceNumber { get; }
    void Boot();
}
