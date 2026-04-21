using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Props", menuName = "Procedural /Props")]
public class Props : ScriptableObject
{
    public List<PropData> values;
}
