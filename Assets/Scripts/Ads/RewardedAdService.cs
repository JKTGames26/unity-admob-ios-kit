using System;
using UnityEngine;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;

/// <summary>
/// リワード広告(最後まで見ると、特典がもらえる広告)の窓口。Google AdMob を使う。
/// ゲームの起動時に、自動で1つだけ作られて、シーンをまたいで残る(シーンに置く必要はない)。
///
/// 使い方:
///   RewardedAdService.Instance.Show(onRewarded: () => ライフを回復, onFailed: msg => メッセージを出す);
///   RewardedAdService.Instance.IsReady で、いま見せられるかを確かめられる。
///
/// ・広告は、起動時に先読みして、見終わったら、次の広告を、また先読みする。
/// ・特典は、「広告を最後まで見た」知らせが届いた時だけ。途中で閉じたら、もらえない。
/// ・下の UseTestAds が true の間は、Googleが用意した「テスト用の広告」を使う(本番の広告は出ない)。
///   リリース前に、自分のAdMobの広告ユニットIDを入れて、false にする。
/// </summary>
public class RewardedAdService : MonoBehaviour
{
    // ---------- 設定 ----------

    /// <summary>画面に出す文を、多言語化したい時は、ここに翻訳の関数を入れる。初期値は、文をそのまま返す。</summary>
    public static Func<string, string> Translate = s => s;

    /// <summary>true: テスト広告。false: 本番の広告ユニットID。BuildConfig で決まる(本番ビルドのときだけ false)。</summary>
    public static bool UseTestAds { get { return BuildConfig.UseTestAds; } }

    // 本番の広告ユニットID(AdMobの管理画面で作った、リワード広告のID)。リリース前に入れる
    private const string ProdAdUnitIdIos = "ca-app-pub-XXXXXXXXXXXXXXXX/XXXXXXXXXX";
    private const string ProdAdUnitIdAndroid = "ca-app-pub-XXXXXXXXXXXXXXXX/XXXXXXXXXX";

    // Googleが用意した、テスト用のリワード広告ユニットID
    private const string TestAdUnitIdIos = "ca-app-pub-3940256099942544/1712485313";
    private const string TestAdUnitIdAndroid = "ca-app-pub-3940256099942544/5224354917";

    private const float RetryDelaySeconds = 15f;     // 読み込みに失敗した時、次に試すまでの時間
    private const float ExpireSeconds = 3300f;       // 広告は約1時間で期限切れになるので、少し早めに読み直す

    // ---------- 状態 ----------

    private static RewardedAdService instance;

    /// <summary>窓口。ゲームの起動時に、自動で作られる。</summary>
    public static RewardedAdService Instance
    {
        get
        {
            if (instance == null) Create();
            return instance;
        }
    }

    private RewardedAd ad;
    private bool initialized;
    private bool loading;
    private bool showing;
    private float loadedAt;
    private float nextRetryTime;

    private Action pendingRewarded;
    private Action<string> pendingFailed;
    private bool rewardEarned;

    /// <summary>いま、広告を見せられるか。</summary>
    public bool IsReady => initialized && ad != null && !showing && Time.realtimeSinceStartup - loadedAt < ExpireSeconds && ad.CanShowAd();

    /// <summary>広告を表示している最中か。</summary>
    public bool IsShowing => showing;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create()
    {
        if (instance != null) return;
        GameObject go = new GameObject("RewardedAdService");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<RewardedAdService>();
    }

    private static string AdUnitId
    {
        get
        {
#if UNITY_IOS
            return UseTestAds ? TestAdUnitIdIos : ProdAdUnitIdIos;
#else
            return UseTestAds ? TestAdUnitIdAndroid : ProdAdUnitIdAndroid;
#endif
        }
    }

    void Start()
    {
        // 広告SDKの初期化は、ゲーム全体で1回(AdsBootstrap)。終わったら、広告を先読みする
        AdsBootstrap.WhenReady(() =>
        {
            initialized = true;
            LoadAd();
        });
    }

