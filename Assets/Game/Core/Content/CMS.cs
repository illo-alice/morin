using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "CMS", menuName = "Game Content/CMS")]
public class CMS : ScriptableObject
{
    private static CMS _runtimeCMS;
    private static CMS _active;

    [SerializeField] private List<CMSContentDefinition> _authoredContent = new();

    private readonly List<CMSContent> _runtimeContent = new();
    private readonly Dictionary<string, CMSContent> _contentById = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<Type, List<CMSContent>> _contentByFeatureType = new();

    public static CMS Active => _active ??= GetRuntimeCMS();
    public IReadOnlyList<CMSContentDefinition> AuthoredContent => _authoredContent;
    public IReadOnlyList<CMSContent> RuntimeContent => _runtimeContent;

    public static void Initialize(CMS cms)
    {
        _active = cms != null ? cms : GetRuntimeCMS();
        Active.Rebuild();
    }

    public static CMSContentQuery TryGet(string id)
    {
        return new CMSContentQuery(Active.TryGetContent(id, out var content) ? content : null);
    }

    public static bool TryGet(string id, out CMSContent content)
    {
        return Active.TryGetContent(id, out content);
    }

    public static bool TryGet<TFeature>(string id, out CMSContent content, out TFeature feature)
        where TFeature : class, ICMSFeature
    {
        content = null;
        feature = null;
        return Active.TryGetContent(id, out content) && content.TryGet(out feature);
    }

    public static CMSContent Get(string id)
    {
        return TryGet(id, out var content) ? content : null;
    }

    public static bool Contains(string id)
    {
        return Active.ContainsContent(id);
    }

    public static IReadOnlyList<CMSContent> GetAll()
    {
        return Active.GetAllContent();
    }

    public static IReadOnlyList<CMSContent> GetAllWith<TFeature>()
        where TFeature : class, ICMSFeature
    {
        return Active.GetAllContentWith<TFeature>();
    }

    public static void RegisterRuntime(CMSContent content)
    {
        Active.RegisterRuntimeContent(content);
    }

    public static void RemoveRuntimeWith<TFeature>()
        where TFeature : class, ICMSFeature
    {
        Active.RemoveRuntimeContent(content => content.Has<TFeature>());
    }

    public static void RemoveRuntime(Predicate<CMSContent> match)
    {
        Active.RemoveRuntimeContent(match);
    }

    private void Rebuild()
    {
        _contentById.Clear();
        _contentByFeatureType.Clear();

        for (var i = 0; i < _authoredContent.Count; i++)
        {
            if (_authoredContent[i] != null)
                RegisterContent(_authoredContent[i].Build(), false);
        }

        for (var i = 0; i < _runtimeContent.Count; i++)
            RegisterContent(_runtimeContent[i], false);
    }

    private void RegisterRuntimeContent(CMSContent content)
    {
        if (content == null)
            return;

        if (!_runtimeContent.Contains(content))
            _runtimeContent.Add(content);

        RegisterContent(content, true);
    }

    private void RemoveRuntimeContent(Predicate<CMSContent> match)
    {
        if (match == null)
            return;

        for (var i = _runtimeContent.Count - 1; i >= 0; i--)
        {
            if (match(_runtimeContent[i]))
                _runtimeContent.RemoveAt(i);
        }

        Rebuild();
    }

    private void RegisterContent(CMSContent content, bool allowReplace)
    {
        if (content == null || string.IsNullOrWhiteSpace(content.Id))
            return;

        if (_contentById.TryGetValue(content.Id, out var existing) && existing != content && !allowReplace)
        {
            Debug.LogWarning($"Duplicate CMS content id '{content.Id}'. Keeping existing content.", this);
            return;
        }

        _contentById[content.Id] = content;
        RegisterFeatureIndexes(content);
    }

    private bool TryGetContent(string id, out CMSContent content)
    {
        content = null;
        return !string.IsNullOrWhiteSpace(id) && _contentById.TryGetValue(id, out content);
    }

    private bool ContainsContent(string id)
    {
        return !string.IsNullOrWhiteSpace(id) && _contentById.ContainsKey(id);
    }

    private IReadOnlyList<CMSContent> GetAllContent()
    {
        var result = new List<CMSContent>(_contentById.Count);

        foreach (var pair in _contentById)
            result.Add(pair.Value);

        return result;
    }

    private IReadOnlyList<CMSContent> GetAllContentWith<TFeature>()
        where TFeature : class, ICMSFeature
    {
        return _contentByFeatureType.TryGetValue(typeof(TFeature), out var content)
            ? content
            : Array.Empty<CMSContent>();
    }

    private void RegisterFeatureIndexes(CMSContent content)
    {
        var features = content.Features;

        for (var i = 0; i < features.Count; i++)
            RegisterFeatureType(content, features[i].GetType());
    }

    private void RegisterFeatureType(CMSContent content, Type type)
    {
        while (type != null && type != typeof(object))
        {
            AddFeatureIndex(type, content);

            var interfaces = type.GetInterfaces();

            for (var i = 0; i < interfaces.Length; i++)
                AddFeatureIndex(interfaces[i], content);

            type = type.BaseType;
        }
    }

    private void AddFeatureIndex(Type type, CMSContent content)
    {
        if (!_contentByFeatureType.TryGetValue(type, out var list))
        {
            list = new List<CMSContent>();
            _contentByFeatureType[type] = list;
        }

        if (!list.Contains(content))
            list.Add(content);
    }

    private static CMS GetRuntimeCMS()
    {
        if (_runtimeCMS != null)
            return _runtimeCMS;

        _runtimeCMS = CreateInstance<CMS>();
        _runtimeCMS.name = "Runtime CMS";
        return _runtimeCMS;
    }

    private void OnValidate()
    {
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < _authoredContent.Count; i++)
        {
            var definition = _authoredContent[i];

            if (definition == null || string.IsNullOrWhiteSpace(definition.Id))
                continue;

            if (!ids.Add(definition.Id))
                Debug.LogWarning($"Duplicate CMS content id '{definition.Id}' in {name}.", this);
        }
    }
}
