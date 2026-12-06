using UnityEngine;
using UnityEngine.Events;

public class HoneyBear : MonoBehaviour
{
    [SerializeField] private HoneySimulation honey;
    
    void OnTriggerEnter(Collider other)
    {
        if (other.transform.parent != honey.transform) return;

        honey.Collect(other.transform);
    }
}