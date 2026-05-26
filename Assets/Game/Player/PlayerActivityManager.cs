using System;
using UnityEngine;
using UnityEngine.Events;

public sealed class PlayerActivityManager : MonoBehaviour
{
    public static PlayerActivityManager Instance
    {
        get
        {
            if (G.TryGet<PlayerActivityManager>(out var instance))
                return instance;

            instance = FindFirstObjectByType<PlayerActivityManager>();

            if (instance != null)
            {
                G.Register(instance);
                return instance;
            }

            var managerObject = new GameObject(nameof(PlayerActivityManager));
            return managerObject.AddComponent<PlayerActivityManager>();
        }
    }

    public static PlayerActivityManager Current => G.TryGet<PlayerActivityManager>(out var instance) ? instance : null;
    public static bool HasInstance => G.TryGet<PlayerActivityManager>(out _);

    public readonly UnityEvent<PlayerActivityKind> OnActiveActivityChanged = new();

    public PlayerActivityKind ActiveActivity { get; private set; } = PlayerActivityKind.None;
    public UnityEngine.Object ActiveOwner { get; private set; }
    public bool HasActiveActivity => ActiveActivity != PlayerActivityKind.None;

    private void Awake()
    {
        if (G.TryGet<PlayerActivityManager>(out var instance) && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        G.Register(this);
    }

    private void OnDestroy()
    {
        G.Unregister(this);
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

    public void ForceActivate(PlayerActivityKind activityKind, UnityEngine.Object owner)
    {
        if (activityKind == PlayerActivityKind.None)
            throw new ArgumentException($"{nameof(PlayerActivityKind.None)} cannot be activated.", nameof(activityKind));

        if (owner == null)
            return;

        var changed = ActiveActivity != activityKind || ActiveOwner != owner;
        ActiveActivity = activityKind;
        ActiveOwner = owner;

        if (changed)
            OnActiveActivityChanged.Invoke(ActiveActivity);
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
    GameMenu,
    Death,
}
