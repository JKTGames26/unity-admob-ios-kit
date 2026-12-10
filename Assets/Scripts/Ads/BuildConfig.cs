using UnityEngine;

/// <summary>
/// 「検証用(開発)」と「本番(リリース)」の切り替えを、1か所にまとめたもの。
///
/// 切り替え方: Player Settings > Other Settings > Scripting Define Symbols に
///   PRODUCTION  と書くと、本番ビルドになる(書かなければ、検証用)。
///   Unity 6 の Build Profiles では、プロファイルごとに、この設定を持てる。
///   (例: 「Android-Dev」には何も書かず、「Android-Prod」には PRODUCTION を書く)
///
/// 本番ビルドでも、次の場合は、安全のため、検証用の動きになる:
///   ・Unityエディターで動かしている時
///   ・Development Build にチェックを入れて作ったビルド
/// (これで、開発中に、うっかり本番の広告を表示してしまうのを防ぐ)
/// </summary>
public static class BuildConfig
{
    /// <summary>PRODUCTION が定義されているか(ビルドの設定上、本番か)。</summary>
#if PRODUCTION
    public const bool IsProductionBuild = true;
#else
    public const bool IsProductionBuild = false;
#endif

    /// <summary>実際に、本番として動いているか。</summary>
    public static bool IsProduction
    {
        get { return IsProductionBuild && !Application.isEditor && !Debug.isDebugBuild; }
    }

    /// <summary>テスト広告を使うか。本番以外は、必ずテスト広告。</summary>
    public static bool UseTestAds { get { return !IsProduction; } }
}
