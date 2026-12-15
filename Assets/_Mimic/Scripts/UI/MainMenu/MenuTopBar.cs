using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Menu top bar (demo .mtop): level badge + XP bar, coins, settings. Coins gained or spent in the menu (a chest,
// a quest, a talent draw) count to the new total while the coin punches.
public class MenuTopBar : MonoBehaviour
{
    [SerializeField] private Button _level;
    [SerializeField] private TMP_Text _levelText;
    [SerializeField] private UiBar _xp;
    [SerializeField] private Button _coins;
    [SerializeField] private TMP_Text _coinsText;
    [SerializeField] private RectTransform _coinIcon;
    [SerializeField] private Button _settings;
    [Header("Motion")]
    [SerializeField] private float _countTime;
    [SerializeField] private float _coinPunch;

    // -1: nothing shown yet.
    private int _shownCoins = -1;

    public Button Level => _level;
    public Button Coins => _coins;
    public Button Settings => _settings;

    // animate: count to a changed total (the menu is up); otherwise show it as it is (the menu opening).
    public void Refresh(UiContext ctx, bool animate)
    {
        var account = ctx.Account;
        int need = account.XpNeeded(account.Level);
        _levelText.text = "Level " + account.Level;
        _xp.Set(need > 0 ? (float)account.Xp / need : 0f);

        int coins = ctx.Coins.Coins;
        if (coins == _shownCoins) return;
        DOTween.Kill(this);
        DOTween.Kill(_coinIcon);
        _coinIcon.localScale = Vector3.one;
        int from = _shownCoins;
        _shownCoins = coins;
        if (!animate || from < 0 || !gameObject.activeInHierarchy)
        {
            _coinsText.text = UiFormat.N(coins);
            return;
        }
        DOVirtual.Float(from, coins, _countTime, v => _coinsText.text = UiFormat.N(Mathf.RoundToInt(v)))
            .SetEase(Ease.OutQuad).SetId(this).SetUpdate(true).SetLink(gameObject);
        _coinIcon.DOPunchScale(Vector3.one * _coinPunch, _countTime, 6, 0.6f).SetUpdate(true).SetLink(gameObject);
    }
}