    void Update()
    {
        if (!initialized || loading || showing) return;

        bool expired = ad != null && Time.realtimeSinceStartup - loadedAt >= ExpireSeconds;
        if (expired) DestroyAd();

        if (ad == null && Time.realtimeSinceStartup >= nextRetryTime) LoadAd();
    }

    void OnDestroy()
    {
        DestroyAd();
        if (instance == this) instance = null;
    }

    // ---------- 読み込み ----------

    private void LoadAd()
    {
        if (!initialized || loading || showing || ad != null) return;
        loading = true;

        RewardedAd.Load(AdUnitId, new AdRequest(), (RewardedAd loaded, LoadAdError error) =>
        {
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                loading = false;
                if (error != null || loaded == null)
                {
                    Debug.LogWarning("[RewardedAd] 広告の読み込みに失敗: " + (error != null ? error.GetMessage() : "null"));
                    nextRetryTime = Time.realtimeSinceStartup + RetryDelaySeconds;
                    return;
                }

                ad = loaded;
                loadedAt = Time.realtimeSinceStartup;
                RegisterHandlers(ad);
                Debug.Log("[RewardedAd] 広告を読み込みました");
            });
        });
    }

    private void DestroyAd()
    {
        if (ad == null) return;
        try { ad.Destroy(); } catch { }
        ad = null;
    }

    private void RegisterHandlers(RewardedAd target)
    {
        target.OnAdFullScreenContentClosed += () =>
            MobileAdsEventExecutor.ExecuteInUpdate(() => OnAdClosed());

        target.OnAdFullScreenContentFailed += (AdError error) =>
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                Debug.LogWarning("[RewardedAd] 広告の表示に失敗: " + (error != null ? error.GetMessage() : "null"));
                Finish(false, Translate("広告を表示できませんでした。しばらくしてから、もう一度お試しください。"));
            });
    }

    // ---------- 表示 ----------

    /// <summary>
    /// 広告を表示する。最後まで見たら onRewarded、見せられない・失敗した時は onFailed(画面に出せる文)。
    /// 途中で閉じた時は、どちらも呼ばれない(onClosedEarly があれば、それが呼ばれる)。
    /// </summary>
    public void Show(Action onRewarded, Action<string> onFailed, Action onClosedEarly = null)
    {
        if (showing)
        {
            onFailed?.Invoke(Translate("広告を表示しています。"));
            return;
        }
        if (!IsReady)
        {
            if (!loading && ad == null) { nextRetryTime = 0f; LoadAd(); }
            onFailed?.Invoke(Translate("広告を準備しています。少し待ってから、もう一度お試しください。"));
            return;
        }

        showing = true;
        rewardEarned = false;
        pendingRewarded = onRewarded;
        pendingFailed = onFailed;
        closedEarly = onClosedEarly;

        ad.Show((Reward reward) =>
        {
            // 最後まで見た(特典を受け取れる)知らせ
            MobileAdsEventExecutor.ExecuteInUpdate(() => rewardEarned = true);
        });
    }

    private Action closedEarly;

    private void OnAdClosed()
    {
        Finish(rewardEarned, null);
    }

    /// <summary>広告の表示が終わった。特典の有無で、呼び先を決めて、次の広告を先読みする。</summary>
    private void Finish(bool rewarded, string errorMessage)
    {
        if (!showing) return;

        Action onRewarded = pendingRewarded;
        Action<string> onFailed = pendingFailed;
        Action onEarly = closedEarly;
        pendingRewarded = null;
        pendingFailed = null;
        closedEarly = null;
        showing = false;
        rewardEarned = false;

        // 広告は1回きりなので、片付けて、次を先読みする
        DestroyAd();
        nextRetryTime = 0f;
        LoadAd();

        if (rewarded) onRewarded?.Invoke();
        else if (errorMessage != null) onFailed?.Invoke(errorMessage);
        else onEarly?.Invoke();
    }
}
