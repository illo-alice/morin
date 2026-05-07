using UnityEngine;

[CreateAssetMenu(fileName = "SpiritCatcherDefinition", menuName = "Scriptable Objects/SpiritCatcherDefinition")]
public class SpiritCatcherDefinition : ScriptableObject, IItemData
{
    public int Id => _id;
    public string Name => _name;
    public string Description => _description;
    public Sprite Icon => _icon;
    public int MaxCountInSlot => _maxCountInSlot;

    [SerializeField] private int _id;
    [SerializeField] private string _name;
    [SerializeField] private string _description;
    [SerializeField] private Sprite _icon;
    [SerializeField] private int _maxCountInSlot;
}
