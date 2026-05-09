using UnityEngine;

public interface IMinimapIconFeature : ICMSFeature
{
    Sprite MinimapIcon { get; }
}

[CreateAssetMenu(fileName = "MinimapIcon", menuName = "Game Content/Features/Minimap/Icon")]
public class MinimapIconFeature : CMSFeature, IMinimapIconFeature
{
    [SerializeField] private Sprite _icon;

    public Sprite MinimapIcon => _icon;
}
