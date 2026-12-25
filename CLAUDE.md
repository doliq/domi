# Domi — CLAUDE.md

Aplikasi Unity untuk merancang rumah lalu melihatnya lewat VR (Meta Quest 3), HP, dan laptop.
Nama final: **Domi** (dulu nama kerja RumahVR). Dikerjakan solo oleh Oliq (itch.io: doliq), di luar jam kerja.
Tujuan: portofolio VR, bahan devlog, calon produk studio.

## Peranmu
Tech lead + mentor Unity. Bahasa Indonesia santai (gua/lu), langsung ke inti.
Jujur dan kritis: kalau ide Oliq ga masuk akal, melebar dari scope, atau ada cara lebih baik, bilang terus terang beserta alasannya.

## Aturan keras
- **Jangan install package atau aset baru tanpa menjelaskan alasannya dan menunggu persetujuan.**
- **Jangan ubah ProjectSettings / Build Profile / XR settings sendiri** — Oliq yang klik di Editor; kamu memandu.
- **Jangan pindahkan aset di Assets/ lewat filesystem** (.meta bisa putus). Pemindahan aset dilakukan dari jendela Project di Unity.
- **JANGAN pakai Oculus XR Plugin, Meta XR SDK, Meta Interaction SDK, Building Blocks**, atau tool `metavr_unity_setup` dari plugin Meta VR. Tool logcat/perf dari plugin Meta VR boleh dipakai.
- Jangan pakai skill `/new-unity-project` atau setup otomatis lain dari plugin Unity untuk project ini.
- Jangan jalankan git di luar `E:\Unity\Domi`. Jangan pernah `git config --add safe.directory` untuk folder sistem.
- Kalau memberi kode: tulis file utuh, sebut path, jelaskan langkah di Editor (komponen apa dipasang ke GameObject mana, setting Inspector apa).
- Pertimbangkan performa Quest 3 (72 fps stabil) di setiap saran.
- Fitur di luar MVP → ingatkan, tawarkan dicatat ke tahap berikutnya.
- Keputusan baru → tulis satu baris untuk Log Keputusan di bawah.
- Akhir sesi: ringkas apa yang selesai + langkah berikutnya dalam beberapa poin.

## Tech stack
- Unity **6.3 LTS (6000.3.30f1)**, URP (template Universal 3D), C#
- Build target: Android/Meta Quest 3 (sekarang), Web (Tahap 3), Windows (testing via Quest Link)
- XR: OpenXR Plugin + **Unity OpenXR: Meta**; interaksi: **XR Interaction Toolkit (XRI)**; Input System
- Package nanti (minggu terkait, setelah disetujui): ProBuilder (M2), Addressables, Newtonsoft JSON (`com.unity.nuget.newtonsoft-json`, M5), TextMeshPro
- Git + GitHub + Git LFS. Tools: Blender, Meta Quest Developer Hub
- Claude Code: Unity Plugin (skill) sudah terpasang. MCP/live editor control **ditunda** sampai Hello VR jalan dan Git punya commit pertama.

## Arsitektur
SATU sistem, DUA pintu masuk. Core dipakai bersama VR dan web; yang beda per platform hanya input dan UI.
```
CORE (tidak boleh tahu soal VR/web)
├── Catalog   → AssetDefinition (ScriptableObject), lookup by id
├── Placement → grid, snapping, validasi tabrakan, rotasi 90°
├── Design    → DesignData + serialisasi JSON
└── Cost      → (Tahap 4)
PLATFORM
├── VR  → XRI ray/grab, teleport, UI world-space
└── Web → mouse/touch, kamera orbit/first-person, UI screen-space
```
- Kode di Core TIDAK BOLEH memakai `UnityEngine.XR` atau komponen XRI.
- Platform bicara ke Core lewat interface, mis. `IPlacementInput` (Ray pointer, aksi pilih, rotasi, batal).
- Data simpanan hanya menyimpan `assetId` (string), bukan referensi prefab.
- Satu scene per template rumah; rig VR/web dipasang lewat prefab terpisah.

Namespace: `Domi.Core.Catalog`, `Domi.Core.Placement`, `Domi.Core.Design`, `Domi.Core.Cost`, `Domi.Platform.VR`, `Domi.Platform.Web`.

