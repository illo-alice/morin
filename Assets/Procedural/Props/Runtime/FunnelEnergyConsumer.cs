using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class FunnelEnergyConsumer : MonoBehaviour
{
    [SerializeField] private EnergyStructureInfo _info;
    [SerializeField] private EnergyFilter _energyFilter = new();
    [SerializeField] private TMP_Text _availableText;
    [SerializeField] private TMP_InputField _amountInput;
    [SerializeField] private Button _confirmButton;

    private EnergyType SelectedEnergyType => _energyFilter.Value;

    private void Awake()
    {
        if (_info == null)
            _info = GetComponent<EnergyStructureInfo>();

        _energyFilter.Initialize(EnergyTypeEnum.Values);
        RefreshAvailableText();
    }

    private void OnEnable()
    {
        _energyFilter.Bind();
        _energyFilter.OnChanged.AddListener(OnEnergyTypeChanged);

        if (_confirmButton != null)
            _confirmButton.onClick.AddListener(Confirm);

        RefreshAvailableText();
    }

    private void OnDisable()
    {
        _energyFilter.OnChanged.RemoveListener(OnEnergyTypeChanged);
        _energyFilter.Unbind();

        if (_confirmButton != null)
            _confirmButton.onClick.RemoveListener(Confirm);
    }

    public void Confirm()
    {
        if (_info == null)
        {
            Debug.LogWarning($"{nameof(FunnelEnergyConsumer)} has no {nameof(EnergyStructureInfo)} reference.", this);
            return;
        }

        if (EnergyRegistry.Instance == null)
        {
            Debug.LogWarning($"{nameof(FunnelEnergyConsumer)} cannot drain energy because {nameof(EnergyRegistry)} is missing.", this);
            return;
        }

        if (_amountInput == null || !TryParseAmount(_amountInput.text, out var amount))
        {
            Debug.LogWarning($"{nameof(FunnelEnergyConsumer)} cannot parse drain amount.", this);
            return;
        }

        amount = Mathf.Max(0f, amount);
        if (amount <= 0f)
            return;

        var energyType = SelectedEnergyType;
        var regionId = _info.RegionId;
        var available = EnergyRegistry.Instance.GetEnergy(regionId).Get(energyType);

        if (!EnergyRegistry.Instance.TryConsumeEnergy(regionId, energyType, amount))
        {
            Debug.LogWarning(
                $"{nameof(FunnelEnergyConsumer)} cannot drain {amount:0.00} {energyType} from region {regionId}. Available: {available:0.00}.",
                this
            );
            RefreshAvailableText();
            return;
        }

        StructureGoalEventBus.RaiseEnergyConsumed(new EnergyConsumedStructureGoalEvent(
            _info.StructureId,
            regionId,
            energyType,
            amount
        ));

        RefreshAvailableText();
    }

    public void DrainSelectedEnergy()
    {
        Confirm();
    }

    private void OnEnergyTypeChanged(EnergyType _)
    {
        RefreshAvailableText();
    }

    public void RefreshAvailableText()
    {
        if (_availableText == null || _info == null || EnergyRegistry.Instance == null)
            return;

        var energyType = SelectedEnergyType;
        var available = EnergyRegistry.Instance.GetEnergy(_info.RegionId).Get(energyType);
        _availableText.text = $"{energyType}: {available:0.00} available";
    }

    private static bool TryParseAmount(string text, out float amount)
    {
        if (float.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out amount))
            return true;

        var normalized = text?.Replace(',', '.');
        return float.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out amount);
    }
}
