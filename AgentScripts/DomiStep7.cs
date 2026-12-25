// Domi — Langkah 7 Minggu 1: setting Player, OpenXR, dan URP untuk Meta Quest 3.
// Dijalankan lewat Unity CLI + Pipeline (bukan bagian dari build):
//   unity command script run --file AgentScripts/DomiStep7.cs --entry DomiStep7.Apply --args '[true]'   (dry run, hanya laporan)
//   unity command script run --file AgentScripts/DomiStep7.cs --entry DomiStep7.Apply --args '[false]'  (terapkan)
// Lihat CLAUDE.md bagian "Setting target" dan Log Keputusan 2026-12-25.

using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.OpenXR;

public static class DomiStep7
{
    const string CompanyName = "doliq";
    const string PackageName = "com.doliq.domi";
    const string MobileRpAssetPath = "Assets/_Project/Settings/Mobile_RPAsset.asset";
    const string PcRendererPath = "Assets/_Project/Settings/PC_Renderer.asset";
    const string StubOpenXrSettingsPath = "Assets/XR/Settings/OpenXRPackageSettings.asset";

    // Interaction profile yang dipakai (Oculus Touch = Quest 2/3 lama, Touch Plus = controller Quest 3).
    static readonly string[] ProfilesOn =
    {
        "OculusTouchControllerProfile",
        "MetaQuestTouchPlusControllerProfile",
    };

    // Feature Mixed Reality yang dimatikan untuk MVP (Domi VR murni).
    static readonly string[] FeaturesOff =
    {
        "ARAnchorFeature",
        "ARBoundingBoxFeature",
        "ARCameraFeature",
        "ARMeshFeature",
        "AROcclusionFeature",
        "ARPlaneFeature",
        "ARRaycastFeature",
        "ARSessionFeature",
        "ColocationDiscoveryFeature",
        "BoundaryVisibilityFeature",
        "OculusQuestFeature", // feature lama (deprecated), digantikan MetaQuestFeature
    };

    // Feature yang wajib tetap menyala di Android.
    static readonly string[] AndroidFeaturesOn =
    {
        "MetaQuestFeature",
        "DisplayUtilitiesFeature",
        "OpenXRCompositionLayersFeature",
    };

    public static string Apply(bool dryRun)
    {
        var log = new StringBuilder();
        log.AppendLine(dryRun ? "=== DRY RUN (tidak ada yang diubah) ===" : "=== APPLY ===");

        ApplyPlayer(dryRun, log);
        ApplyOpenXR(BuildTargetGroup.Android, dryRun, log, AndroidFeaturesOn);
        ApplyOpenXR(BuildTargetGroup.Standalone, dryRun, log, new string[0]);
        ApplyUrpMobile(dryRun, log);
        RemoveSsaoFromPcRenderer(dryRun, log);
        CheckStubOpenXrSettings(log);

        if (!dryRun)
        {
            AssetDatabase.SaveAssets();
            log.AppendLine("SaveAssets() selesai.");
        }
        return log.ToString();
    }

    static void Change(StringBuilder log, string what, object from, object to)
    {
        var same = Equals(from, to) || (from != null && to != null && from.ToString() == to.ToString());
        log.AppendLine($"  {(same ? "=" : "*")} {what}: {from} -> {to}");
    }

