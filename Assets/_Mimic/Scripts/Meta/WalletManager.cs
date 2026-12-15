using System;
using UnityEngine;

// The coin wallet. Spending and earning only change the document; the caller saves. Named apart from the
// legacy MyAssets CoinsManager, which AdsManager still uses.
public class WalletManager : MonoBehaviour
{
    [SerializeField] private SaveManager _save;

    public event Action Changed;

    public int Coins => _save.Meta.Coins;

    public void Add(int amount)
    {
        if (amount == 0) return;
        _save.Meta.Coins += amount;
        Changed?.Invoke();
    }

    // False (nothing spent) when the wallet is short.
    public bool TrySpend(int cost)
    {
        if (Coins < cost) return false;
        _save.Meta.Coins -= cost;
        Changed?.Invoke();
        return true;
    }
}
