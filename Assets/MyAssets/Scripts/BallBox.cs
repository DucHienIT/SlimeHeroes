using Micosmo.SensorToolkit;
using System;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using RDG;

public class BallBox : MonoBehaviour
{
    public bool isOpen;
    private float ballSizeVal = .9f;
    public Material boxMat;
    private RaySensor raySensor;
    private GameObject topBasket;

    private void Awake()
    {
        GetComponent<RaySensor>().WorldSpace = true;
    }

    private void Start()
    {
        topBasket = FindInChildren(transform, "TopBasket");
        raySensor = GetComponent<RaySensor>();
        Invoke(nameof(CheckBackBox), .2f);
    }

    public void CheckBackBox()
    {
        var detection = raySensor.GetNearestDetection();
        if(detection)
        {
            return;
        }

        isOpen = true;
        if (topBasket)
        {
            DOTween.Kill(topBasket.transform);
            topBasket.transform.DOScale(Vector3.zero, 0.2f).SetEase(Ease.InQuad).OnComplete(() =>
            {
                Destroy(topBasket);
            });
        }
        FindInChildren(transform, "Box").GetComponent<Renderer>().material = boxMat;
    }

    public List<GameObject> balls;
    private void OnMouseDown()
    {
        if (topBasket) return;
        AudioManager.Instance.Play("DropBall");
        Vibration.Vibrate(40);

        DOTween.Kill(transform);
        Vector3 original = transform.lossyScale;
        Sequence pop = DOTween.Sequence();
        pop.Append(transform.DOScale(original * 1.2f, 0.1f).SetEase(Ease.OutQuad)).OnComplete(() =>
        {           
            foreach (GameObject ball in balls)
            {
                ball.GetComponent<SphereCollider>().enabled = true;
                ball.GetComponent<Rigidbody>().isKinematic = false;
                ball.transform.localScale = new Vector3(ballSizeVal, ballSizeVal, ballSizeVal);
                ball.transform.parent = null;

                Vector3 ballPos = ball.transform.position;
                ballPos.z = 0;
                ball.transform.position = ballPos;
            }

            FindFirstObjectByType<GameManager>().CheckOtherBoxes();
            GetComponentInParent<Tunnel>()?.MoveNextBallBox();
            Destroy(gameObject);
        });

        pop.Play();
    }

    public GameObject FindInChildren(Transform parent, string targetName)
    {
        foreach (Transform child in parent)
        {
            if (child.name == targetName)
                return child.gameObject;

            // Search in nested children
            GameObject found = FindInChildren(child, targetName);
            if (found != null)
                return found;
        }
        return null;
    }
}