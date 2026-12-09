using System;
using TMPro;
using UnityEngine;

public class HoneyCounterText : MonoBehaviour
{
    
    [SerializeField] TMP_Text text;
    [SerializeField] private HoneyPot _honeyPot;

    void Update()
    {
        text.text = "Honey: " + _honeyPot.Collected;
    }
}
