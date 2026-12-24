using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

// Tiện ích Editor để cấu hình và build APK Android bằng IL2CPP.
public static class AndroidRelease
{
    [MenuItem("Vạn Giới/Build Android APK")]
    public static void Build(){
        if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.Android)
            throw new BuildFailedException("Switch platform to Android before building the APK.");
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait=false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
        PlayerSettings.allowedAutorotateToLandscapeLeft=true;
        PlayerSettings.allowedAutorotateToLandscapeRight=true;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"com.thanhvan.vangioi");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevel36;
        PlayerSettings.Android.bundleVersionCode=21;
        PlayerSettings.bundleVersion="2.1";
        PlayerSettings.Android.forceInternetPermission=true;
        EditorUserBuildSettings.buildAppBundle=false;
        EditorUserBuildSettings.exportAsGoogleAndroidProject=false;
        Directory.CreateDirectory("Builds/Android");
        var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            scenes=new[]{"Assets/Scenes/VanGioi.unity"},
            target=BuildTarget.Android,
            locationPathName="Builds/Android/VanGioi.apk",
            options=BuildOptions.CompressWithLz4
        });
        if(result.summary.result!=BuildResult.Succeeded)
            throw new BuildFailedException("Android build failed: "+result.summary.totalErrors);
        UnityEngine.Debug.Log("APK complete, bytes "+result.summary.totalSize);
    }
}
