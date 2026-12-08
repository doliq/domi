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
- Build Profile: **Meta Quest** (default: Vulkan, min API 29, target API 32, IL2CPP, ARM64, Single Pass Instanced). Naikkan target API ke 34 hanya saat mau masuk Meta Store.
- XR Plug-in Management: OpenXR dicentang di tab Windows dan Android. Mock HMD off.
- OpenXR (Android): feature group **Meta Quest**; interaction profiles Oculus Touch + Meta Quest Touch Plus; Render Mode Single Pass Instanced. Project Validation → Fix All.
- Player: Company `doliq`, Package Name **`com.doliq.domi`**, Linear color space, ASTC.
- Editor settings: Visible Meta Files, Force Text.

## STATUS SEKARANG (2026-12-08) — mulai dari sini
Project dibuat di `E:\Unity\Domi` (Unity 6.3, Universal 3D, AI Assistant off, Unity CLI off).
- `git init` sudah, `origin` sudah ada (URL mungkin masih placeholder `USERNAME_LU` → cek `git remote -v`).
- **Belum ada commit.** `.gitignore` dan `.gitattributes` BELUM ADA di root → `git status` masih menampilkan Library/, Temp/, Logs/, UserSettings/, *.csproj, *.sln.
- Dulu sempat menjalankan git di `C:\Windows\System32` (ada folder `.git` nyasar di sana). Pastikan Oliq sudah menghapusnya (`rmdir /s /q C:\Windows\System32\.git` sebagai admin) — jangan hapus apa pun selain itu.
- XR Plug-in Management sudah dibuka, OpenXR belum dicentang. Package XR belum semua dicek.

### Langkah berikutnya, urut
1. Tutup Unity. Buat `.gitignore` (standar Unity 6: Library, Temp, Obj, Build(s), Logs, UserSettings, MemoryCaptures, Recordings, .vs/.vscode/.idea, *.csproj, *.sln, *.apk, *.aab, dsb.) dan `.gitattributes` (`* text=auto`; YAML Unity .unity/.prefab/.asset/.mat/.meta sebagai text eol=lf, TIDAK di LFS; LFS untuk .fbx .obj .blend .glb .gltf .png .jpg .jpeg .tga .tif .psd .exr .hdr .wav .mp3 .ogg .mp4 .mov .ttf .otf).
2. `git status` → hanya boleh: .gitattributes, .gitignore, .vsconfig, Assets/, Packages/, ProjectSettings/.
3. Commit 1: hanya .gitignore + .gitattributes ("chore: gitignore + LFS config"). Commit 2: sisanya ("chore: Unity 6.3 URP project skeleton").
4. Cek/perbaiki remote (`git remote set-url origin https://github.com/<username>/Domi.git`), lalu `git push -u origin main`.
5. Buat folder `Assets/_Project/...` (boleh via filesystem selagi Unity tertutup). Buka Unity, lalu dari jendela Project: hapus TutorialInfo/Readme (kalau ada), pindahkan `Assets/Settings` → `_Project/Settings`, `InputSystem_Actions.inputactions` → `_Project/Settings` (jangan dihapus), SampleScene → `_Project/Scenes/Sandbox_HelloVR`. Commit.
6. Package Manager: XR Plug-in Management, OpenXR, Unity OpenXR: Meta (menarik AR Foundation — normal), XR Interaction Toolkit + sample Starter Assets, Input System. Commit.
7. Setting sesuai bagian "Setting target" + URP Quest. Commit.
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

## Pertanyaan terbuka
- Ukuran sel grid (0,25 m atau 0,5 m)
- Perkiraan biaya aset berbayar, kalau ada