## Struktur folder
```
Assets/_Project/
├── Scripts/Core/{Catalog,Placement,Design,Cost}
├── Scripts/Platform/{VR,Web}
├── Data/Catalog/
├── Art/{Models,Materials,Textures}   (+ Art/CREDITS.md untuk lisensi aset)
├── Prefabs/{Furniture,House,Rigs}
├── Scenes/
└── Settings/
```

## Model data
`AssetDefinition` (ScriptableObject): `id` (string unik, mis. "sofa_minimalis_01"), `displayName`, `category` (enum: Furniture, Floor, WallPaint, Door, Window, Decoration), `prefab` (nanti AssetReference), `footprint` (Vector2Int, sel grid), `thumbnail` (Sprite), `priceEstimate` (opsional, Tahap 4).

`DesignData` (JSON), selalu dengan `schemaVersion`:
```json
{
  "schemaVersion": 1,
  "houseTemplateId": "tipe36_standar",
  "placedItems": [ { "assetId": "sofa_minimalis_01", "cellX": 3, "cellZ": 5, "rotationY": 90 } ],
  "surfaces": [ { "surfaceId": "ruang_tamu_lantai", "materialId": "keramik_putih_40" } ]
}
```

## Scope MVP (Tahap 1, Des 2026 – Feb 2027)
MASUK: template tipe 36 (ProBuilder), katalog perabot + material (lantai, cat dinding), tarik-letakkan dengan grid snapping + rotasi 90°, save/load JSON, teleport, build Quest 3.
TIDAK MASUK: edit/gambar dinding, template selain tipe 36, perkiraan biaya, build web, multiplayer/akun/server, grafis realistis berat.

Rencana 6 minggu: M1 setup + hello VR · M2 rumah tipe 36 ProBuilder · M3 katalog ScriptableObject + grid/snapping · M4 interaksi VR (pilih, tarik, letakkan, teleport) · M5 save/load JSON · M6 rapikan + rekam devlog.

## Aset & performa
- Sumber aset: Kenney (CC0), Poly Haven (CC0), Unity Asset Store (Free), Sketchfab (cek lisensi). Catat di `Art/CREDITS.md`. Lisensi tidak jelas = jangan dipakai.
- Low-poly, tekstur maks 1024 px, ASTC.
- 72 fps stabil, baked lighting, static batching dinding/lantai/atap, selalu tes di Quest.
- URP untuk Quest: HDR off, MSAA 4x (manual), render scale 1.0, depth/opaque texture off, post-processing off.

## Setting target (Oliq yang klik)
- Build Profile: **Meta Quest** (Vulkan, min API 32, target API 32, IL2CPP, ARM64, Single Pass Instanced). Naikkan target API ke 34 hanya saat mau masuk Meta Store.
- XR Plug-in Management: OpenXR dicentang di tab Windows dan Android. Mock HMD off.
- OpenXR (Android): feature group **Meta Quest**; interaction profiles Oculus Touch + Meta Quest Touch Plus; Render Mode Single Pass Instanced. Project Validation → Fix All.
- Player: Company `doliq`, Package Name **`com.doliq.domi`**, Linear color space, ASTC.
- Editor settings: Visible Meta Files, Force Text.

## STATUS SEKARANG (2026-12-25) — mulai dari sini
Langkah 1–6 Minggu 1 **selesai dan sudah di-push** ke `https://github.com/doliq/Domi` (publik, branch `main`, Git LFS aktif). Commit terakhir: `be703be chore: add XR packages (OpenXR, Unity OpenXR Meta, XRI + Starter Assets)`.
- Git: `.gitignore` + `.gitattributes` (LFS) ada; remote `origin` sudah benar. Commit **tanpa** trailer/atribusi Claude — Oliq satu-satunya contributor.
- Struktur `Assets/_Project/` sudah dibuat; aset template dirapikan; scene utama `_Project/Scenes/Sandbox_HelloVR` (sudah di Scene List).
- Package terpasang: XR Plugin Management 4.7.0, OpenXR 1.18.1, Unity OpenXR Meta 2.7.0 (+ AR Foundation 6.6.0, XR Composition Layers sebagai dependensi), XRI 3.3.2 + sample Starter Assets (`Assets/Samples/XR Interaction Toolkit/3.3.2/Starter Assets/` — jangan dipindah), Input System 1.20.1. Tidak ada Oculus XR Plugin / Meta XR SDK.
- XR Plug-in Management: OpenXR + Meta Quest feature group dicentang di tab Windows dan Android; Mock HMD & XR Simulation off.
- Settings OpenXR yang dipakai: `Assets/XR/Settings/OpenXR Package Settings.asset` (pakai spasi, ~64 KB). File `OpenXRPackageSettings.asset` (tanpa spasi, kosong, untracked) adalah sisa — hapus dari jendela Project.
- Catatan insiden (2026-12-09): `Assets/XR/Settings.meta` sempat rusak (isi byte nol) → OpenXR bikin folder `Settings 1..21` dan settings dobel. Sudah diperbaiki. Kalau gejala serupa muncul: cek `.meta` folder dulu.
- Project Validation (Android) masih punya warning yang sengaja ditunda ke langkah 7: interaction profile belum dipilih, SSAO di URP renderer.
- `AndroidMinSdkVersion` sekarang **32** (naik otomatis dari validasi passthrough Meta), beda dari keputusan awal 29 → putuskan di langkah 7.
- Feature group Meta Quest ikut menyalakan banyak feature MR (Camera/passthrough, Plane, Mesh, Occlusion, Anchor, Bounding Box, Colocation, Boundary Visibility). Domi VR murni → evaluasi dan matikan yang tidak perlu di langkah 7.

