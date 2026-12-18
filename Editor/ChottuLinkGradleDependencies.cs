#if UNITY_ANDROID
using System.IO;
using System.Text;
using UnityEditor.Android;
using UnityEngine;

/// <summary>
/// Adds the libraries that chottu_link_sdk.aar needs at runtime to the generated
/// unityLibrary Gradle project.
///
/// This lives inside the SDK folder so it works for both install methods: a
/// .unitypackage import and a UPM (git URL) install. A UPM install never brings
/// Assets/Plugins/Android/mainTemplate.gradle, which is where these used to be declared.
/// Declaring the same dependency twice (here and in a custom mainTemplate.gradle) is
/// harmless: Gradle resolves each library once.
/// </summary>
public class ChottuLinkGradleDependencies : IPostGenerateGradleAndroidProject
{
    private const string Marker = "// ChottuLink SDK dependencies";

    // Keep in sync with the libraries chottu_link_sdk.aar was built against.
    private static readonly string[] Dependencies =
    {
        "com.google.code.gson:gson:2.12.1",
        "com.squareup.okhttp3:okhttp:4.12.0",
        "com.android.installreferrer:installreferrer:2.2",
    };

    // C# looks this class up by name, so R8 can't see that it is used and would strip it.
    private const string ProguardRule = "-keep class com.lib.chottu_link.** { *; }";

    public int callbackOrder => 0;

    public void OnPostGenerateGradleAndroidProject(string path)
    {
        // Must run before the early return below, which only concerns the dependencies.
        AddProguardRule(path);

        // "path" is the unityLibrary module, which is where Unity places the SDK's .aar.
        string gradleFile = Path.Combine(path, "build.gradle");
        if (!File.Exists(gradleFile))
        {
            Debug.LogError($"ChottuLinkGradleDependencies: {gradleFile} not found. Add these dependencies to your Gradle build manually: {string.Join(", ", Dependencies)}");
            return;
        }

        string contents = File.ReadAllText(gradleFile);
        if (contents.Contains(Marker))
            return;

        var block = new StringBuilder();
        block.AppendLine();
        block.AppendLine(Marker);
        block.AppendLine("dependencies {");
        foreach (string dependency in Dependencies)
            block.AppendLine($"    implementation '{dependency}'");
        block.AppendLine("}");

        File.WriteAllText(gradleFile, contents.TrimEnd() + "\n" + block);
        Debug.Log("ChottuLinkGradleDependencies: Added ChottuLink SDK dependencies to " + gradleFile);
    }

    private static void AddProguardRule(string path)
    {
        // unityLibrary passes this file on to the app through consumerProguardFiles.
        string proguardFile = Path.Combine(path, "proguard-unity.txt");
        if (!File.Exists(proguardFile))
        {
            Debug.LogWarning($"ChottuLinkGradleDependencies: {proguardFile} not found. If you use Minify, add this rule yourself: {ProguardRule}");
            return;
        }

        if (File.ReadAllText(proguardFile).Contains(ProguardRule))
            return;

        File.AppendAllText(proguardFile, "\n# ChottuLink SDK: bridge class called from C#\n" + ProguardRule + "\n");
    }
}
#endif
