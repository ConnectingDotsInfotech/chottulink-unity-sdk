#if UNITY_IOS
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;
using System.IO;
using UnityEditor.iOS.Xcode.Extensions;
using UnityEngine;

public class ChottuLinkPostProcessBuild
{
    // GUID of Plugins/iOS/ChottuLinkSDK.xcframework (from its .meta file). Looking the
    // framework up by GUID finds it wherever the SDK is installed: under Assets/ when
    // imported from a .unitypackage, or in the package cache when added as a UPM package.
    private const string XCFrameworkGuid = "98435934aa68d4ebda58516439dda17f";

    // Folder name used for the SDK in a .unitypackage install (Assets/ChottuLink).
    private const string LegacyFolderName = "ChottuLink";

    [PostProcessBuild]
    public static void OnPostprocessBuild(BuildTarget buildTarget, string pathToBuiltProject)
    {
        if (buildTarget != BuildTarget.iOS)
            return;

        string projPath = PBXProject.GetPBXProjectPath(pathToBuiltProject);
        PBXProject proj = new PBXProject();
        proj.ReadFromFile(projPath);

#if UNITY_2019_3_OR_NEWER
        string unityFrameworkTarget = proj.GetUnityFrameworkTargetGuid();
#else
        string unityFrameworkTarget = proj.TargetGuidByName(PBXProject.GetUnityTargetName());
#endif
        string mainTargetGuid = proj.GetUnityMainTargetGuid();

        // ------------------------------------------------------------------
        // Remove any pre-existing references to ChottuLinkSDK.xcframework.
        // Unity 6+ auto-adds & embeds xcframeworks found under Plugins/iOS, which
        // collides with the manual embed below ("Multiple commands produce ...").
        // Stripping them first makes this script the single source of truth on
        // every Unity version (older Unity simply has nothing to remove).
        // ------------------------------------------------------------------
        RemoveExistingXCFrameworkReferences(proj, mainTargetGuid, unityFrameworkTarget);

        // ------------------------------------------------------------------
        // Ensure the xcframework (and its slices) exist inside the Xcode build
        // ------------------------------------------------------------------
        string srcXCFramework = FindXCFrameworkSourcePath();
        if (!Directory.Exists(srcXCFramework))
        {
            throw new BuildFailedException(
                $"ChottuLinkPostProcessBuild: ChottuLinkSDK.xcframework not found at {srcXCFramework}. Reinstall the ChottuLink SDK.");
        }
        string dstXCFramework = Path.Combine(pathToBuiltProject, "Frameworks/ChottuLinkSDK.xcframework");
        if (Directory.Exists(dstXCFramework))
        {
            FileUtil.DeleteFileOrDirectory(dstXCFramework);
        }
        FileUtil.CopyFileOrDirectory(srcXCFramework, dstXCFramework);
        Debug.Log($"ChottuLinkPostProcessBuild: Copied xcframework to build -> {dstXCFramework}");

        // ------------------------------------------------------------------

        // Link/embed the xcframework root so Xcode picks the correct slice (device vs simulator).
        // Pointing only at ios-arm64/ChottuLinkSDK.framework breaks simulator builds and can fail at launch.
        string frameworkFolder = "Frameworks/ChottuLinkSDK.xcframework";

        // Add to project only once
        string fileGuid = proj.AddFile(frameworkFolder, frameworkFolder, PBXSourceTree.Source);

        // Link with UnityFramework target
        proj.AddFileToBuild(unityFrameworkTarget, fileGuid);
        proj.AddBuildProperty(unityFrameworkTarget, "FRAMEWORK_SEARCH_PATHS", "$(PROJECT_DIR)/Frameworks");
        proj.AddBuildProperty(unityFrameworkTarget, "LD_RUNPATH_SEARCH_PATHS", "@executable_path/Frameworks @loader_path/Frameworks");
        proj.AddBuildProperty(unityFrameworkTarget, "OTHER_LDFLAGS", "-ObjC");

        // Embed & sign in MAIN APP target – this puts the framework inside SampleProject.app/Frameworks so it’s available at runtime
        proj.AddFileToEmbedFrameworks(mainTargetGuid, fileGuid);
        proj.AddBuildProperty(mainTargetGuid, "FRAMEWORK_SEARCH_PATHS", "$(PROJECT_DIR)/Frameworks");
        proj.AddBuildProperty(mainTargetGuid, "LD_RUNPATH_SEARCH_PATHS", "@executable_path/Frameworks");
        proj.SetBuildProperty(mainTargetGuid, "ALWAYS_EMBED_SWIFT_STANDARD_LIBRARIES", "YES");
        proj.SetBuildProperty(mainTargetGuid, "ENABLE_BITCODE", "NO");

        // --- Clean up stale references ---
        string staleFile = "ChottuLinkAppController.mm";
        string staleFileGuid = null;
        foreach (string folder in GetPluginFolderNames())
        {
            staleFileGuid = proj.FindFileGuidByProjectPath("Libraries/" + folder + "/Plugins/iOS/" + staleFile);
            if (staleFileGuid != null)
                break;
        }
        if (staleFileGuid != null)
        {
            proj.RemoveFileFromBuild(mainTargetGuid, staleFileGuid);
            proj.RemoveFileFromBuild(unityFrameworkTarget, staleFileGuid);
            proj.RemoveFile(staleFileGuid);
            Debug.Log($"ChottuLinkPostProcessBuild: Removed stale reference to {staleFile}.");
        }

        // Write changes
        proj.WriteToFile(projPath);
    }

