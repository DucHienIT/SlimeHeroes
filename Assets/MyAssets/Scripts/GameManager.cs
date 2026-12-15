using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DG.Tweening;
using System;
using System.Collections;
using System.Collections.Generic;
using Random = UnityEngine.Random;

public class GameManager : MonoBehaviour
{
    [SerializeField] private GameObject winPanel, startPanel, commingSoonPanel, spinWheelPanel;
    public GameObject retryPanel;
    public Text levelText;
    [HideInInspector] public bool isWin, isRetry;
    private int levelNo;
    public int skipLevelCoinAmount;
    public bool isGameStarted;
    public List<GameObject> levels;
    public List<Color> frontBgColors;
    public MeshRenderer frontBgRenderer;

    void Awake()
    {
        Time.timeScale = 1;
        Application.targetFrameRate = 60;
        levelNo = PlayerPrefs.GetInt("Level", 1);
        levelText.text = "LEVEL " + levelNo;

        GameObject level = Resources.Load<GameObject>("Levels/" + levelNo);
        Vector3 pos = level.transform.position;
        pos.z = 1;
        Instantiate(level, pos, Quaternion.identity);

        int randIndex = Random.Range(0, frontBgColors.Count);
        frontBgRenderer.material.color = frontBgColors[randIndex];
    }

    public void CheckOtherBoxes()
    {
        Invoke(nameof(InvokeCheckOtherBallBoxes), .1f);
    }

    public void CheckGameWin()
    {
        var boxes = FindObjectsByType<Box>(FindObjectsSortMode.None);
        if (boxes.Length == 0)
        {
            Win();
            return;
        }

        bool allFilled = true;
        for (int i = 0; i < boxes.Length; i++)
        {
            if (boxes[i].ballPoints.Count > 0)
            {
                allFilled = false;
                break;
            }
        }

        if (allFilled)
        {
            Win();
        }
    }

    private void InvokeCheckOtherBallBoxes()
    {
        foreach (BallBox ballBox in FindObjectsByType<BallBox>(FindObjectsSortMode.None))
        {
            if (!ballBox.isOpen)
            {
                ballBox.CheckBackBox();
            }
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.P))
        {
            PlayerPrefs.DeleteAll();
        }

        if (Input.GetKeyDown(KeyCode.R))
        {
            SceneManager.LoadScene(0);
        }

        if (Input.GetKeyDown(KeyCode.N))
        {
            Next();
        }

        if (Input.GetKeyDown(KeyCode.S))
        {
            FindFirstObjectByType<BallBoxSpawner>().BringMatchingBoxesToFront();
        }

        if (Input.GetKeyDown(KeyCode.B))
        {
            PlayerPrefs.SetInt("Level", levelNo - 1);
            SceneManager.LoadScene(0);
        }
    }

    public void Retry()
    {
        if (isWin || isRetry)
            return;

        isRetry = true;
        Invoke(nameof(InvokeRetryGame), .5f);
    }

    private void InvokeRetryGame()
    {
        // 🔑 Double-check isRetry flag. If it was cancelled (set to false) by a power-up, abort.
        if (!isRetry) return;

        AudioManager.Instance.Play("Retry");
        retryPanel.SetActive(true);
        retryPanel.transform.DOScale(new Vector3(1, 1, 1), .5f);
    }
    
    public void CancelRetry()
    {
        if (isRetry)
        {
            isRetry = false;
            CancelInvoke(nameof(InvokeRetryGame));
            if (retryPanel.activeSelf)
            {
                retryPanel.SetActive(false);
            }
        }
    }

    public void Reload()
    {
        PlayClickSound();
        AdsManager.Instance.ShowInterstitialAd();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void StartGame()
    {
        PlayClickSound();
        isGameStarted = true;
        startPanel.SetActive(false);
    }

    public void Win()
    {
        if (isRetry || isWin)
            return;

        isWin = true;
        Invoke(nameof(InvokeWinGame), 1);
    }
    private void InvokeWinGame()
    {
        AudioManager.Instance.Play("Win");

        if (levelNo < 116)
        {
            winPanel.SetActive(true);
            winPanel.transform.DOScale(new Vector3(1, 1, 1), .5f);
        }
        else
        {
            commingSoonPanel.SetActive(true);
            commingSoonPanel.transform.DOScale(new Vector3(1, 1, 1), .5f);
        }
    }


    public void Next()
    {
        PlayClickSound();
        AdsManager.Instance.ShowInterstitialAd();

        PlayerPrefs.SetInt("Level", levelNo + 1);
        SceneManager.LoadScene(0);
    }
    public void ResetGame()
    {
        PlayerPrefs.DeleteAll();
        SceneManager.LoadScene(0);
    }

    public void ShowRewardVideo()
    {
        AdsManager.Instance.ShowRewardedAd();
    }

    public void OpenScene(int index)
    {
        PlayClickSound();
        AdsManager.Instance.ShowInterstitialAd();
        SceneManager.LoadScene(index);
    }

    public void SkipLevel()
    {
        PlayClickSound();
        AdsManager.Instance.ShowInterstitialAd();

        if (CoinsManager.Instance.collectedCoins >= skipLevelCoinAmount)
        {
            CoinsManager.Instance.LessCoins(skipLevelCoinAmount);
            Next();
            AudioManager.Instance.Play("Buy");
        }
        else
        {
            Toast.Instance.ShowToast("Not Enough Coins");
        }
    }

    public void SetActiveSpinWheelPanel(bool val)
    {
        PlayClickSound();
        spinWheelPanel.SetActive(val);
    }

    public void PlayClickSound()
    {
        AudioManager.Instance.Play("Click");
    }
}
