using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Audio/Sound Library", fileName = "SoundLibrary")]
public class SoundLibrary : ScriptableObject
{
    [SerializeField] private List<SoundCue> _cues = new();

    private Dictionary<string, SoundCue> _lookup;

    public IReadOnlyList<SoundCue> Cues => _cues;

    public bool TryGetCue(string id, out SoundCue cue)
    {
        cue = null;
        BuildLookupIfNeeded();
        return !string.IsNullOrWhiteSpace(id) && _lookup.TryGetValue(id, out cue);
    }

    private void OnValidate()
    {
        _lookup = null;
    }

    private void BuildLookupIfNeeded()
    {
        if (_lookup != null)
            return;

        _lookup = new Dictionary<string, SoundCue>();

        for (var i = 0; i < _cues.Count; i++)
        {
            var cue = _cues[i];

            if (cue == null || string.IsNullOrWhiteSpace(cue.Id))
                continue;

            if (_lookup.ContainsKey(cue.Id))
            {
                Debug.LogWarning($"Duplicate sound id '{cue.Id}' in {name}. First cue will be used.", this);
                continue;
            }

            _lookup.Add(cue.Id, cue);
        }
    }
}
