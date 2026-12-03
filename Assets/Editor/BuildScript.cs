using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class BuildScript
{
    const string ScenePath = "Assets/Scenes/Main.unity";
    const string UrpPackagePath = "Packages/com.unity.render-pipelines.universal";
    const string AppId = "com.fallenstarstudios.ironfall";

    [MenuItem("IRONFALL/Prepare Project (run once, then open Assets/Scenes/Main and press Play)")]
    public static void PrepareForEditor()
    {
        PrepareAssets();
        ConfigureCommon();
        Debug.Log("IRONFALL: project prepared. Open Assets/Scenes/Main.unity and press Play.");
    }

    public static void BuildAndroid() { Build(BuildTarget.Android); }
    public static void BuildWindows() { Build(BuildTarget.StandaloneWindows64); }

    static void Build(BuildTarget target)
    {
        try
        {
            PrepareAssets();
            ConfigureCommon();

            bool android = target == BuildTarget.Android;
            var named = android ? NamedBuildTarget.Android : NamedBuildTarget.Standalone;
            ApplyIcon(named);

            string outDir = GetArg("-customBuildPath") ?? ("build/" + target);
            if (outDir.EndsWith(".apk", StringComparison.OrdinalIgnoreCase) || outDir.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                outDir = Path.GetDirectoryName(outDir);
            Directory.CreateDirectory(outDir);

            string outFile;
            if (android)
            {
                ConfigureAndroid();
                ApplySigning();
                outFile = Path.Combine(outDir, "game.apk");
            }
            else
            {
                ConfigureWindows();
                outFile = Path.Combine(outDir, "IRONFALL.exe");
            }

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outFile,
                target = target,
                targetGroup = android ? BuildTargetGroup.Android : BuildTargetGroup.Standalone,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                Debug.LogError("BUILD FAILED: " + report.summary.result + " (" + report.summary.totalErrors + " errors)");
                EditorApplication.Exit(1);
                return;
            }
            Debug.Log("BUILD OK: " + outFile);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }

    static string GetArg(string name)
    {
        var args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == name) return args[i + 1];
        return null;
    }

    static string ReadVersion()
    {
        try
        {
            string v = File.ReadAllText("version.txt").Trim();
            if (v.StartsWith("v")) v = v.Substring(1);
            Version.Parse(v);
            return v;
        }
        catch { return "0.1.0"; }
    }


    static void PrepareAssets()
    {
        Directory.CreateDirectory("Assets/Resources");
        Directory.CreateDirectory("Assets/Scenes");
        Directory.CreateDirectory("Assets/Settings");

        MakeMaterial("Assets/Resources/BaseLit.mat", "Universal Render Pipeline/Lit");

        var sky = MakeMaterial("Assets/Resources/Sky.mat", "Skybox/Procedural");
        sky.SetFloat("_SunSize", 0.04f);
        sky.SetFloat("_SunSizeConvergence", 5f);
        sky.SetFloat("_AtmosphereThickness", 1.0f);
        sky.SetFloat("_Exposure", 1.2f);
        sky.SetColor("_SkyTint", new Color(0.5f, 0.5f, 0.5f));
        sky.SetColor("_GroundColor", new Color(0.4f, 0.45f, 0.4f));
        EditorUtility.SetDirty(sky);

        CreateUrpAsset();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    static Material MakeMaterial(string path, string shaderName)
    {
        var sh = Shader.Find(shaderName);
        if (sh == null) throw new Exception("Shader not found: " + shaderName + " (is the URP package installed?)");
        AssetDatabase.DeleteAsset(path);
        var m = new Material(sh);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static void CreateUrpAsset()
    {
        const string rendererPath = "Assets/Settings/URP_Renderer.asset";
        const string assetPath = "Assets/Settings/URP.asset";
        AssetDatabase.DeleteAsset(rendererPath);
        AssetDatabase.DeleteAsset(assetPath);

        ScriptableRendererData rd = null;

        try
        {
            var asm = typeof(UniversalRenderPipelineAsset).Assembly;
            var rtType = asm.GetType("UnityEngine.Rendering.Universal.RendererType");
            var mi = typeof(UniversalRenderPipelineAsset).GetMethod("CreateRendererAsset",
                BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
            if (rtType != null && mi != null)
            {
                object[] args = { rendererPath, Enum.ToObject(rtType, 1), false, "Renderer" };
                rd = mi.Invoke(null, args) as ScriptableRendererData;
            }
        }
        catch (Exception e) { Debug.LogWarning("CreateRendererAsset reflection failed: " + e.Message); }

        if (rd == null)
        {
            Debug.LogWarning("Falling back to manual UniversalRendererData creation.");
            var data = ScriptableObject.CreateInstance<UniversalRendererData>();
            var ppd = AssetDatabase.LoadAssetAtPath<PostProcessData>(UrpPackagePath + "/Runtime/Data/PostProcessData.asset");
            if (ppd != null) data.postProcessData = ppd;
            AssetDatabase.CreateAsset(data, rendererPath);
            ReloadResources(data);
            rd = data;
        }
        EditorUtility.SetDirty(rd);

        var rp = UniversalRenderPipelineAsset.Create(rd);
        AssetDatabase.CreateAsset(rp, assetPath);

        var so = new SerializedObject(rp);
        SetFloat(so, "m_ShadowDistance", 45f);
        SetInt(so, "m_ShadowCascadeCount", 2);
        SetInt(so, "m_MSAA", 4);
        SetBool(so, "m_SupportsHDR", true);
        SetFloat(so, "m_RenderScale", 1f);
        SetInt(so, "m_MainLightShadowmapResolution", 2048);
        SetBool(so, "m_SoftShadowsSupported", true);
        SetInt(so, "m_AdditionalLightsRenderingMode", 1);
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(rp);
        AssetDatabase.SaveAssets();

        GraphicsSettings.defaultRenderPipeline = rp;
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = rp;
        }
        AssetDatabase.SaveAssets();
    }

    static void ReloadResources(object obj)
    {
        var t = Type.GetType("UnityEditor.Rendering.ResourceReloader, Unity.RenderPipelines.Core.Editor");
        MethodInfo m = t == null ? null : t.GetMethod("ReloadAllNullIn", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(object), typeof(string) }, null);
        if (m != null) m.Invoke(null, new object[] { obj, UrpPackagePath });
        else Debug.LogWarning("ResourceReloader not found; URP renderer resources may be missing.");
    }

    static void SetFloat(SerializedObject so, string n, float v) { var p = so.FindProperty(n); if (p != null) p.floatValue = v; else Debug.LogWarning("URP field missing: " + n); }
    static void SetInt(SerializedObject so, string n, int v) { var p = so.FindProperty(n); if (p != null) p.intValue = v; else Debug.LogWarning("URP field missing: " + n); }
    static void SetBool(SerializedObject so, string n, bool v) { var p = so.FindProperty(n); if (p != null) p.boolValue = v; else Debug.LogWarning("URP field missing: " + n); }


    static void ConfigureCommon()
    {
        string ver = ReadVersion();
        PlayerSettings.companyName = "Fallen Star Studios";
        PlayerSettings.productName = "IRONFALL";
        PlayerSettings.bundleVersion = ver;
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AppId);
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, AppId);

        var p = Version.Parse(ver);
        PlayerSettings.Android.bundleVersionCode = p.Major * 1000000 + p.Minor * 1000 + p.Build;
    }

    static void ConfigureAndroid()
    {
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low);
        PlayerSettings.stripEngineCode = false;
        PlayerSettings.Android.forceInternetPermission = true;

        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;

        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
    }

    static void ConfigureWindows()
    {
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
    }

    static void ApplyIcon(NamedBuildTarget target)
    {
        try
        {
            string source = null;
            foreach (var f in Directory.GetFiles(".", "*.png", SearchOption.TopDirectoryOnly))
                if (string.Equals(Path.GetFileName(f), "icon.png", StringComparison.OrdinalIgnoreCase)) { source = f; break; }
            if (source == null) { Debug.Log("ICON: no icon.png in the repo root, using Unity's default icon."); return; }

            const string dir = "Assets/AppIcon";
            const string dest = dir + "/icon.png";
            Directory.CreateDirectory(dir);
            File.Copy(source, dest, true);
            AssetDatabase.ImportAsset(dest, ImportAssetOptions.ForceUpdate);

            var imp = AssetImporter.GetAtPath(dest) as TextureImporter;
            if (imp == null) return;
            imp.textureType = TextureImporterType.Default;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.isReadable = true;
            imp.maxTextureSize = 2048;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();

            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(dest);
            if (tex == null) return;
            int[] sizes = PlayerSettings.GetIconSizes(target, IconKind.Application);
            var icons = new Texture2D[sizes.Length];
            for (int i = 0; i < icons.Length; i++) icons[i] = tex;
            PlayerSettings.SetIcons(target, icons, IconKind.Application);
            Debug.Log("ICON: applied " + source + " to " + icons.Length + " icon sizes.");
        }
        catch (Exception e) { Debug.LogWarning("ICON: failed (" + e.Message + "), using Unity's default icon."); }
    }

    static void ApplySigning()
    {
        string root = Directory.GetParent(Application.dataPath).FullName;
        string keystore = Path.Combine(root, "signing", "ironfall.keystore");
        string passFile = Path.Combine(root, "signing", "keystore-pass.txt");

        if (!File.Exists(keystore))
        {
            Debug.LogWarning("SIGNING: signing/ironfall.keystore not found, so this APK is signed with a temporary debug key and the next update will need an uninstall first. Run workflow 3 once.");
            return;
        }
        if (!File.Exists(passFile))
            throw new Exception("SIGNING: keystore found but signing/keystore-pass.txt is missing. The 'Prepare signing' workflow step must run before the build.");

        string pass = File.ReadAllText(passFile).Trim();
        if (pass.Length == 0)
            throw new Exception("SIGNING: signing/keystore-pass.txt is empty. Check the ANDROID_KEYSTORE_PASSWORD secret.");

        PlayerSettings.Android.useCustomKeystore = true;
        PlayerSettings.Android.keystoreName = keystore;
        PlayerSettings.Android.keystorePass = pass;
        PlayerSettings.Android.keyaliasName = "ironfall";
        PlayerSettings.Android.keyaliasPass = pass;
        Debug.Log("SIGNING: using " + keystore + " (alias ironfall).");
    }
}
