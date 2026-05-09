using System;
using TMPro;
using UnityEngine;

public class EvidenceCard : MonoBehaviour
{
    [SerializeField] private TMP_Text _tmpText;

    public void Bind(string text)
    {
        _tmpText.text = text;
    }
}
