using System;
using System.Collections.Generic;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;

/// <summary>
/// 広告SDK(AdMob)の初期化を、ゲーム全体で1回だけ行う窓口。リワード広告もバナー広告も、これを通して使う。
/// WhenReady に渡した処理は、初期化が終わってから(すでに終わっていれば、すぐ)、Unityの更新の中で呼ばれる。
/// </summary>
public static class AdsBootstrap
{
    public static bool Initialized { get; private set; }

    private static bool initializing;
    private static readonly List<Action> waiters = new List<Action>();

#if !UNITY_EDITOR
    /// <summary>
    /// ゲームを起動した直後に、同意の手続き(iOSの追跡許可など)と、広告SDKの初期化を、始める。
    /// これが無いと、最初の広告が呼ばれる時(結果画面など)まで、追跡の確認が出ない。
    /// </summary>
    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void StartAtLaunch()
    {
        WhenReady(() => { });
    }
#endif

    public static void WhenReady(Action callback)
    {
        if (callback == null) return;
        if (Initialized)
        {
            callback();
            return;
        }

        waiters.Add(callback);
        if (initializing) return;
        initializing = true;

        // 先に、同意の手続き(UMP・iOSの追跡許可)。終わってから、広告SDKを初期化する
        ConsentFlow.Run(canRequestAds =>
        {
            if (!canRequestAds)
            {
                // 同意が得られていない場合は、広告を出さない(次に呼ばれた時に、もう一度確認する)
                initializing = false;
                return;
            }

            MobileAds.Initialize(status =>
            {
                // 広告のコールバックは、別のスレッドから来ることがあるので、Unityの更新の中で処理する
                MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    Initialized = true;
                    Action[] list = waiters.ToArray();
                    waiters.Clear();
                    foreach (Action a in list) a();
                });
            });
        });
    }
}
