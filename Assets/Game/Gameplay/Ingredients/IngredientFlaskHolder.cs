using LiquidVolumeFX;
using UnityEngine;

public class IngredientFlaskHolder : MonoBehaviour
{
    [SerializeField] private Ingredient _ingredient;
    [SerializeField] private LiquidVolume _liquidVolume;

    public Ingredient Ingredient => _ingredient;
    public LiquidVolume LiquidVolume => _liquidVolume;

    private void Reset()
    {
        _ingredient = GetComponent<Ingredient>();
        _liquidVolume = GetComponentInChildren<LiquidVolume>(true);
    }

    private void Awake()
    {
        if (_ingredient == null)
            _ingredient = GetComponent<Ingredient>();

        if (_liquidVolume == null)
            _liquidVolume = GetComponentInChildren<LiquidVolume>(true);
    }

    public void Initialize(CMSContent content)
    {
        if (_ingredient != null)
            _ingredient.Initialize(content);

        ApplyVisual(content != null ? content.Get<IngredientData>() : null);
    }

    public void ApplyVisual(IngredientData data)
    {
        if (_liquidVolume == null || data == null)
            return;

        _liquidVolume.level = Mathf.Clamp01(data.LiquidLevel);
        _liquidVolume.alpha = Mathf.Max(_liquidVolume.alpha, data.LiquidColor.a);
        _liquidVolume.liquidColor1 = data.LiquidColor;
        _liquidVolume.liquidColor2 = data.LiquidColor2;
        _liquidVolume.liquidRimColor = data.RimColor;

        var layers = new LiquidVolume.LiquidLayer[1];
        layers[0].amount = Mathf.Clamp01(data.LiquidLevel);
        layers[0].density = Mathf.Max(0.001f, data.LiquidDensity);
        layers[0].color = data.LiquidColor;
        layers[0].murkColor = data.LiquidColor2;
        layers[0].murkiness = Mathf.Clamp01(data.Murkiness);
        layers[0].scale = Mathf.Clamp(data.Scale, 0.001f, 0.48f);
        layers[0].viscosity = Mathf.Clamp01(data.Viscosity);
        layers[0].bubblesOpacity = Mathf.Clamp01(data.BubblesOpacity);
        layers[0].adjustmentSpeed = 1f;
        layers[0].miscible = true;

        _liquidVolume.liquidLayers = layers;
        _liquidVolume.UpdateLayers(true);
    }
}
