using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class Timer : MonoBehaviour
{
    private Vector3 startPoint;
    private float startTime;
    [SerializeField] private Transform endPoint;
    [SerializeField] private float gameDuration = 60f;
    [SerializeField] private UnityEvent onMovementFinished;

    private void Start()
    {
        startPoint = transform.position;
        startTime = Time.time;
    }

    private void Update()
    {
        float t = (Time.time - startTime) / gameDuration;
        if(t >= 1f)
        {
            transform.position = endPoint.position;
            onMovementFinished?.Invoke();
            Destroy(this);
        }
        transform.position = Vector3.Lerp(startPoint, endPoint.position, t);
    }
}
