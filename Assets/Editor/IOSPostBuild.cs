#if UNITY_EDITOR && UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

/// <summary>
/// iOSのビルドの後に、Xcodeのプロジェクトへ、追跡許可(ATT)に必要な設定を自動で入れる。
///   ・Info.plist に NSUserTrackingUsageDescription(許可ダイアログに出る説明文)
///   ・AppTrackingTransparency.framework の追加
/// 場所: Assets/Editor フォルダ。
/// </summary>
public static class IOSPostBuild
{
    // 許可ダイアログに出る説明文。日本語と英語を並べておく
    private const string TrackingDescription =
        "広告を、あなたに合ったものにするために使います。 / This is used to deliver ads that are more relevant to you.";

    [PostProcessBuild(100)]
    public static void OnPostProcessBuild(BuildTarget target, string path)
    {
        if (target != BuildTarget.iOS) return;

        // Info.plist
        string plistPath = Path.Combine(path, "Info.plist");
        var plist = new PlistDocument();
        plist.ReadFromFile(plistPath);
        plist.root.SetString("NSUserTrackingUsageDescription", TrackingDescription);
        plist.WriteToFile(plistPath);

        // フレームワーク
        string projPath = PBXProject.GetPBXProjectPath(path);
        var proj = new PBXProject();
        proj.ReadFromFile(projPath);
        string frameworkTarget = proj.GetUnityFrameworkTargetGuid();
        proj.AddFrameworkToProject(frameworkTarget, "AppTrackingTransparency.framework", true); // true = 弱いリンク
        proj.WriteToFile(projPath);
    }
}
#endif
