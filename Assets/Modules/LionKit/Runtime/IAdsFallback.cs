/// <summary>
/// A second ad provider (e.g. Unity Ads) on the AdsManager's GameObject, used when LionAds is off.
/// A rewarded ad must end in AdsManager.Instance.NotifyRewardEarned() or NotifyRewardFailed().
/// </summary>
public interface IAdsFallback
{
    void ShowBannerAd();
    void ShowInterstitialAd();

    /// <summary>True if an ad is now showing; false and AdsManager resolves the request itself.</summary>
    bool ShowRewardedAd();
}