    /// <summary>
    /// Removes every existing PBX reference to ChottuLinkSDK.xcframework from both the
    /// main app and UnityFramework targets (link + embed). This dedupes:
    ///   - Unity 6+'s automatic add/embed of plugins under Assets/.../Plugins/iOS
    ///   - This script's own reference from a previous "Append" build
    /// so that the manual add/embed that follows is the only one.
    /// </summary>
    private static void RemoveExistingXCFrameworkReferences(PBXProject proj, string mainTargetGuid, string unityFrameworkTarget)
    {
        // Path variants Unity uses across versions when it auto-adds the plugin,
        // plus this script's own destination path. Unity mirrors the plugin's source
        // folder: "ChottuLink" for an Assets/ install, the package name for a UPM install.
        var candidatePaths = new List<string> { "Frameworks/ChottuLinkSDK.xcframework" };
        foreach (string folder in GetPluginFolderNames())
        {
            candidatePaths.Add($"Frameworks/{folder}/Plugins/iOS/ChottuLinkSDK.xcframework");
            candidatePaths.Add($"Libraries/{folder}/Plugins/iOS/ChottuLinkSDK.xcframework");
        }

        foreach (string path in candidatePaths)
        {
            string guid = proj.FindFileGuidByProjectPath(path);
            if (string.IsNullOrEmpty(guid))
                guid = proj.FindFileGuidByRealPath(path);

            if (string.IsNullOrEmpty(guid))
                continue;

            proj.RemoveFileFromBuild(mainTargetGuid, guid);
            proj.RemoveFileFromBuild(unityFrameworkTarget, guid);
            proj.RemoveFile(guid);
            Debug.Log($"ChottuLinkPostProcessBuild: Removed pre-existing xcframework reference at {path}.");
        }
    }

    /// <summary>
    /// Absolute path of the SDK's ChottuLinkSDK.xcframework, for both install methods.
    /// </summary>
    private static string FindXCFrameworkSourcePath()
    {
        string assetPath = AssetDatabase.GUIDToAssetPath(XCFrameworkGuid);
        if (!string.IsNullOrEmpty(assetPath))
        {
            // UPM install: assetPath is virtual ("Packages/<name>/..."), so map it
            // onto the folder the package really lives in.
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(assetPath);
            if (package != null && assetPath.StartsWith(package.assetPath + "/"))
            {
                string relative = assetPath.Substring(package.assetPath.Length + 1);
                return Path.Combine(package.resolvedPath, relative);
            }

            // .unitypackage install: a normal project-relative path under Assets/.
            return Path.GetFullPath(assetPath);
        }

        // Fallback to the original hard-coded .unitypackage location.
        return Path.Combine(Application.dataPath, LegacyFolderName + "/Plugins/iOS/ChottuLinkSDK.xcframework");
    }

    /// <summary>
    /// Folder names Unity may use for this SDK inside the generated Xcode project.
    /// </summary>
    private static List<string> GetPluginFolderNames()
    {
        var names = new List<string> { LegacyFolderName };
        var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(ChottuLinkPostProcessBuild).Assembly);
        if (package != null && !names.Contains(package.name))
            names.Add(package.name);
        return names;
    }
}
#endif
