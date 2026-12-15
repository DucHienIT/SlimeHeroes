using DG.Tweening;
using RDG;
using System.Collections.Generic;
using UnityEngine;

public class Box : MonoBehaviour
{
    public List<Transform> ballPoints;
    public MeshRenderer rend;
    [HideInInspector] public int queueIndex;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Ball"))
        {
            if (ballPoints.Count > 0)
            {
                if (other.GetComponent<MeshRenderer>().sharedMaterial != rend.sharedMaterial)
                    return;

                AudioManager.Instance.Play("BallToBox");
                Vibration.Vibrate(30);

                other.GetComponent<SphereCollider>().enabled = false;
                other.transform.parent = transform;
                DOTween.Kill(other.transform);
                other.transform.DOLocalMove(ballPoints[0].localPosition, .24f).SetEase(Ease.OutSine);

                ballPoints.RemoveAt(0);

                if (ballPoints.Count == 0)
                {
                    DestroyThisBox();
                }
            }
        }
    }

    public void DestroyThisBox()
    {
        AudioManager.Instance.Play("BoxDestroy");
        Vibration.Vibrate(50);

        DOTween.Kill(transform);
        Vector3 original = transform.localScale;
        Sequence seq = DOTween.Sequence();
        seq.Append(transform.DOScale(original * 1.15f, 0.15f).SetEase(Ease.OutQuad));
        seq.Append(transform.DOScale(Vector3.zero, 0.20f).SetEase(Ease.InQuad));
        seq.OnComplete(() =>
        {
            FindFirstObjectByType<BallBoxSpawner>().RemoveSpecificBox(queueIndex, gameObject);          
        });

        FindFirstObjectByType<GameManager>().CheckGameWin();
    }
}
