using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class ProceduralWorkScheduler : MonoBehaviour
{
    private const float DefaultFrameBudgetMs = 3f;

    private static ProceduralWorkScheduler _instance;

    [SerializeField] private float _frameBudgetMs = DefaultFrameBudgetMs;

    private readonly Queue<WorkItem> _queue = new();
    private WorkItem _current;

    public static ProceduralWorkHandle Enqueue(IEnumerator routine)
    {
        var handle = new ProceduralWorkHandle();

        if (routine == null)
        {
            handle.Complete();
            return handle;
        }

        Instance._queue.Enqueue(new WorkItem(routine, handle));
        return handle;
    }

    public static void ResetRuntimeState()
    {
        if (_instance == null)
            return;

        var instance = _instance;
        instance.CompleteQueuedWork();
        _instance = null;

        if (instance != null)
            Destroy(instance.gameObject);
    }

    private static ProceduralWorkScheduler Instance
    {
        get
        {
            if (_instance != null)
                return _instance;

            var gameObject = new GameObject(nameof(ProceduralWorkScheduler));
            gameObject.AddComponent<ProceduralWorkScheduler>();

            return _instance;
        }
    }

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
        if (_instance != this)
            return;

        CompleteQueuedWork();
        _instance = null;
    }

    private void Update()
    {
        var deadline = Time.realtimeSinceStartup + Mathf.Max(0.1f, _frameBudgetMs) / 1000f;

        while (Time.realtimeSinceStartup < deadline)
        {
            if (_current == null && !TryDequeueNext())
                return;

            if (_current.Handle.IsCancelled || !_current.Routine.MoveNext())
            {
                _current.Handle.Complete();
                _current = null;
            }
        }
    }

    private bool TryDequeueNext()
    {
        while (_queue.Count > 0)
        {
            var item = _queue.Dequeue();

            if (item.Handle.IsCancelled)
            {
                item.Handle.Complete();
                continue;
            }

            _current = item;
            return true;
        }

        return false;
    }

    private void CompleteQueuedWork()
    {
        if (_current != null)
        {
            _current.Handle.Complete();
            _current = null;
        }

        while (_queue.Count > 0)
            _queue.Dequeue().Handle.Complete();
    }

    private sealed class WorkItem
    {
        public readonly IEnumerator Routine;
        public readonly ProceduralWorkHandle Handle;

        public WorkItem(IEnumerator routine, ProceduralWorkHandle handle)
        {
            Routine = routine;
            Handle = handle;
        }
    }
}
