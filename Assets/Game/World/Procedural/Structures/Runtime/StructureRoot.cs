using UnityEngine;

[DisallowMultipleComponent]
public class StructureRoot : MonoBehaviour
{
    public StructureContext Context { get; private set; }
    public bool IsInitialized { get; private set; }
    public CMSContent Content => Context.Content;
    public int StableId => Context.StableId;
    public int RegionId => Context.RegionId;
    public StructureTypeFeature Type => Context.Type;
    public string TypeId => Context.TypeId;

    public void Initialize(StructureContext context)
    {
        Context = context;
        IsInitialized = true;

        var modules = GetComponentsInChildren<IStructureRuntimeModule>(true);

        for (var i = 0; i < modules.Length; i++)
        {
            if (ReferenceEquals(modules[i], this))
                continue;

            modules[i].Initialize(context);
        }
    }
}