    static void ApplyPlayer(bool dryRun, StringBuilder log)
    {
        log.AppendLine("[Player]");
        Change(log, "Company Name", PlayerSettings.companyName, CompanyName);
        Change(log, "Package Name (Android)", PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android), PackageName);
        Change(log, "Package Name (Standalone)", PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Standalone), PackageName);
        Change(log, "Min API (Android)", PlayerSettings.Android.minSdkVersion, AndroidSdkVersions.AndroidApiLevel32);
        Change(log, "Target API (Android)", PlayerSettings.Android.targetSdkVersion, AndroidSdkVersions.AndroidApiLevel32);
        var apis = PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);
        Change(log, "Graphics APIs (Android)", string.Join(",", apis) + (PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.Android) ? " (auto)" : ""), "Vulkan");
        Change(log, "Color Space", PlayerSettings.colorSpace, ColorSpace.Linear);
        Change(log, "Texture Compression (Android)", EditorUserBuildSettings.androidBuildSubtarget, MobileTextureSubtarget.ASTC);

        if (dryRun) return;
        PlayerSettings.companyName = CompanyName;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageName);
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, PackageName);
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
        PlayerSettings.colorSpace = ColorSpace.Linear;
        EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
    }

    static void ApplyOpenXR(BuildTargetGroup group, bool dryRun, StringBuilder log, string[] mustBeOn)
    {
        log.AppendLine($"[OpenXR {group}]");
        var settings = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
        if (settings == null)
        {
            log.AppendLine("  ! OpenXRSettings tidak ditemukan untuk grup ini — dilewati.");
            return;
        }

        if (group == BuildTargetGroup.Android)
        {
            Change(log, "Render Mode", settings.renderMode, OpenXRSettings.RenderMode.SinglePassInstanced);
            if (!dryRun) settings.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;
        }

        var features = settings.GetFeatures();
        var names = new HashSet<string>(features.Select(f => f.GetType().Name));

        foreach (var name in ProfilesOn.Concat(mustBeOn))
            if (!names.Contains(name)) log.AppendLine($"  ! feature/profile '{name}' tidak ada di grup ini");
        foreach (var name in FeaturesOff)
            if (!names.Contains(name)) log.AppendLine($"  - '{name}' tidak ada di grup ini (abaikan)");

        foreach (var f in features)
        {
            var name = f.GetType().Name;
            bool? target = null;
            if (ProfilesOn.Contains(name) || mustBeOn.Contains(name)) target = true;
            else if (FeaturesOff.Contains(name)) target = false;
            if (target == null) continue;

            Change(log, name, f.enabled, target.Value);
            if (!dryRun && f.enabled != target.Value)
            {
                f.enabled = target.Value;
                EditorUtility.SetDirty(f);
            }
        }

        log.AppendLine("  feature lain yang menyala: " +
            string.Join(", ", features.Where(f => f.enabled && !ProfilesOn.Contains(f.GetType().Name)
                && !mustBeOn.Contains(f.GetType().Name) && !FeaturesOff.Contains(f.GetType().Name))
                .Select(f => f.GetType().Name)));

        if (!dryRun) EditorUtility.SetDirty(settings);
    }

    static void ApplyUrpMobile(bool dryRun, StringBuilder log)
    {
        log.AppendLine("[URP Mobile_RPAsset]");
        var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(MobileRpAssetPath);
        if (rp == null)
        {
            log.AppendLine($"  ! {MobileRpAssetPath} tidak ditemukan — dilewati.");
            return;
        }
        Change(log, "HDR", rp.supportsHDR, false);
        Change(log, "MSAA", rp.msaaSampleCount, 4);
        Change(log, "Render Scale", rp.renderScale, 1.0f);
        Change(log, "Depth Texture", rp.supportsCameraDepthTexture, false);
        Change(log, "Opaque Texture", rp.supportsCameraOpaqueTexture, false);

        if (dryRun) return;
        rp.supportsHDR = false;
        rp.msaaSampleCount = 4;
        rp.renderScale = 1.0f;
        rp.supportsCameraDepthTexture = false;
        rp.supportsCameraOpaqueTexture = false;
        EditorUtility.SetDirty(rp);
    }

    static void RemoveSsaoFromPcRenderer(bool dryRun, StringBuilder log)
    {
        log.AppendLine("[URP PC_Renderer]");
        var data = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(PcRendererPath);
        if (data == null)
        {
            log.AppendLine($"  ! {PcRendererPath} tidak ditemukan — dilewati.");
            return;
        }

        var so = new SerializedObject(data);
        var featuresProp = so.FindProperty("m_RendererFeatures");
        var mapProp = so.FindProperty("m_RendererFeatureMap");
        int removed = 0;

        for (int i = featuresProp.arraySize - 1; i >= 0; i--)
        {
            var feature = featuresProp.GetArrayElementAtIndex(i).objectReferenceValue as ScriptableRendererFeature;
            if (feature == null || feature.GetType().Name != "ScreenSpaceAmbientOcclusion") continue;

            log.AppendLine($"  * hapus renderer feature '{feature.name}' ({feature.GetType().Name})");
            removed++;
            if (dryRun) continue;

            featuresProp.DeleteArrayElementAtIndex(i);
            if (mapProp != null && mapProp.arraySize > i) mapProp.DeleteArrayElementAtIndex(i);

            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.RemoveObjectFromAsset(feature);
            Object.DestroyImmediate(feature, true);
            so.Update();
        }

        if (removed == 0) log.AppendLine("  = SSAO tidak ada (sudah bersih)");
        if (!dryRun && removed > 0)
        {
            data.SetDirty();
            EditorUtility.SetDirty(data);
        }
    }

    static void CheckStubOpenXrSettings(StringBuilder log)
    {
        log.AppendLine("[Sisa OpenXRPackageSettings.asset]");
        var stub = AssetDatabase.LoadMainAssetAtPath(StubOpenXrSettingsPath);
        if (stub == null)
        {
            log.AppendLine("  = tidak ada");
            return;
        }

        // Pastikan yang dihapus BUKAN settings yang sedang dipakai OpenXR.
        EditorBuildSettings.TryGetConfigObject("com.unity.xr.openxr.settings4", out Object active);
        var activePath = active != null ? AssetDatabase.GetAssetPath(active) : "<none>";
        log.AppendLine($"  settings aktif: {activePath}");
        if (activePath == StubOpenXrSettingsPath)
        {
            log.AppendLine("  ! stub ternyata settings aktif — TIDAK dihapus.");
            return;
        }

        // SENGAJA TIDAK DIHAPUS. XR Management mencari settings OpenXR saat domain reload; kalau
        // file settings asli sedang di-reimport, pencarian gagal lalu ia membuat stub ini dan OpenXR
        // gagal memindahkannya ("Cannot move asset..."). Dengan stub tetap ada, pencarian selalu
        // menemukan sesuatu, jadi error itu tidak muncul lagi. Settings yang dipakai tetap file asli.
        log.AppendLine($"  = {StubOpenXrSettingsPath} ada (dibiarkan, lihat komentar di script)");
    }
}
