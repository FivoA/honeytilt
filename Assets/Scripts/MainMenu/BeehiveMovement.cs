using System.Collections;
using UnityEngine;

public class BeehiveMovement : MonoBehaviour
{
    private Vector3 originalPosition;
    void Start()
    {
        originalPosition = transform.position;

        StartCoroutine(MoveBeehive());
    }

    IEnumerator MoveBeehive()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(1f, 3f));

            transform.rotation = Quaternion.Euler(0, 0, Random.Range(-5f, -25f));

            yield return new WaitForSeconds(0.15f);

            transform.rotation = Quaternion.Euler(0, 0, Random.Range(5f, 25f));

            yield return new WaitForSeconds(0.15f);
            transform.rotation = Quaternion.identity;
        }
    }
}
