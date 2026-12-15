using System;
using UnityEngine;
using DG.Tweening;

public class ConveyorHole : MonoBehaviour
{
    [HideInInspector] public bool isFilled;
    public float moveDuration = 0.35f;
    public Ease moveEase = Ease.OutSine;
    private ConveyorManager conveyorManager;

    private void Start()
    {
        conveyorManager = FindFirstObjectByType<ConveyorManager>();
    }

    private void OnCollisionEnter(Collision other)
    {
        if (!isFilled && other.gameObject.CompareTag("Ball"))
        {
            if (other.gameObject.GetComponent<Ball>().onConveyor)
                return;

            other.gameObject.GetComponent<Ball>().onConveyor = true;
            isFilled = true;
            other.gameObject.GetComponent<Rigidbody>().isKinematic = true;
            other.transform.parent = transform;
            other.transform.position = transform.position;
        }
    }
}
