using System.Collections.Generic;
using UnityEngine;
#if HAS_LION_APPLOVIN_SDK
using LionStudios.Suite.Ads;
#endif

/// <summary>
/// The one door every ad goes through (LionKit). Behind it is <b>LionAds</b>
/// (<c>com.lionstudios.release.lionads</c>, AppLovin MAX underneath), which fires the whole
/// <c>reward_video_*</c> / <c>interstitial_*</c> half of Lion's event spec itself.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="ShowRewardedAd(System.Action, System.Action, string)"/> runs exactly one of its two
/// callbacks, and only once the ad is closed, never on the tap.
/// </para>
/// <para>
/// A second provider (e.g. Unity Ads) can sit on the same GameObject as an <see cref="IAdsFallback"/>;
/// it is used only when <see cref="usingLionAds"/> is off and <see cref="usingUnityAds"/> is on.
/// </para>
/// <para>
/// Game hooks, all optional: <see cref="AdContextProvider"/> stamps the mission on every ad event,
/// <see cref="RewardWatched"/> counts watched rewarded ads, <see cref="DefaultReward"/> pays a
/// rewarded ad shown without callbacks.
/// </para>
/// </remarks>
public class AdsManager : MonoBehaviour
{
    public static AdsManager Instance;

    public bool enableAds;

    [Tooltip("Route through LionAds (AppLovin MAX). Checked before the two below and wins - this " +
             "is what Lion's MVP submission requires, and the only provider whose ad events reach " +
             "the Lion dashboard.")]
    public bool usingLionAds = true;

    [Tooltip("Use the IAdsFallback component on this GameObject (e.g. Unity Ads) when LionAds is off.")]
    public bool usingUnityAds;

    [Header("Which formats may show")]
    [Tooltip("Interstitials: the full-screen ad nobody asked for. Off, every ShowInterstitialAd " +
             "call becomes a no-op and the game never interrupts the player - but the four " +
             "interstitial_* events the Lion spec marks required then never fire either.")]
    public bool enableInterstitials;

    [Tooltip("Banners. Off by default and nothing in this mode shows one anyway - LionAds only " +
             "preloads it, it does not display it (disableBannerShowImmediate).")]
    public bool enableBanners;

    // Rewarded has no switch on purpose: the player asks for it, and turning it off would silently
    // break every ad-gated feature.

    // On, every ad-gated button pays without an ad. Testing only - off when shipping.
    public bool rewardWhenAdUnavailable;

    // A provider that never calls back would leave a caller paused for ever. 0 disables the guard.
    public float rewardCallbackTimeout = 180f;

    [Tooltip("How long, in real seconds, to wait after a rewarded ad closes for a reward callback " +
             "that has not arrived yet. MAX can fire OnAdHidden before OnAdReceivedReward, and " +
             "resolving on the close alone would report a refusal for an ad that did pay.")]
    public float rewardGrace = 0.75f;

    /// <summary>
    /// Filled in by the game so every ad event carries the mission it happened in - the spec's
    /// <c>mission_data</c> group on the monetisation tab. Left null, ads still show and their
    /// events still fire, just without the mission on them. A hook rather than a reference so this
    /// service knows nothing about the mode it is serving.
    /// </summary>
    public static System.Func<Dictionary<string, object>> AdContextProvider;

    /// <summary>
    /// Called once per rewarded ad the player actually watched to the reward. The game counts
    /// them for the spec's <c>monetization_data.rv_watched</c>; left null, nothing is counted.
    /// </summary>
    public static System.Action RewardWatched;

    /// <summary>
    /// Pays a rewarded ad that was shown with no onEarned callback (<see cref="ShowRewardedAd()"/>,
    /// e.g. bound from a UnityEvent). Left null, such an ad pays nothing.
    /// </summary>
    public static System.Action DefaultReward;

    private IAdsFallback fallback;

    // One request at a time, or a second caller steals the first one's callback.
    private System.Action onRewarded;
    private System.Action onRewardFailed;
    private Coroutine watchdog;

    // The Lion rewarded flow. `_earned` is set by the reward callback, `_resolved` is what stops a
    // close and a late reward both finishing the same request.
    private bool _lionEarned;
    private bool _lionResolved;
    private bool _lionClosed;
    // MAX can invoke onClosed from inside TryShowRewarded (no fill, already showing). The flag says
    // that has happened so the show call resolves it itself instead of waiting on a grace period
    // that has nothing to wait for.
    private bool _lionInsideShowCall;
    private Coroutine _lionGrace;

    public bool RewardedAdInFlight => onRewarded != null || onRewardFailed != null;

