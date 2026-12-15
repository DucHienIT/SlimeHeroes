using DG.Tweening;
using TMPro;
using UnityEngine;

// Coins fanning up out of an opened chest plus a rising "+N" (demo Menu.coinBurst). The coins and
// the label are authored children, reused for every burst; the object starts inactive.
public class CoinBurst : MonoBehaviour
{
    [SerializeField] private RectTransform _rect;
    [SerializeField] private RectTransform[] _coins;
    [SerializeField] private CanvasGroup[] _coinGroups;
    [SerializeField] private TMP_Text _label;
    [SerializeField] private CanvasGroup _labelGroup;
    [Header("Motion")]
    [SerializeField] private float _coinTime;
    [SerializeField] private float _coinStagger;
    [SerializeField] private float _spreadX;
    [SerializeField] private float _spreadXStep;
    [SerializeField] private float _riseY;
    [SerializeField] private float _riseYStep;
    [SerializeField] private float _startScale;
    [SerializeField] private float _endScale;
    [SerializeField] private float _labelTime;
    [SerializeField] private float _labelRise;

    public void Play(RectTransform anchor, int coins)
    {
        DOTween.Kill(this);
        gameObject.SetActive(true);
        _rect.position = anchor.position;
        var seq = DOTween.Sequence().SetId(this).SetUpdate(true).SetLink(gameObject);
        for (int i = 0; i < _coins.Length; i++)
        {
            // the demo's fan: cos(i * 0.63) sideways, rows of 4 rising
            var target = new Vector2(Mathf.Round(Mathf.Cos(i * 0.63f) * (_spreadX + (i % 3) * _spreadXStep)), _riseY + (i % 4) * _riseYStep);
            var c = _coins[i];
            c.anchoredPosition = Vector2.zero;
            c.localScale = Vector3.one * _startScale;
            _coinGroups[i].alpha = 0f;
            float at = i * _coinStagger;
            seq.Insert(at, _coinGroups[i].DOFade(1f, 0.01f));
            seq.Insert(at, c.DOAnchorPos(target, _coinTime).SetEase(Ease.OutQuad));
            seq.Insert(at, c.DOScale(_endScale, _coinTime));
            seq.Insert(at + _coinTime * 0.75f, _coinGroups[i].DOFade(0f, _coinTime * 0.25f));
        }
        _label.text = "+" + UiFormat.N(coins);
        var lr = _label.rectTransform;
        lr.anchoredPosition = Vector2.zero;
        _labelGroup.alpha = 0f;
        seq.Insert(0f, _labelGroup.DOFade(1f, _labelTime * 0.2f));
        seq.Insert(0f, lr.DOAnchorPosY(_labelRise, _labelTime).SetEase(Ease.OutQuad));
        seq.Insert(_labelTime * 0.6f, _labelGroup.DOFade(0f, _labelTime * 0.4f));
        seq.OnComplete(() => gameObject.SetActive(false));
    }
}
