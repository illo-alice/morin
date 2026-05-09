using System;
using UnityEngine;

[CreateAssetMenu(fileName = "Content", menuName = "Game Content/Content")]
public class CMSContentDefinition : ScriptableObject
{
    [SerializeField] private string _id;
    [SerializeField] private CMSFeature[] _features = Array.Empty<CMSFeature>();

    public string Id => string.IsNullOrWhiteSpace(_id) ? name : _id;
    public CMSFeature[] Features => _features ?? Array.Empty<CMSFeature>();

    public CMSContent Build()
    {
        return new CMSContent(Id, Features);
    }

    private void OnValidate()
    {
        if (string.IsNullOrWhiteSpace(_id))
            _id = name;
    }
}