    /// <summary>True when a rewarded ad is loaded and could be shown right now.</summary>
    public bool RewardedReady
    {
        get
        {
#if HAS_LION_APPLOVIN_SDK
            if (usingLionAds) return enableAds && LionAds.IsRewardedReady;
#endif
            return enableAds;
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

#if UNITY_WEBGL
        // MAX has no WebGL implementation: initialising throws on load and on every Show. Disabling
        // the fallback here (in Awake, before its Start) keeps a web test build clean, and LionAds
        // answers false to everything with enableAds off.
        enableAds = false;

        Behaviour fallbackBehaviour = GetComponent<IAdsFallback>() as Behaviour;
        if (fallbackBehaviour) fallbackBehaviour.enabled = false;
#endif
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        fallback = GetComponent<IAdsFallback>();
        // A missing component can come back as Unity's fake null, which C# does not see as null.
        if ((fallback as Object) == null) fallback = null;

#if HAS_LION_APPLOVIN_SDK
        // LionAds only attaches the custom data it was last handed, and it is handed one by
        // TryShow* - but reward_video_load and interstitial_load fire off the *preload* that
        // runs at SDK init, long before any TryShow. With nothing set those two events go out
        // without the mission_data group the spec marks required, and the QA tool fails them.
        // Seeding it here is what gives the preload a mission to name; every TryShow after this
        // overwrites it with the live one.
        LionAdsAnalytics.SetCustomAdditionalData(AdContext());
#endif
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.B)) ShowBannerAd();
        if (Input.GetKeyDown(KeyCode.I)) ShowInterstitialAd();
        if (Input.GetKeyDown(KeyCode.E)) ShowRewardedAd();
    }
#endif

    // ───────────────────────────── Banner ─────────────────────────────

    public void ShowBannerAd()
    {
        if (!enableAds || !enableBanners) return;

#if HAS_LION_APPLOVIN_SDK
        if (usingLionAds)
        {
            LionAds.ShowBanner();
            return;
        }
#endif

        if (usingUnityAds && fallback != null) fallback.ShowBannerAd();
    }

    public void HideBannerAd()
    {
#if HAS_LION_APPLOVIN_SDK
        if (usingLionAds) LionAds.HideBanner();
#endif
    }

    // ───────────────────────────── Interstitial ─────────────────────────────

    /// <summary>
    /// Parameterless for UnityEvent bindings (a persistent listener binds by name <i>and</i>
    /// signature). Reports an unnamed placement.
    /// </summary>
    public void ShowInterstitialAd()
    {
        ShowInterstitialAd("unknown");
    }

    /// <param name="placement">
    /// Where in the game the ad was shown - it lands in the <c>placement</c> column of every
    /// <c>interstitial_*</c> event, so it is what the dashboard groups by.
    /// </param>
    public void ShowInterstitialAd(string placement)
    {
        if (!enableAds) return;

        // Refused here rather than at the four call sites, so "no interstitials" is one switch
        // instead of four edits - and so turning them back on needs no code change at all.
        if (!enableInterstitials) return;

#if HAS_LION_APPLOVIN_SDK
        if (usingLionAds)
        {
            // The whole interstitial event chain - try_show, load, end, revenue_paid - is fired by
            // LionAds off this one call, with the mission context attached to all of it.
            LionAds.TryShowInterstitial(placement, null, AdContext());
            return;
        }
#endif

        if (usingUnityAds && fallback != null) fallback.ShowInterstitialAd();
    }

    // ───────────────────────────── Rewarded ─────────────────────────────

    // For UnityEvent bindings: pays through DefaultReward.
    public void ShowRewardedAd()
    {
        ShowRewardedAd(null, null, "unknown");
    }

    public void ShowRewardedAd(System.Action onEarned, System.Action onRefused)
    {
        ShowRewardedAd(onEarned, onRefused, "unknown");
    }

    /// <summary>
    /// Exactly one callback runs, and not before the SDK is done - never pay on the tap. A caller
    /// that paused the game to show the ad has to unpause in onRefused too, or the run is stuck.
    /// </summary>
    /// <param name="placement">
    /// The RV location, e.g. <c>RV_Revive</c>. It lands in the <c>placement</c> column of every
    /// <c>reward_video_*</c> event.
    /// </param>
    public void ShowRewardedAd(System.Action onEarned, System.Action onRefused, string placement)
    {
        if (RewardedAdInFlight)
        {
            if (onRefused != null) onRefused();
            return;
        }

        onRewarded = onEarned;
        onRewardFailed = onRefused;

#if HAS_LION_APPLOVIN_SDK
        if (usingLionAds)
        {
            ShowLionRewarded(placement);
            return;
        }
#endif

        bool showing = false;
        if (enableAds)
        {
            if (usingUnityAds && fallback != null) showing = fallback.ShowRewardedAd();
        }

        if (showing)
        {
            // Real time, because the caller is very likely sitting on Time.timeScale = 0.
            if (rewardCallbackTimeout > 0f) watchdog = StartCoroutine(WatchForCallback());
            return;
        }

        if (rewardWhenAdUnavailable)
        {
            WarnUnavailableReward();
            NotifyRewardEarned();
            return;
        }

        NotifyRewardFailed();
    }

