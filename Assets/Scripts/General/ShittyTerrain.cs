using UnityEngine;
using UnityEngine.Events;

public class ShittyTerrain : MonoBehaviour
{
    [SerializeField] private HoneySimulation honey;

    [Tooltip("Chance per second that each droplet touching this terrain is left behind")]
    [SerializeField] private float dropChancePerSecond = 0.5f;
    void OnTriggerEnter(Collider other)
    {
        if (other.transform.parent != honey.transform) return;
        
        if (Random.value > dropChancePerSecond * Time.fixedDeltaTime) return;
 
        if (honey) honey.DropDroplet(other.transform);    
    }
}