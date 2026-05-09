using UnityEngine;

[CreateAssetMenu(fileName = "StructureEnergyPrice", menuName = "Game Content/Features/Structures/Energy Price")]
public class StructureEnergyPriceFeature : CMSFeature
{
    [SerializeField] private EnergyVector _basePrice;

    public EnergyVector BasePrice => _basePrice;
}
