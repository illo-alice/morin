using UnityEngine;

public interface IContentDisplayFeature : ICMSFeature
{
    string DisplayName { get; }
    string Description { get; }
}

[CreateAssetMenu(fileName = "ContentDisplay", menuName = "Game Content/Features/Display")]
public class ContentDisplayFeature : CMSFeature, IContentDisplayFeature
{
    [SerializeField] private string _displayName;
    [SerializeField, TextArea] private string _description;

    public string DisplayName => _displayName;
    public string Description => _description;
}
