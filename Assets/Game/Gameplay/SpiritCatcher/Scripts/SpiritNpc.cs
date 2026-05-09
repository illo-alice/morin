using System;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public class SpiritNpc : MonoBehaviour, IHittable, IWorldObjectStateHandler
{
    [SerializeField] private Building _building;
    [SerializeField] private SpiritType _spiritType;
    [SerializeField] private TMP_Text _typeText;

    public event Action<SpiritNpc> HitReceived;

    public SpiritType SpiritType => _building != null && _building.Data != null ? _building.Data.spiritType : _spiritType;
    public bool WasHit { get; private set; }
    public bool IsCaged { get; private set; }

    private void Awake()
    {
        RefreshTypeText();
    }

    public void Initialize(Building building)
    {
        _building = building;

        if (_building != null && _building.Data != null)
            _spiritType = _building.Data.spiritType;

        RefreshTypeText();
    }

    public void Initialize(SpiritType spiritType)
    {
        _building = null;
        _spiritType = spiritType;
        RefreshTypeText();
    }

    public void Hit()
    {
        WasHit = true;
        HitReceived?.Invoke(this);
    }

    public void ResetHitState()
    {
        WasHit = false;
    }

    public void SetCaged(bool isCaged)
    {
        IsCaged = isCaged;
    }

    public void RemoveFromPersistence()
    {
        var persistent = GetComponent<PersistentWorldObject>();

        if (persistent != null)
            persistent.RemoveFromPersistence();
    }

    public bool TryCaptureState(out string stateJson)
    {
        stateJson = JsonUtility.ToJson(new State
        {
            spiritType = SpiritType,
            wasHit = WasHit,
            isCaged = IsCaged
        });
        return true;
    }

    public void ApplyState(string stateJson)
    {
        if (string.IsNullOrEmpty(stateJson))
            return;

        var state = JsonUtility.FromJson<State>(stateJson);
        _building = null;
        _spiritType = state.spiritType;
        WasHit = state.wasHit;
        IsCaged = state.isCaged;
        RefreshTypeText();
    }

    private void RefreshTypeText()
    {
        if (_typeText != null)
            _typeText.text = SpiritType.ToString();
    }

    [Serializable]
    private struct State
    {
        public SpiritType spiritType;
        public bool wasHit;
        public bool isCaged;
    }
}
