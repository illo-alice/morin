using System;
using UnityEngine;

public class PlayerGameObject : MonoBehaviour
{
    public static GameObject Value;

    private void Awake()
    {
        Value = gameObject;
    }
}
