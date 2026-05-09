using UnityEngine;

public interface IContentPrefabFeature : ICMSFeature
{
    GameObject Prefab { get; }
}

[CreateAssetMenu(fileName = "ContentPrefab", menuName = "Game Content/Features/Prefab")]
public class ContentPrefabFeature : CMSFeature, IContentPrefabFeature
{
    [SerializeField] private GameObject _prefab;

    public GameObject Prefab => _prefab;
}
