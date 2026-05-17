using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Events;

public static class G
{
    private static readonly Dictionary<Type, object> Services = new();

    public static readonly UnityEvent<Type> OnServiceRegistered = new();
    public static readonly UnityEvent<Type> OnServiceUnregistered = new();
    
    public static void Register<TService>(TService service)
        where TService : class
    {
        if (service == null)
            return;

        Services[typeof(TService)] = service;
        
        OnServiceRegistered?.Invoke(typeof(TService));
    }

    public static void Unregister<TService>(TService service)
        where TService : class
    {
        if (!Services.TryGetValue(typeof(TService), out var registered))
            return;

        if (ReferenceEquals(registered, service))
        {
            Services.Remove(typeof(TService));
            OnServiceUnregistered?.Invoke(typeof(TService));
        }
    }

    public static bool TryGet<TService>(out TService service)
        where TService : class
    {
        if (Services.TryGetValue(typeof(TService), out var rawService) && rawService is TService typedService)
        {
            service = typedService;
            return true;
        }

        service = null;
        return false;
    }

    public static TService Get<TService>()
        where TService : class
    {
        if (TryGet(out TService service))
            return service;

        Debug.LogWarning($"Service {typeof(TService).Name} is not registered.");
        return null;
    }

    public static UniTask<TService> WaitFor<TService>() where TService : class
    {
        if (TryGet(out TService service))
        {
            return UniTask.FromResult(service);
        }
        
        var taskCompletionSource = new UniTaskCompletionSource<TService>();
        
        OnServiceRegistered.AddListener(s =>
        {
            if (s is TService typedService)
                taskCompletionSource.TrySetResult(typedService);
        });
        
        return taskCompletionSource.Task;
    }
    
    public static void Clear()
    {
        Services.Clear();
    }
}
