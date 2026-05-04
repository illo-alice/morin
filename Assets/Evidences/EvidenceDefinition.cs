using UnityEngine;

[CreateAssetMenu(fileName = "EvidenceDefinition", menuName = "Scriptable Objects/EvidenceDefinition")]
public class EvidenceDefinition : ScriptableObject
{
    public int id;
    public string evidenceName;
    public GameObject prefab;
}
