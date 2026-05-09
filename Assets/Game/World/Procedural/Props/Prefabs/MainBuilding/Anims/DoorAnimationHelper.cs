using System;
using UnityEngine;

public class DoorAnimationHelper : MonoBehaviour
{
    [SerializeField] private Door _door;
    [SerializeField] private Animator _animator;
    [SerializeField] private string _opened = "Opened";
    [SerializeField] private string _closed = "Closed";
    
    private void Awake()
    {
        _door.OnStateChanged.AddListener(OnStateChanged);
    }

    public void OnStateChanged(DoorState newState, bool afterDelta)
    {
        var stateName = newState == DoorState.Open ? _opened : _closed;

        if (afterDelta)
        {
            _animator.Play(stateName, 0, 1f);
            _animator.Update(0f);
        }
        else
        {
            _animator.Play(stateName, 0, 0f);
        }
    }
    
    private void OnDestroy()
    {
        if (_door != null)
            _door.OnStateChanged.RemoveListener(OnStateChanged);
    }
}
