using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
public class CoinsManager : MonoBehaviour
{
    public static CoinsManager Instance;

    [HideInInspector]
    public int collectedCoins;
    public TextMeshProUGUI collectedCoinsText;

    // Scene-lifetime singleton: lives on the UIRoot prefab, one per scene load. The coin amount
    // itself persists through PlayerPrefs, so nothing needs to survive a scene reload — the old
    // DontDestroyOnLoad setup dated from the multi-scene project.
    //
    // The wallet is read back in Awake, not Start, like TowerManager and TalentManager beside it.
    // Start order between components is not guaranteed, and TutorialManager.Start reads
    // collectedCoins to decide whether the guided upgrade needs a top-up: with the read still in
    // Start it saw an empty wallet, topped it up to the exact price, and that write was what the
    // later Start then loaded back — the player's coins from the first battle were gone.
    private void Awake()
    {
        Instance = this;
        collectedCoins = PlayerPrefs.GetInt("CoinsAmount", 0);
        ShowAndSave();
        // A rewarded ad shown without callbacks pays 150 coins.
        AdsManager.DefaultReward = () => AddCoins(150);
    }

    // Editor and development builds only — this is a cheat, not a feature.
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.M))
            AddCoins(50000);
    }
#endif

    public void AddCoins(int amount)
    {
        collectedCoins += amount;
        ShowAndSave();
    }

    public void LessCoins(int amount)
    {
        collectedCoins -= amount;
        ShowAndSave();
    }

    public void ShowAndSave()
    {
        SetCoinsText(collectedCoins);
        PlayerPrefs.SetInt("CoinsAmount", collectedCoins);
    }

    // The legacy Text label only exists in the old MyAssets scenes. In the TD mode the balance is
    // drawn by ChapterHeaderUI / the menu pages off collectedCoins, so this slot is left empty on
    // UIRoot.prefab and every coin write would otherwise throw from Start.
    public void SetCoinsText(int amount)
    {
        if (collectedCoinsText == null) return;
        collectedCoinsText.text = amount.ToString();
    }
}
