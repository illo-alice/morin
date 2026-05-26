using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

    [Serializable]
    public class BiomeFilter : EnumFilter<BiomeType>
    {
    }

    [Serializable]
    public class MobFilter : EnumFilter<MobType>
    {
    }

    [Serializable]
    public class SpiritFilter : EnumFilter<SpiritType>
    {
    }

    [Serializable]
    public class EnergyFilter : EnumFilter<EnergyType>
    {
    }

    [Serializable]
    public class MobLevelFilter : EnumFilter<MobLevel>
    {
    }

    [Serializable]
    public class EnumFilter<T> where T : Enum
    {
        [SerializeField] private Button _previousButton;
        [SerializeField] private Button _nextButton;
        [SerializeField] private TMP_Text _valueText;

        public readonly UnityEvent<T> OnChanged = new();
        private T[] _values = Array.Empty<T>();
        private int _index;

        public T Value
        {
            get => _values.Length > 0
                ? _values[Mathf.Clamp(_index, 0, _values.Length - 1)]
                : default;

            set
            {
                if (_values == null || _values.Length == 0)
                    return;

                int newIndex = Array.IndexOf(_values, value);

                if (newIndex < 0)
                {
                    Debug.LogWarning($"Value {value} not found in EnumFilter");
                    return;
                }

                if (_index == newIndex)
                    return;

                _index = newIndex;
                RefreshText();
                OnChanged.Invoke(Value);
            }
        }

        public void Initialize(T[] values)
        {
            _values = values ?? Array.Empty<T>();
            _index = Mathf.Clamp(_index, 0, Mathf.Max(0, _values.Length - 1));
            RefreshText();
        }
        
        public void Bind()
        {
            if (_previousButton != null)
                _previousButton.onClick.AddListener(Previous);

            if (_nextButton != null)
                _nextButton.onClick.AddListener(Next);
        }

        public void Unbind()
        {
            if (_previousButton != null)
                _previousButton.onClick.RemoveListener(Previous);

            if (_nextButton != null)
                _nextButton.onClick.RemoveListener(Next);
        }

        public void SetInteractable(bool interactable)
        {
            if (_previousButton != null)
                _previousButton.interactable = interactable;

            if (_nextButton != null)
                _nextButton.interactable = interactable;
        }

        private void Previous()
        {
            Move(-1);
        }

        private void Next()
        {
            Move(1);
        }

        private void Move(int delta)
        {
            if (_values.Length == 0)
                return;

            _index = (_index + delta + _values.Length) % _values.Length;
            OnChanged.Invoke(Value);
            RefreshText();
        }

        private void RefreshText()
        {
            if (_valueText != null)
                _valueText.text = _values.Length > 0 ? GameLocalization.TranslateEnum(Value) : string.Empty;
        }
    }