#if HAS_LION_APPLOVIN_SDK
    /// <remarks>
    /// Two things about LionAds shape this. <b>It answers a refusal through <c>onClosed</c>, not
    /// through its return value</b> - a no-fill invokes the callback and <i>then</i> returns false,
    /// sometimes before the call has even returned - so the state is armed before the call and
    /// `_lionInsideShowCall` catches the synchronous case. And <b><c>onClosed</c> can arrive before
    /// <c>onRewarded</c></b>: MAX fires OnAdHidden and OnAdReceivedReward in either order, which
    /// LionAds' own displayer guards against too. Resolving on the close alone would therefore
    /// report a refusal for an ad the player did watch, so the close starts a short real-time
    /// grace and the reward, if it is coming, lands inside it.
    /// </remarks>
    private void ShowLionRewarded(string placement)
    {
        _lionEarned = false;
        _lionResolved = false;
        _lionClosed = false;

        if (!enableAds)
        {
            FinishLionReward(false);
            return;
        }

        _lionInsideShowCall = true;
        bool shown = LionAds.TryShowRewarded(placement, OnLionRewardEarned, OnLionAdClosed,
                                             null, AdContext());
        _lionInsideShowCall = false;

        // Nothing to wait for: either it never started, or the refusal already came back inside
        // the call. Resolving now rather than after the grace matters - the run is paused behind
        // the panel that asked, and a caller has to be able to put itself back at once.
        if (!shown || _lionClosed)
        {
            FinishLionReward(shown);
            return;
        }

        if (rewardCallbackTimeout > 0f) watchdog = StartCoroutine(WatchForCallback());
    }

    private void OnLionRewardEarned()
    {
        _lionEarned = true;
    }

    private void OnLionAdClosed()
    {
        _lionClosed = true;

        // Handled by ShowLionRewarded once the call it came from returns.
        if (_lionInsideShowCall) return;
        if (_lionResolved) return;

        if (_lionGrace != null) StopCoroutine(_lionGrace);
        _lionGrace = StartCoroutine(GraceThenFinish());
    }

    private System.Collections.IEnumerator GraceThenFinish()
    {
        float waited = 0f;
        // Ends the moment the reward lands, so an ad that reported in the usual order costs
        // nothing; the full wait only happens when the player skipped.
        while (waited < rewardGrace && !_lionEarned)
        {
            waited += Time.unscaledDeltaTime;
            yield return null;
        }

        _lionGrace = null;
        FinishLionReward(true);
    }

    /// <param name="wasShown">
    /// False means no ad was ever put on screen - the only case
    /// <see cref="rewardWhenAdUnavailable"/> may pay for. A player who watched nothing and skipped
    /// is a refusal whatever that switch says.
    /// </param>
    private void FinishLionReward(bool wasShown)
    {
        if (_lionResolved) return;
        _lionResolved = true;

        if (_lionGrace != null)
        {
            StopCoroutine(_lionGrace);
            _lionGrace = null;
        }

        if (_lionEarned)
        {
            NotifyRewardEarned();
            return;
        }

        if (!wasShown)
        {
            // Every reason an ad does not appear looks the same from the game's side, so it is named
            // here. The usual one: MAX_Settings.EnableInitialization off, so LionAds never initialises.
            Debug.LogWarning("[Ads] No rewarded ad was shown. enableAds=" + enableAds +
                             " lionInitialised=" + LionAds.IsInitialized +
                             " rewardedReady=" + LionAds.IsRewardedReady +
                             " - if lionInitialised is false, check Lion Studios > Settings: MAX " +
                             "Enable Initialization and Ads Enable Lion Ads must both be on.", this);

            if (rewardWhenAdUnavailable)
            {
                WarnUnavailableReward();
                NotifyRewardEarned();
                return;
            }
        }

        NotifyRewardFailed();
    }
#endif

    private void WarnUnavailableReward()
    {
        Debug.LogWarning("[Ads] No rewarded ad could be shown, but rewardWhenAdUnavailable is " +
                         "on, so the reward is being granted anyway. Turn it off before shipping.", this);
    }

    private Dictionary<string, object> AdContext()
    {
        return AdContextProvider != null ? AdContextProvider() : null;
    }

    private System.Collections.IEnumerator WatchForCallback()
    {
        yield return new WaitForSecondsRealtime(rewardCallbackTimeout);

        watchdog = null;
        Debug.LogWarning("[Ads] The rewarded ad never reported back within " + rewardCallbackTimeout +
                         "s - treating it as refused so the caller is not left waiting.", this);
        NotifyRewardFailed();
    }

    private void ClearRequest()
    {
        onRewarded = null;
        onRewardFailed = null;

        if (watchdog != null) StopCoroutine(watchdog);
        watchdog = null;
    }

    public void NotifyRewardEarned()
    {
        System.Action callback = onRewarded;
        bool hadRequest = RewardedAdInFlight;
        ClearRequest();

        // The single funnel every earned reward passes through, whichever provider paid it.
        if (hadRequest && RewardWatched != null) RewardWatched();

        if (callback != null) { callback(); return; }

        // hadRequest, so a provider callback arriving with nothing in flight cannot pay again.
        if (hadRequest) GiveReward();
    }

    public void NotifyRewardFailed()
    {
        System.Action callback = onRewardFailed;
        ClearRequest();

        if (callback != null) callback();
    }

    public void GiveReward()
    {
        if (DefaultReward != null) DefaultReward();
    }
}
