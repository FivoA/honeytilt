using UnityEngine;
using UnityEngine.Events;

public class ShittyTerrain : MonoBehaviour
{
    [SerializeField] private HoneySimulation honey;

    [SerializeField] private float decreaseSpeedBy = 0.01f;
    [SerializeField] private float decreaseAccelerationBy = 0.05f;
    
    void OnTriggerEnter(Collider other)
    {
        if (other.transform.parent != honey.transform) return;
        honey.ChangeSpeed(decreaseSpeedBy);
    }
}