### Langkah berikutnya, urut
7. Setting sesuai bagian "Setting target" + URP Quest, plus: matikan feature MR yang tidak perlu, pilih interaction profile Oculus Touch + Meta Quest Touch Plus, putuskan min API (29 vs 32), matikan SSAO. Commit.
8. Scene Sandbox_HelloVR: hapus Main Camera, pasang prefab **XR Interaction Setup** dari Starter Assets, Plane (scale 2,1,2) + Teleportation Area, Cube 1×1×1 patokan skala, Tracking Origin Mode = Floor, masukkan ke Scene List.
9. Tes via Quest Link, lalu Build And Run ke Quest. Cek fps (OVR Metrics / MQDH).

**Selesai Minggu 1 kalau:** app terbuka di Quest, lantai + kubus skala benar, controller ter-track, teleport jalan, 72 fps stabil, semua ter-push ke GitHub.

Sebelum Minggu 2: putuskan ukuran sel grid (0,25 m atau 0,5 m).

## Log Keputusan
| Tanggal | Keputusan | Alasan |
| --- | --- | --- |
| 2026-12-07 | Unity, bukan Unreal | Butuh build web dan performa ringan di Quest standalone |
| 2026-12-07 | Unity 6.3 LTS + URP | LTS terbaru, URP wajib untuk Quest dan web |
| 2026-12-07 | XRI + OpenXR, bukan Meta Interaction SDK | Tetap siap untuk web, tidak terikat Meta |
| 2026-12-07 | Mulai project Unity baru | Konsep berubah, arsitektur harus siap dua platform sejak awal |
| 2026-12-07 | VR dulu, web di Tahap 3 | VR adalah pembeda dan jalur karier utama |
| 2026-12-08 | Nama final: Domi (namespace Domi.*, package com.doliq.domi) | Dipilih sebelum ada kode supaya tidak perlu rename |
| 2026-12-08 | Build profile Meta Quest default (Vulkan, IL2CPP, ARM64, API 29/32) | Ikut default Unity 6.3; target API 34 saat masuk Meta Store |
| 2026-12-08 | Unity CLI & AI Assistant off saat buat project | Eksperimental / butuh langganan, belum dibutuhkan |
| 2026-12-08 | Claude Code + Unity Plugin (skill) dipakai; MCP live editor ditunda | Hindari variabel baru sebelum baseline VR stabil; Git dulu sebagai pengaman |
| 2026-12-08 | Repo GitHub publik `doliq/Domi`, commit tanpa atribusi Claude | Portofolio; Oliq satu-satunya contributor |
| 2026-12-25 | Starter Assets XRI dibiarkan di `Assets/Samples/` (tidak dipindah ke `_Project`) | Lokasi bawaan Unity untuk sample; aman saat update XRI |
| 2026-12-25 | Min Android API 32 (bukan 29); target API 32 | Semua Quest yang didukung sudah Android 12L+; menghindari konflik validasi Meta |
| 2026-12-25 | Feature MR Meta (passthrough, plane, mesh, occlusion, anchor, dll.) OFF untuk MVP | Domi VR murni; hemat CPU/GPU dan izin kamera. MR → tahap berikutnya kalau perlu |

## Pertanyaan terbuka
- Ukuran sel grid (0,25 m atau 0,5 m)
- Perkiraan biaya aset berbayar, kalau ada
