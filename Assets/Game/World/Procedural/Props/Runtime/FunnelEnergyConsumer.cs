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

        if (_info == null)
            _info = GetComponentInParent<EnergyStructureInfo>();

        if (_info == null)
            _info = GetComponentInChildren<EnergyStructureInfo>(true);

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

        if (!G.TryGet<IEnergyService>(out var energyService))
        {
            Debug.LogWarning($"{nameof(FunnelEnergyConsumer)} cannot drain energy because {nameof(IEnergyService)} is missing.", this);
            return;
        }

        if (_amountInput == null || !EnergyVector.TryParseCents(_amountInput.text, out var amountCents))
        {
            Debug.LogWarning($"{nameof(FunnelEnergyConsumer)} cannot parse drain amount.", this);
            return;
        }

        if (amountCents <= 0)
            return;

        _amountInput.text = EnergyVector.FormatCents(amountCents);
        var energyType = SelectedEnergyType;
        var regionId = _info.RegionId;
        var available = energyService.GetEnergy(regionId).GetCents(energyType);

        if (!energyService.TryConsumeEnergyCents(regionId, energyType, amountCents))
        {
            Debug.LogWarning(
                $"{nameof(FunnelEnergyConsumer)} cannot drain {EnergyVector.FormatCents(amountCents)} {energyType} from region {regionId}. Available: {EnergyVector.FormatCents(available)}.",
                this
            );
            RefreshAvailableText();
            return;
        }

        StructureGoalEventBus.RaiseEnergyConsumed(new EnergyConsumedStructureGoalEvent(
            _info.StructureId,
            regionId,
            energyType,
            amountCents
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
        if (_availableText == null || _info == null || !G.TryGet<IEnergyService>(out var energyService))
            return;

        var energyType = SelectedEnergyType;
        var available = energyService.GetEnergy(_info.RegionId).GetCents(energyType);
        _availableText.text = GameLocalization.IsRussian
            ? $"{GameLocalization.TranslateEnum(energyType)}: {EnergyVector.FormatCents(available)} доступно"
            : $"{energyType}: {EnergyVector.FormatCents(available)} available";
    }
}
