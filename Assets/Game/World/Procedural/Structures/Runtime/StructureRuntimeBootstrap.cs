using UnityEngine;

public static class StructureRuntimeBootstrap
{
    public static StructureRoot Initialize(GameObject instance, ProceduralSpawnInstance proceduralSpawnInstance, ChunkData chunkData)
    {
        if (instance == null)
            return null;

        if (instance.GetComponent<StructureIdentity>() == null)
            instance.AddComponent<StructureIdentity>();

        if (instance.GetComponent<StructureInstanceData>() == null)
            instance.AddComponent<StructureInstanceData>();

        var root = instance.GetComponent<StructureRoot>();

        if (root == null)
            root = instance.AddComponent<StructureRoot>();

        root.Initialize(new StructureContext(instance, proceduralSpawnInstance, chunkData));
        return root;
    }
}
