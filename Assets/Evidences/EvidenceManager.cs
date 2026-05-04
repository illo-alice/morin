using System.Collections.Generic;
using UnityEngine;

public class EvidenceManager : MonoBehaviour, IBuildingBootable
{
    [SerializeField] private Evidence _prefab;
    [SerializeField] private Transform _root;
    [SerializeField] private Transform[] _spawnPoints;
    [SerializeField] private List<EvidenceDefinition> _evidences;
    [SerializeField] private int _sequenceNumber;

    public int SequenceNumber => _sequenceNumber;

    public Dictionary<SpiritType, EvidenceDefinition[]> EvidencesDefinitionsMap { get; set; }
    private Dictionary<SpiritType, Evidence[]> EvidencesMap { get; set; } = new();

    public void Boot(Building building)
    {
        var hash = RandomUtil.Hash(building.Data.stableId, 109);

        var spiritTypes = SpiritTypeEnum.Values;

        var result = new Dictionary<SpiritType, EvidenceDefinition[]>();
        var usedSets = new HashSet<string>();

        var countByOneSpirit = _evidences.Count / SpiritTypeEnum.Count;

        foreach (var spiritType in spiritTypes)
        {
            EvidenceDefinition[] evidencesForSpiritType;
            string setKey;

            var attempt = 0;

            do
            {
                var mixedEvidences = _evidences.MixedQueue(
                    RandomUtil.Hash(hash, (int)spiritType, attempt)
                );

                evidencesForSpiritType = new EvidenceDefinition[countByOneSpirit];

                for (var i = 0; i < countByOneSpirit && mixedEvidences.Count > 0; i++)
                {
                    evidencesForSpiritType[i] = mixedEvidences.Dequeue();
                }

                setKey = GetEvidenceSetKey(evidencesForSpiritType);

                attempt++;
            }
            while (usedSets.Contains(setKey));

            usedSets.Add(setKey);
            result.Add(spiritType, evidencesForSpiritType);
        }

        EvidencesDefinitionsMap = result;

        Spawn(hash, building.Data);
    }

    private void Spawn(int hash, BuildingData data)
    {
        foreach (var pair in EvidencesDefinitionsMap)
        {
            if (pair.Key != data.spiritType)
                continue;
            
            var toAdd = new Evidence[pair.Value.Length];

            for (var i = 0; i < pair.Value.Length; i++)
            {
                var evidence = pair.Value[i];

                var spawnHash = RandomUtil.Hash(hash, (int)pair.Key, i, 17);
                var index = RandomUtil.Range(0, _spawnPoints.Length, spawnHash, 17);

                var evidenceInstance = Instantiate(
                    _prefab,
                    _spawnPoints[index].position,
                    Quaternion.identity,
                    _root
                );

                evidenceInstance.Name = evidence.evidenceName;

                Instantiate(evidence.prefab, evidenceInstance.transform);

                toAdd[i] = evidenceInstance;
            }
            
            EvidencesMap.Add(pair.Key, toAdd);
        }
    }

    private string GetEvidenceSetKey(EvidenceDefinition[] evidences)
    {
        var ids = new List<int>();

        foreach (var evidence in evidences)
        {
            ids.Add(evidence.id);
        }

        ids.Sort();

        return string.Join("_", ids);
    }
}