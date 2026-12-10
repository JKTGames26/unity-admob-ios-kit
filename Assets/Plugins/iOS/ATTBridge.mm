// iOSの「App Tracking Transparency」(広告の追跡許可)を呼ぶための、小さな橋渡し。
// Assets/Plugins/iOS フォルダに置く。Unityが自動でiOSのビルドに含める。
#import <Foundation/Foundation.h>
#import <AppTrackingTransparency/AppTrackingTransparency.h>

extern "C" {

    // 今の許可の状態。0=未確認 1=制限されている 2=拒否 3=許可。iOS14未満は、確認が不要なので3を返す。
    int _ATT_GetStatus()
    {
        if (@available(iOS 14, *))
        {
            return (int)[ATTrackingManager trackingAuthorizationStatus];
        }
        return 3;
    }

    // 許可のダイアログを出す(すでに答えが出ていれば、何も起きない)。結果は、_ATT_GetStatus で見る。
    void _ATT_Request()
    {
        if (@available(iOS 14, *))
        {
            dispatch_async(dispatch_get_main_queue(), ^{
                [ATTrackingManager requestTrackingAuthorizationWithCompletionHandler:^(ATTrackingManagerAuthorizationStatus status) {
                }];
            });
        }
    }
}
