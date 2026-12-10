using UnityEngine;
using GoogleMobileAds.Api;

/// <summary>
/// バナー広告(画面の端に出る、横長の小さな広告)の窓口。Google AdMob を使う。
///
///   BannerAdService.Show();   // 画面の上に出す(広告の準備ができたら表示される)
///   BannerAdService.Hide();   // 消す(片付ける)
///
/// ・バナーは、Unityの画面(UI)ではなく、その上に、端末の機能で重ねて表示される。
///   そのため、UIの前後関係(Canvasの順番)では、並び替えられない。
/// ・テスト広告かどうかは、BuildConfig.UseTestAds と同じ(開発中は、テスト広告)。
/// </summary>
public static class BannerAdService
{
    // 本番の広告ユニットID(AdMobの管理画面で作った、バナー広告のID)。リリース前に入れる
    private const string ProdAdUnitIdIos = "ca-app-pub-XXXXXXXXXXXXXXXX/XXXXXXXXXX";
    private const string ProdAdUnitIdAndroid = "ca-app-pub-XXXXXXXXXXXXXXXX/XXXXXXXXXX";

    // Googleが用意した、テスト用のバナー広告ユニットID(固定サイズ 320x50)
    private const string TestAdUnitIdIos = "ca-app-pub-3940256099942544/2934735716";
    private const string TestAdUnitIdAndroid = "ca-app-pub-3940256099942544/6300978111";

    private static BannerView banner;
    private static bool wanted; // いま、出していたい状態か(初期化の途中で、Hideが呼ばれた時のため)

    private static string AdUnitId
    {
        get
        {
#if UNITY_IOS
            return BuildConfig.UseTestAds ? TestAdUnitIdIos : ProdAdUnitIdIos;
#else
            return BuildConfig.UseTestAds ? TestAdUnitIdAndroid : ProdAdUnitIdAndroid;
#endif
        }
    }

    /// <summary>バナー広告を、画面の上に出す。すでに出ている時は、何もしない。</summary>
    public static void Show()
    {
        wanted = true;
        AdsBootstrap.WhenReady(() =>
        {
            if (!wanted || banner != null) return;

            banner = new BannerView(AdUnitId, AdSize.Banner, AdPosition.Top);
            banner.OnBannerAdLoadFailed += (LoadAdError error) =>
                Debug.LogWarning("[BannerAd] バナーの読み込みに失敗: " + (error != null ? error.GetMessage() : "null"));
            banner.LoadAd(new AdRequest());
        });
    }

    /// <summary>バナー広告を消す。</summary>
    public static void Hide()
    {
        wanted = false;
        if (banner == null) return;
        try { banner.Destroy(); } catch { }
        banner = null;
    }
}
