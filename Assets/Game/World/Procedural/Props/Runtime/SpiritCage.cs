using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class SpiritCage : MonoBehaviour
{
    [SerializeField] private EnergyStructureInfo _info;
    [SerializeField] private ColliderBehaviour _catchZone;
    [SerializeField] private Transform _holdCenter;
    [SerializeField] private TMP_Text _holdText;
    [SerializeField] private TMP_InputField _holdSecondsInput;
    [SerializeField] private Button _confirmButton;
    [SerializeField, Min(0.1f)] private float _holdSeconds = 5f;

    private readonly HashSet<SpiritNpc> _heldSpirits = new();

    private void Awake()
    {
        if (_info == null)
            _info = GetComponentInParent<EnergyStructureInfo>();

        if (_info == null)
            _info = GetComponentInChildren<EnergyStructureInfo>(true);

        if (_holdCenter == null)
            _holdCenter = transform;

        RefreshText();
    }

    private void OnEnable()
    {
        if (_catchZone != null)
            _catchZone.OnTriggerEntered.AddListener(OnCatchZoneEntered);

        if (_confirmButton != null)
            _confirmButton.onClick.AddListener(ConfirmHoldSeconds);
    }

    private void OnDisable()
    {
        if (_catchZone != null)
            _catchZone.OnTriggerEntered.RemoveListener(OnCatchZoneEntered);

        if (_confirmButton != null)
            _confirmButton.onClick.RemoveListener(ConfirmHoldSeconds);
    }

    public void ConfirmHoldSeconds()
    {
        RefreshHoldSecondsFromInput();
        RefreshText();
    }

    private void OnCatchZoneEntered(Collider other)
    {
        if (!TryGetSpirit(other, out var spirit) || spirit.IsCaged || _heldSpirits.Contains(spirit))
            return;

        RefreshHoldSecondsFromInput();
        var holdSeconds = _holdSeconds;

        _heldSpirits.Add(spirit);
        StartCoroutine(HoldSpiritRoutine(spirit, holdSeconds));
    }

    private IEnumerator HoldSpiritRoutine(SpiritNpc spirit, float holdSeconds)
    {
        if (spirit == null)
            yield break;

        var machine = FindStateMachine(spirit);
        var previousState = machine != null ? machine.CurrentState : null;
        var cageState = EnsureCageState(spirit, machine);
        var spiritType = spirit.SpiritType;
        var rigidbody = spirit.GetComponent<Rigidbody>();
        var hadRigidbody = rigidbody != null;
        var wasKinematic = hadRigidbody && rigidbody.isKinematic;

        spirit.SetCaged(true);
        cageState.SetCage(_holdCenter != null ? _holdCenter : transform);

        if (hadRigidbody)
        {
            rigidbody.linearVelocity = Vector3.zero;
            rigidbody.angularVelocity = Vector3.zero;
            rigidbody.isKinematic = true;
        }

        if (machine != null)
        {
            machine.enabled = true;
            if (!machine.IsRunning)
                machine.Play();

            machine.EnsureNodeForState(cageState);
            machine.TrySetState(cageState);
        }

        var heldSeconds = 0f;

        while (heldSeconds < holdSeconds)
        {
            var tickSeconds = Mathf.Min(1f, holdSeconds - heldSeconds);

            if (!TryPayCagePrice(tickSeconds))
                break;

            yield return new WaitForSeconds(tickSeconds);
            heldSeconds += tickSeconds;

            if (spirit == null)
            {
                _heldSpirits.Remove(spirit);
                yield break;
            }
        }

        if (spirit == null)
        {
            _heldSpirits.Remove(spirit);
            yield break;
        }

        spirit.SetCaged(false);

        if (hadRigidbody && rigidbody != null)
            rigidbody.isKinematic = wasKinematic;

        if (machine != null)
        {
            if (previousState != null && previousState != cageState)
                machine.TrySetState(previousState);
            else
                machine.TrySetState(FindFlyState(spirit));
        }

        if (heldSeconds > 0f)
        {
            StructureGoalEventBus.RaiseSpiritHeld(new SpiritHeldStructureGoalEvent(
                _info != null ? _info.StructureId : -1,
                spiritType,
                heldSeconds
            ));
        }

        _heldSpirits.Remove(spirit);
    }

    private void RefreshText()
    {
        if (_holdText != null)
        {
            _holdText.text = GameLocalization.IsRussian
                ? $"Удерж.: {_holdSeconds:0.#} с"
                : $"Hold: {_holdSeconds:0.#}s";
        }
    }

    private static SpiritCagedOrbitState EnsureCageState(SpiritNpc spirit, FsmStateMachine machine)
    {
        var state = spirit.GetComponent<SpiritCagedOrbitState>();

        if (state == null)
            state = spirit.gameObject.AddComponent<SpiritCagedOrbitState>();

        if (machine != null)
            machine.EnsureNodeForState(state);

        return state;
    }

    private static FsmStateMachine FindStateMachine(SpiritNpc spirit)
    {
        var machine = spirit.GetComponent<FsmStateMachine>();

        if (machine == null)
            machine = spirit.GetComponentInChildren<FsmStateMachine>(true);

        if (machine == null)
            machine = spirit.GetComponentInParent<FsmStateMachine>(true);

        return machine;
    }

    private static SpiritFlyState FindFlyState(SpiritNpc spirit)
    {
        var state = spirit.GetComponent<SpiritFlyState>();

        if (state == null)
            state = spirit.GetComponentInChildren<SpiritFlyState>(true);

        if (state == null)
            state = spirit.GetComponentInParent<SpiritFlyState>(true);

        return state;
    }

    private static bool TryGetSpirit(Collider other, out SpiritNpc spirit)
    {
        spirit = other != null ? other.GetComponentInParent<SpiritNpc>() : null;
        return spirit != null;
    }

    private bool TryPayCagePrice(float holdSeconds)
    {
        if (_info == null)
        {
            Debug.LogWarning($"{nameof(SpiritCage)} cannot hold spirit without {nameof(EnergyStructureInfo)}.", this);
            return false;
        }

        if (!G.TryGet<IEnergyService>(out var energyService))
        {
            Debug.LogWarning($"{nameof(SpiritCage)} cannot hold spirit because {nameof(IEnergyService)} is missing.", this);
            return false;
        }

        var cost = _info.PricePerSpirit.Multiply(holdSeconds);
        return energyService.TryConsumeEnergy(_info.RegionId, cost);
    }

    private void RefreshHoldSecondsFromInput()
    {
        if (_holdSecondsInput == null || !TryParseSeconds(_holdSecondsInput.text, out var seconds))
            return;

        _holdSeconds = Mathf.Max(0.1f, seconds);
    }

    private static bool TryParseSeconds(string text, out float seconds)
    {
        if (float.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out seconds))
            return true;

        var normalized = text?.Replace(',', '.');
        return float.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out seconds);
    }
}
