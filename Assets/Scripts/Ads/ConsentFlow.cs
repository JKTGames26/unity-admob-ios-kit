// ATT(iOSの追跡許可) → UMP(Googleの同意フォーム)の順に手続きを行い、広告を出してよいかを返す。
// UMPの同意フォームは、AdMobの管理画面「プライバシーとメッセージ」で作る(作っていない間は、フォームは出ない)。
using System;
using System.Threading.Tasks;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

public static class ConsentFlow
{
    private static bool running;
    private static bool finished;
    private static bool formShowing; // 同意フォームを出している間は、タイムアウトさせない
    private static int runId;        // 前回のタイマーが、今回の手続きを止めないようにする

    /// onDone(true) なら、広告の初期化へ進んでよい。メインスレッドで呼ばれる。
    public static async void Run(Action<bool> onDone)
    {
        if (running) return;
        running = true;
        finished = false;
        formShowing = false;
        int myId = ++runId;

        // 1. ATT(iOSの追跡許可)。UMPの通信の成否には、関係させない
        try { await ATTBridge.RequestAsync(); }
        catch (Exception e) { Debug.LogWarning("[ATT] " + e.Message); }

        // 2. 保険: 同意情報の取得が10秒たっても終わらない時は、先へ進む
        Timeout(onDone, myId);

        var request = new ConsentRequestParameters { TagForUnderAgeOfConsent = false };

        ConsentInformation.Update(request, (FormError updateError) =>
        {
            // コールバックは別スレッドから来ることがあるので、Unityの更新の中で処理する
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                if (finished || myId != runId) return;
                if (updateError != null)
                {
                    Debug.LogWarning("[Consent] 同意情報の取得に失敗: " + updateError.Message);
                    Finish(onDone); // 失敗しても、前回までの同意の状態で判断する
                    return;
                }

                // ここから先は、ユーザーがフォームを読んでいる可能性があるので、タイムアウトさせない
                formShowing = true;

                // 必要な地域だけ、同意フォームが出る
                ConsentForm.LoadAndShowConsentFormIfRequired((FormError formError) =>
                {
                    MobileAdsEventExecutor.ExecuteInUpdate(() =>
                    {
                        if (myId != runId) return;
                        if (formError != null)
                            Debug.LogWarning("[Consent] 同意画面のエラー: " + formError.Message);
                        Finish(onDone);
                    });
                });
            });
        });
    }

    private static async void Timeout(Action<bool> onDone, int myId)
    {
        await Task.Delay(10000);
        if (finished || formShowing || myId != runId) return;
        Debug.LogWarning("[Consent] 10秒たっても返事がないため、先へ進みます");
        Finish(onDone);
    }

    private static void Finish(Action<bool> onDone)
    {
        if (finished) return;
        finished = true;
        running = false;
        formShowing = false;

        // 公式の案内: エラーがあっても、CanRequestAds() で判断する
        // (UMP SDK は、前回までの同意の状態を使う)
        bool can = ConsentInformation.CanRequestAds();
        if (onDone != null) onDone(can);
    }
}
