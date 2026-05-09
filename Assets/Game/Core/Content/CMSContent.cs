using System;
using System.Collections.Generic;
public sealed class CMSContent
{
    private readonly List<ICMSFeature> _features = new();
    private readonly Dictionary<Type, ICMSFeature> _featuresByType = new();

    public CMSContent(string id, IEnumerable<ICMSFeature> features)
    {
        Id = id;

        if (features == null)
            return;

        foreach (var feature in features)
            AddFeature(feature);
    }

    public string Id { get; }
    public IReadOnlyList<ICMSFeature> Features => _features;

    public bool Has<TFeature>()
        where TFeature : class, ICMSFeature
    {
        return TryGet<TFeature>(out _);
    }

    public bool HasFeature(Type featureType)
    {
        if (featureType == null)
            return false;

        for (var i = 0; i < _features.Count; i++)
        {
            if (_features[i] != null && featureType.IsInstanceOfType(_features[i]))
                return true;
        }

        return false;
    }

    public bool TryGet<TFeature>(out TFeature feature)
        where TFeature : class, ICMSFeature
    {
        feature = null;

        if (_featuresByType.TryGetValue(typeof(TFeature), out var rawFeature))
        {
            feature = rawFeature as TFeature;
            return feature != null;
        }

        for (var i = 0; i < _features.Count; i++)
        {
            if (_features[i] is not TFeature typedFeature)
                continue;

            feature = typedFeature;
            _featuresByType[typeof(TFeature)] = typedFeature;
            return true;
        }

        return false;
    }

    public TFeature Get<TFeature>()
        where TFeature : class, ICMSFeature
    {
        return TryGet<TFeature>(out var feature) ? feature : null;
    }

    public bool HasFeatures(params Type[] featureTypes)
    {
        if (featureTypes == null || featureTypes.Length == 0)
            return true;

        for (var i = 0; i < featureTypes.Length; i++)
        {
            var featureType = featureTypes[i];

            if (featureType == null)
                continue;

            if (!_featuresByType.ContainsKey(featureType))
                return false;
        }

        return true;
    }

    public void AddFeature(ICMSFeature feature)
    {
        if (feature == null || _features.Contains(feature))
            return;

        _features.Add(feature);
        RegisterFeatureType(feature.GetType(), feature);
    }

    private void RegisterFeatureType(Type type, ICMSFeature feature)
    {
        while (type != null && type != typeof(object))
        {
            _featuresByType.TryAdd(type, feature);

            var interfaces = type.GetInterfaces();

            for (var i = 0; i < interfaces.Length; i++)
                _featuresByType.TryAdd(interfaces[i], feature);

            type = type.BaseType;
        }
    }
}

public readonly struct CMSContentQuery
{
    private readonly CMSContent _content;

    public CMSContentQuery(CMSContent content)
    {
        _content = content;
    }

    public bool Exists => _content != null;

    public bool With(out CMSContent content, params Type[] featureTypes)
    {
        content = _content;
        return _content != null && _content.HasFeatures(featureTypes);
    }

    public bool With(params Type[] featureTypes)
    {
        return _content != null && _content.HasFeatures(featureTypes);
    }

    public bool With<TFeature>(out CMSContent content, out TFeature feature)
        where TFeature : class, ICMSFeature
    {
        content = _content;
        feature = null;
        return _content != null && _content.TryGet(out feature);
    }

    public bool With<TFirst, TSecond>(
        out CMSContent content,
        out TFirst first,
        out TSecond second)
        where TFirst : class, ICMSFeature
        where TSecond : class, ICMSFeature
    {
        content = _content;
        first = null;
        second = null;

        return _content != null &&
               _content.TryGet(out first) &&
               _content.TryGet(out second);
    }

    public bool With<TFirst, TSecond, TThird>(
        out CMSContent content,
        out TFirst first,
        out TSecond second,
        out TThird third)
        where TFirst : class, ICMSFeature
        where TSecond : class, ICMSFeature
        where TThird : class, ICMSFeature
    {
        content = _content;
        first = null;
        second = null;
        third = null;

        return _content != null &&
               _content.TryGet(out first) &&
               _content.TryGet(out second) &&
               _content.TryGet(out third);
    }
}
