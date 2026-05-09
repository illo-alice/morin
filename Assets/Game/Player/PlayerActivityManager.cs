using System;
using UnityEngine;
using UnityEngine.Events;

public sealed class PlayerActivityManager : MonoBehaviour
{
    private static PlayerActivityManager _instance;

    public static PlayerActivityManager Instance
    {
        get
        {
            if (_instance != null)
                return _instance;

            _instance = FindFirstObjectByType<PlayerActivityManager>();

            if (_instance != null)
                return _instance;

            var managerObject = new GameObject(nameof(PlayerActivityManager));
            _instance = managerObject.AddComponent<PlayerActivityManager>();
            return _instance;
        }
    }

    public static PlayerActivityManager Current => _instance;
    public static bool HasInstance => _instance != null;

    public readonly UnityEvent<PlayerActivityKind> OnActiveActivityChanged = new();

    public PlayerActivityKind ActiveActivity { get; private set; } = PlayerActivityKind.None;
    public UnityEngine.Object ActiveOwner { get; private set; }
    public bool HasActiveActivity => ActiveActivity != PlayerActivityKind.None;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
    }

    private void OnDestroy()
    {
        if (_instance == this)
            _instance = null;
    }

    public bool TryActivate(PlayerActivityKind activityKind, UnityEngine.Object owner)
    {
        if (activityKind == PlayerActivityKind.None)
            throw new ArgumentException($"{nameof(PlayerActivityKind.None)} cannot be activated.", nameof(activityKind));

        if (owner == null)
            return false;

        if (ActiveOwner != null && ActiveOwner != owner)
            return false;

        var changed = ActiveActivity != activityKind || ActiveOwner != owner;
        ActiveActivity = activityKind;
        ActiveOwner = owner;

        if (changed)
            OnActiveActivityChanged.Invoke(ActiveActivity);

        return true;
    }

    public void Deactivate(UnityEngine.Object owner)
    {
        if (owner == null || ActiveOwner != owner)
            return;

        ActiveActivity = PlayerActivityKind.None;
        ActiveOwner = null;
        OnActiveActivityChanged.Invoke(ActiveActivity);
    }

    public bool IsActiveOwner(UnityEngine.Object owner)
    {
        return owner != null && ActiveOwner == owner;
    }

    public bool CanActivate(UnityEngine.Object owner)
    {
        return owner != null && (ActiveOwner == null || ActiveOwner == owner);
    }
}

public enum PlayerActivityKind
{
    None,
    Backpack,
    Inventory,
    Minimap,
    Manipulator,
}
