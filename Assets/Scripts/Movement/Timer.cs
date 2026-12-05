using System.Collections;
using UnityEngine;

public class Timer : MonoBehaviour
{
    private Transform startPoint;
    [SerializeField] private Transform endPoint;
    [SerializeField] private float gameDuration = 60f;

    private void Start()
    {
        startPoint = transform;
        StartCoroutine(MoveBee());
    }

    private IEnumerator MoveBee()
    {
        float timePassed = 0f;

        while(timePassed < gameDuration)
        {
            float t = timePassed / gameDuration;
            transform.position = Vector3.Lerp(startPoint.position, endPoint.position, t);
            timePassed += Time.deltaTime;
            yield return null;
        }

        transform.position = endPoint.position;
    }
}
