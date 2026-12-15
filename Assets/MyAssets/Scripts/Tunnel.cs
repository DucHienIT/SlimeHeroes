using DG.Tweening;
using RDG;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class Tunnel : MonoBehaviour
{
    public List<BallBox> ballBoxes;
    public TextMeshPro text;

    private void Start()
    {
        ballBoxes.AddRange(GetComponentsInChildren<BallBox>());

        foreach (BallBox ballBox in ballBoxes)
        {
            Vector3 pos = ballBox.transform.position;
            pos.z = 5;

            ballBox.transform.position = pos;
        }

        Vector3 ballBoxepos = ballBoxes[0].transform.localPosition;
        ballBoxepos.z = 0;

        ballBoxes[0].transform.localPosition = ballBoxepos;

        text.text = ballBoxes.Count.ToString();
    }

    public void MoveNextBallBox()
    {
        ballBoxes.RemoveAt(0);
        text.text = ballBoxes.Count.ToString();

        if (ballBoxes.Count > 0)
        {
            AudioManager.Instance.Play("Move");
            ballBoxes[0].transform.DOLocalMoveZ(0, .5f);
        }
        else
        {
            Vibration.Vibrate(50);
            AudioManager.Instance.Play("BoxDestroy");
            transform.DOScale(Vector3.zero, .2f).SetEase(Ease.InQuad).OnComplete(() =>
            {
                Destroy(gameObject);
            });
            FindFirstObjectByType<GameManager>().CheckOtherBoxes();
        }
    }
}