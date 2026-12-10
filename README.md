# unity_admob_ios_kit

Unity + AdMob で、iOSゲームに広告を付けるときの実装例です。iOSゲーム「決闘 QuickDraw」で使っているコードを、公開用に整理しました。

- iOSの追跡許可(ATT)
- EU・英国向けの同意(UMP)
- リワード広告(先読み・期限切れ・失敗時の再試行つき)
- バナー広告
- 開発中に本番広告を出さないための、テスト広告の自動切り替え


> **注意**: このリポジトリは、動いているプロジェクトからコードを抜き出したものです。公開用に整えた版は、そのままの形では、動作確認をしていません。ご自身のプロジェクトで、必ず確認してください。

## ファイル構成

```
Assets/
├ Scripts/Ads/
│  ├ AdsBootstrap.cs        広告SDKの初期化の窓口(ATT → UMP → 初期化)
│  ├ ConsentFlow.cs         ATTとUMPの手続き
│  ├ ATTBridge.cs           ATT(C#側)
│  ├ RewardedAdService.cs   リワード広告
│  ├ BannerAdService.cs     バナー広告
│  └ BuildConfig.cs         テスト広告 / 本番広告の切り替え
├ Editor/
│  └ IOSPostBuild.cs        ビルド後に、Info.plistとフレームワークを設定
└ Plugins/iOS/
   └ ATTBridge.mm           ATT(iOSネイティブ側)
```

## 導入手順

1. **Google Mobile Ads Unity Plugin** を入れます([公式の手順](https://developers.google.com/admob/unity/quick-start))。
2. メニューの `Assets > Google Mobile Ads > Settings` で、**AdMobのアプリID**を入れます。
3. このリポジトリの `Assets` の中身を、自分のプロジェクトの `Assets` へコピーします。
4. `RewardedAdService.cs` と `BannerAdService.cs` の、`ProdAdUnitIdIos` / `ProdAdUnitIdAndroid` に、**自分の広告ユニットID**を入れます(初期値は `ca-app-pub-XXXXXXXXXXXXXXXX/XXXXXXXXXX` というダミーです)。
5. `IOSPostBuild.cs` の `TrackingDescription` を、自分のアプリの説明文に変えます。
6. AdMobの「プライバシーとメッセージ」で、同意メッセージを作ります(EU・英国などに配信する場合)。

## 使い方

```csharp
// リワード広告: 最後まで見たら、onRewarded が呼ばれる
RewardedAdService.Instance.Show(
    onRewarded: () => { /* ごほうびを渡す */ },
    onFailed:   msg => { /* msg を画面に出す */ },
    onClosedEarly: () => { /* 途中で閉じた時(任意) */ });

// 広告を見せられるか(ボタンの有効・無効に使えます)
bool ready = RewardedAdService.Instance.IsReady;

// バナー広告
BannerAdService.Show();   // 画面の上に出す
BannerAdService.Hide();   // 消す(画面を離れる時は、必ず呼ぶ)
```

画面に出す文を多言語化したい場合は、`RewardedAdService.Translate` に、翻訳の関数を入れます。

```csharp
RewardedAdService.Translate = text => MyLocalization.Get(text);
```

## テスト広告と本番広告

`BuildConfig.UseTestAds` で、自動的に切り替わります。

- `Scripting Define Symbols` に **`PRODUCTION`** を書いたビルドだけが、本番の広告になります。
- **Unityエディター**と、**Development Build** は、`PRODUCTION` があっても、必ずテスト広告です。

開発中に、本番の広告を、うっかり何度もタップするのを防ぐための仕組みです。

## 注意

- 初期化は、`AdsBootstrap.WhenReady(...)` を通してください。ATT・UMPの手続きが、終わってから動きます。
- 広告のコールバックは、別スレッドから呼ばれます。このコードは、`MobileAdsEventExecutor.ExecuteInUpdate` で、メインスレッドに戻しています。
- **同意の変更ボタン(プライバシーオプションの入口)は、含まれていません。** 同意が必要な地域に配信する場合は、`ConsentInformation.PrivacyOptionsRequirementStatus` と `ConsentForm.ShowPrivacyOptionsForm()` で、実装してください。
- `RequestConfiguration.TestDeviceIds` を設定する場合は、リリース前に外してください。
- iOSのビルドでは、Player Settings の **Target SDK** が、実機向け(Device SDK)になっているかを確認してください。

## ライセンス

MIT License
