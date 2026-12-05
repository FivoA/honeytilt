using UnityEngine;
using UnityEngine.Events;

public class HoneyPot : MonoBehaviour
{
    [SerializeField] private HoneySimulation honey;
    [SerializeField] private int required = 200;
    [SerializeField] private UnityEvent onFull;

    [SerializeField] private int potOfPlayerID;
    
    public int Collected { get; private set; }
    public float Progress01 => Mathf.Clamp01((float)Collected / required);

    void OnTriggerEnter(Collider other)
    {
        Debug.Log("Honey particle entered 1");

        if (other.transform.parent != honey.transform) return;

        Debug.Log("Honey particle entered 2");
        if (honey.Collect(other.transform))
        {
            Debug.Log("Honey particle entered 3 with currently particles: " + Collected);
            Collected++;
            if (Collected == required) onFull.Invoke();
        }
    }
}