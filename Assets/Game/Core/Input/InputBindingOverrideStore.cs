using UnityEngine;
using UnityEngine.InputSystem;

public static class InputBindingOverrideStore
{
    private const string OverridesKey = "input_binding_overrides";

    public static void LoadInto(InputActionAsset asset)
    {
        if (asset == null || !UnityEngine.PlayerPrefs.HasKey(OverridesKey))
            return;

        var overridesJson = UnityEngine.PlayerPrefs.GetString(OverridesKey);

        if (!string.IsNullOrWhiteSpace(overridesJson))
            asset.LoadBindingOverridesFromJson(overridesJson);
    }

    public static void SaveFrom(InputActionAsset asset)
    {
        if (asset == null)
            return;

        UnityEngine.PlayerPrefs.SetString(OverridesKey, asset.SaveBindingOverridesAsJson());
        UnityEngine.PlayerPrefs.Save();
    }

    public static void Clear(InputActionAsset asset)
    {
        asset?.RemoveAllBindingOverrides();
        UnityEngine.PlayerPrefs.DeleteKey(OverridesKey);
        UnityEngine.PlayerPrefs.Save();
    }
}
