# Desktop Icon Manager

Aplikasi desktop Windows sederhana (WPF, .NET 10) untuk mengelompokkan shortcut, file, folder, dan aplikasi ke dalam box berjudul di atas wallpaper.

## Build

```bat
dotnet build
```

## Menjalankan

```bat
dotnet run
```

Atau jalankan hasil build:

```bat
bin\Debug\net10.0-windows\DesktopIconManager.exe
```

## Cara Pakai

- **Buat box:** klik kanan ikon tray → **New Box**, atau tombol **New Box** di Settings. Ini akan membuat folder baru bernama `New Box` di Desktop dan box otomatis yang terhubung ke folder tersebut.
- **Ubah judul:** klik dua kali judul box.
- **Pindahkan box:** seret area judul.
- **Ubah ukuran:** seret grip di sudut kanan bawah.
- **Tambah item:** tombol **+** pada box → *Add File / Shortcut* atau *Add Folder*.
- **Buka item:** klik dua kali ikon.
- **Hapus item:** klik kanan ikon → *Remove from box* (file asli tidak dihapus).
- **Pindah ikon antar box:** seret ikon ke box lain.
- **Hapus box:** tombol **✕** pada box.
- **Show / Hide / Settings / Exit:** menu ikon tray.

## Auto-scan Folder Desktop

Saat aplikasi dijalankan, aplikasi memindai folder di Desktop (user dan public):

- Setiap folder Desktop otomatis menjadi satu box dengan judul = nama folder.
- Isi box diambil dari file/shortcut di dalam folder tersebut (termasuk subfolder).
- Box auto-scan ditandai dengan `sourceFolder` di `config.json` dan isinya disinkronkan setiap startup.
- Jika folder dihapus dari Desktop, box auto-scan terkait ikut dihapus.
- Box manual (dibuat lewat tray/Settings) tetap dipertahankan.
- Jika ada beberapa folder, box disusun otomatis dalam grid agar muat di layar.
- Posisi/ukuran yang sudah diubah manual akan dipertahankan saat aplikasi dijalankan kembali.

## Drag & Drop dari Desktop

- Seret file/shortcut dari Desktop langsung ke dalam box.
- Jika box berasal dari folder (`sourceFolder`), file akan **dipindahkan** ke folder tersebut (seperti memindahkan ke folder di Explorer).
- Jika box manual, item hanya ditambahkan ke box tanpa memindahkan file.
- Jika nama bentrok, file diberi akhiran `(2)`, `(3)`, dst.

## Scroll

Jika box diperkecil, isi box otomatis dapat di-scroll (scrollbar vertikal).

## Penyimpanan

Konfigurasi disimpan otomatis di:

```
%AppData%\DesktopIconManager\config.json
```

Jika file konfigurasi rusak, file lama tidak langsung ditimpa; salinan cadangan dibuat dengan nama `config.corrupt-<timestamp>.json` saat penyimpanan berikutnya.

## Startup & Single Instance

- **Run at Windows Startup** diatur dari Settings (registry `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`).
- Aplikasi hanya mengizinkan satu instance berjalan.
