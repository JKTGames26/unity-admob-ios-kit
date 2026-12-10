using System.Runtime.InteropServices;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// iOSの、広告の追跡許可(ATT)。許可のダイアログを出して、答えが出るまで待つ。
/// iOS以外(AndroidやUnityエディター)では、何もせず、すぐ終わる。
/// </summary>
public static class ATTBridge
{
#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern int _ATT_GetStatus();
    [DllImport("__Internal")] private static extern void _ATT_Request();
#endif

    /// <summary>0=未確認 1=制限 2=拒否 3=許可。iOS以外は 3 を返す。</summary>
    public static int GetStatus()
    {
#if UNITY_IOS && !UNITY_EDITOR
        return _ATT_GetStatus();
#else
        return 3;
#endif
    }

    /// <summary>まだ答えが出ていなければ、ダイアログを出して、答えが出るまで待つ(最大60秒)。</summary>
    public static async Task RequestAsync()
    {
#if UNITY_IOS && !UNITY_EDITOR
        int current = _ATT_GetStatus();
        Debug.Log("[ATT] 今の状態: " + current + " (0=未確認 1=制限 2=拒否 3=許可)");
        if (current != 0)
        {
            // すでに答えが出ている(または、端末の設定で、許可の確認が出ない状態)
            return;
        }

        // 起動の直後に呼ぶと、ダイアログが出ないことがあるので、少し待つ
        await Task.Delay(1000);

        _ATT_Request();
        float start = Time.realtimeSinceStartup;
        // ダイアログに答えるまで、少しずつ待つ
        while (_ATT_GetStatus() == 0 && Time.realtimeSinceStartup - start < 60f)
        {
            await Task.Delay(200);
        }
        Debug.Log("[ATT] 許可の状態: " + _ATT_GetStatus());
#else
        await Task.CompletedTask;
#endif
    }
}
