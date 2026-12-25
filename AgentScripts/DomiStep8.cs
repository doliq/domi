// Domi — Langkah 8 Minggu 1: scene Sandbox_HelloVR (rig XRI, lantai teleport, kubus skala).
// Dijalankan lewat Unity CLI + Pipeline (bukan bagian dari build):
//   unity command script run --file AgentScripts/DomiStep8.cs --entry DomiStep8.Apply --args '[true]'   (dry run)
//   unity command script run --file AgentScripts/DomiStep8.cs --entry DomiStep8.Apply --args '[false]'  (terapkan + simpan scene)
// Aman dijalankan berulang: objek yang sudah ada tidak dibuat dua kali.

using System.Linq;
using System.Text;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.UI;

public static class DomiStep8
{
    const string ScenePath = "Assets/_Project/Scenes/Sandbox_HelloVR.unity";
    const string RigPrefabPath = "Assets/Samples/XR Interaction Toolkit/3.3.2/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";

    const string RigName = "XR Origin (XR Rig)";
    const string ManagerName = "XR Interaction Manager";
    const string EventSystemName = "EventSystem";
    const string FloorName = "Floor";
    const string CubeName = "ScaleCube_1m";

    public static string Apply(bool dryRun)
    {
        var log = new StringBuilder();
        log.AppendLine(dryRun ? "=== DRY RUN (tidak ada yang diubah) ===" : "=== APPLY ===");

        // 1. Buka scene target. Jangan buang perubahan yang belum disimpan di scene lain.
        var active = SceneManager.GetActiveScene();
        if (active.path != ScenePath)
        {
            if (active.isDirty)
                return log.AppendLine($"! Scene aktif '{active.path}' punya perubahan belum disimpan — dibatalkan. Simpan/buang dulu di Editor.").ToString();
            log.AppendLine($"  buka {ScenePath} (sebelumnya: {active.path})");
            if (dryRun)
                return log.AppendLine("  (dry run berhenti di sini karena scene target belum terbuka; isi scene dicek saat apply)").ToString();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        var scene = SceneManager.GetActiveScene();

        GameObject Find(string name) => scene.GetRootGameObjects().FirstOrDefault(r => r != null && r.name == name);

        // 2. Hapus Main Camera bawaan (rig XR punya kamera sendiri).
        var mainCam = Find("Main Camera");
        if (mainCam != null && mainCam.GetComponent<XROrigin>() == null)
        {
            log.AppendLine("  * hapus 'Main Camera'");
            if (!dryRun) Object.DestroyImmediate(mainCam);
        }
        else log.AppendLine("  = 'Main Camera' sudah tidak ada");

        // 3. Hapus Global Volume (post-processing off untuk Quest, lihat CLAUDE.md).
        var volume = Find("Global Volume");
        if (volume != null)
        {
            log.AppendLine("  * hapus 'Global Volume' (post-processing off)");
            if (!dryRun) Object.DestroyImmediate(volume);
        }
        else log.AppendLine("  = 'Global Volume' sudah tidak ada");

        // 4. Rig XR dari Starter Assets, Tracking Origin = Floor.
        var rig = Find(RigName);
        if (rig == null)
        {
            log.AppendLine($"  * pasang prefab '{RigName}'");
            if (!dryRun)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RigPrefabPath);
                if (prefab == null) return log.AppendLine($"! prefab tidak ditemukan: {RigPrefabPath}").ToString();
                rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                rig.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            }
        }
        else log.AppendLine($"  = '{RigName}' sudah ada");

        if (rig != null)
        {
            var origin = rig.GetComponent<XROrigin>();
            log.AppendLine($"  {(origin.RequestedTrackingOriginMode == XROrigin.TrackingOriginMode.Floor ? "=" : "*")} Tracking Origin Mode: {origin.RequestedTrackingOriginMode} -> Floor");
            if (!dryRun && origin.RequestedTrackingOriginMode != XROrigin.TrackingOriginMode.Floor)
            {
                origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
                PrefabUtility.RecordPrefabInstancePropertyModifications(origin);
            }
        }
        else log.AppendLine("  * Tracking Origin Mode -> Floor (setelah rig dipasang)");

        // 5. XR Interaction Manager.
        if (Object.FindAnyObjectByType<XRInteractionManager>() == null)
        {
            log.AppendLine($"  * buat '{ManagerName}'");
            if (!dryRun) new GameObject(ManagerName, typeof(XRInteractionManager));
        }
        else log.AppendLine($"  = '{ManagerName}' sudah ada");

        // 6. EventSystem dengan XR UI Input Module (untuk UI world-space nanti).
        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            log.AppendLine($"  * buat '{EventSystemName}' (XRUIInputModule)");
            if (!dryRun) new GameObject(EventSystemName, typeof(EventSystem), typeof(XRUIInputModule));
        }
        else log.AppendLine($"  = '{EventSystemName}' sudah ada");

        // 7. Lantai 20 x 20 m (Plane 10 m, scale 2) + Teleportation Area.
        var floor = Find(FloorName);
        if (floor == null)
        {
            log.AppendLine($"  * buat '{FloorName}' (Plane, scale 2,1,2 = 20x20 m, static) + TeleportationArea");
            if (!dryRun)
            {
                floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
                floor.name = FloorName;
                floor.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                floor.transform.localScale = new Vector3(2f, 1f, 2f);
                GameObjectUtility.SetStaticEditorFlags(floor, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);
                floor.AddComponent<TeleportationArea>();
            }
        }
        else
        {
            log.AppendLine($"  = '{FloorName}' sudah ada");
            if (floor.GetComponent<TeleportationArea>() == null)
            {
                log.AppendLine("  * tambah TeleportationArea ke lantai");
                if (!dryRun) floor.AddComponent<TeleportationArea>();
            }
        }

        // 8. Kubus 1 x 1 x 1 m sebagai patokan skala, 2 m di depan posisi awal.
        var cube = Find(CubeName);
        if (cube == null)
        {
            log.AppendLine($"  * buat '{CubeName}' (1x1x1 m di (0, 0.5, 2), static)");
            if (!dryRun)
            {
                cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = CubeName;
                cube.transform.SetPositionAndRotation(new Vector3(0f, 0.5f, 2f), Quaternion.identity);
                cube.transform.localScale = Vector3.one;
                GameObjectUtility.SetStaticEditorFlags(cube, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);
            }
        }
        else log.AppendLine($"  = '{CubeName}' sudah ada");

        // 9. Scene List.
        var inList = EditorBuildSettings.scenes.Any(s => s.path == ScenePath && s.enabled);
        log.AppendLine($"  {(inList ? "=" : "*")} Scene List berisi {ScenePath}");
        if (!dryRun && !inList)
        {
            var list = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        if (!dryRun)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            log.AppendLine("  scene disimpan.");
        }

        log.AppendLine("Root objects: " + string.Join(", ", SceneManager.GetActiveScene().GetRootGameObjects().Select(r => r.name)));
        return log.ToString();
    }
}
