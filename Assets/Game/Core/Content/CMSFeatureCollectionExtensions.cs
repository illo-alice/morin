using System.Collections.Generic;

public static class CMSFeatureCollectionExtensions
{
    public static bool TryGetFeature<TFeature>(
        this IEnumerable<ICMSFeature> features,
        out TFeature feature)
        where TFeature : class, ICMSFeature
    {
        feature = null;

        if (features == null)
            return false;

        foreach (var rawFeature in features)
        {
            if (rawFeature is not TFeature typedFeature)
                continue;

            feature = typedFeature;
            return true;
        }

        return false;
    }
}
