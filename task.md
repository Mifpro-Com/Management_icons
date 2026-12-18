# Task: Simple Windows Desktop Icon Manager

## 1. Tujuan

Membuat aplikasi desktop Windows sederhana untuk penggunaan pribadi. Aplikasi digunakan untuk mengelompokkan shortcut aplikasi, file, dan folder ke dalam kotak (box) yang memiliki judul.

Contoh kelompok:
- Development
- Utility
- Office

Aplikasi harus ringan, mudah digunakan, tidak membutuhkan server/backend, dan otomatis berjalan ketika pengguna masuk ke Windows jika opsi startup diaktifkan.

## 2. Teknologi

Gunakan teknologi sederhana berikut:

- **Bahasa:** C#
- **Framework:** .NET 10
- **Desktop UI:** WPF
- **Penyimpanan konfigurasi:** JSON lokal
- **Integrasi Windows:** API bawaan Windows dan fitur .NET

Tidak perlu menggunakan:
- Database SQLite atau database lainnya.
- Backend/API/server.
- Cloud atau sinkronisasi online.
- Arsitektur aplikasi yang terlalu kompleks.

## 3. Fitur Utama

### 3.1 Manajemen Box

Pengguna dapat:
- Membuat box baru.
- Mengubah judul box.
- Menghapus box.
- Memindahkan box dengan drag-and-drop.
- Mengubah ukuran box.
- Menampilkan beberapa box sekaligus.

Setiap box minimal memiliki:
- Judul.
- Posisi X dan Y.
- Lebar dan tinggi.
- Daftar shortcut/item.

### 3.2 Manajemen Ikon

Pengguna dapat:
- Menambahkan shortcut aplikasi (`.lnk`).
- Menambahkan file, folder, atau aplikasi (`.exe`).
- Menghapus item dari box tanpa menghapus file aslinya.
- Memindahkan ikon antar-box dengan drag-and-drop.
- Membuka aplikasi/file/folder dengan klik ganda.
- Menampilkan ikon asli dan nama item.

Jika target shortcut tidak ditemukan, tampilkan informasi bahwa item tidak tersedia.

### 3.3 Penyimpanan Otomatis

- Simpan konfigurasi ke file `config.json`.
- Simpan daftar box, judul, posisi, ukuran, dan item di setiap box.
- Simpan perubahan secara otomatis.
- Muat konfigurasi saat aplikasi dijalankan.
- Jika file konfigurasi belum tersedia, buat konfigurasi awal yang kosong.
- Jika konfigurasi rusak atau tidak dapat dibaca, tangani error dengan aman dan jangan langsung menimpa file lama.

Lokasi konfigurasi dapat menggunakan folder aplikasi di `%AppData%`.

### 3.4 Windows Startup

- Sediakan pengaturan **Run at Windows Startup**.
- Jika diaktifkan, aplikasi berjalan otomatis ketika pengguna masuk ke Windows.
- Jika dinonaktifkan, aplikasi tidak dijalankan otomatis.
- Pastikan aplikasi tidak membuka lebih dari satu instance.

### 3.5 System Tray

- Aplikasi dapat berjalan di background melalui system tray.
- Sediakan menu sederhana:
  - Show Desktop Boxes.
  - Hide Desktop Boxes.
  - Settings.
  - Exit.

## 4. Tampilan dan Perilaku

- Box tampil di area desktop di atas wallpaper.
- Gunakan tampilan sederhana dan minimalis.
- Box dapat memiliki latar semi-transparan.
- Judul box terlihat jelas.
- Ikon ditampilkan dalam susunan grid.
- Box dapat dipindahkan dan diubah ukurannya dengan mouse.
- Klik ganda ikon menjalankan targetnya.
- Hindari membuat box selalu berada di atas aplikasi lain.
- Pastikan box tidak mengganggu penggunaan aplikasi normal.
- Tangani perubahan resolusi layar dan posisi box yang berada di luar area layar.

**Catatan:** Implementasi perlu memperhatikan integrasi dengan desktop Windows. Jangan hanya membuat window biasa yang selalu berada paling atas. Uji perilaku overlay agar box tetap nyaman digunakan bersama desktop dan aplikasi lain.

## 5. Contoh Struktur Data JSON

Contoh format konfigurasi:

```json
{
  "boxes": [
    {
      "id": "development",
      "title": "Development",
      "x": 50,
      "y": 100,
      "width": 300,
      "height": 200,
      "icons": [
        {
          "name": "Visual Studio Code",
          "path": "C:\\Path\\To\\Code.exe"
        }
      ]
    },
    {
      "id": "utility",
      "title": "Utility",
      "x": 400,
      "y": 100,
      "width": 300,
      "height": 200,
      "icons": []
    }
  ]
}
```

Struktur boleh disesuaikan selama seluruh informasi box dan item dapat disimpan serta dimuat kembali.

## 6. Batasan Versi Pertama (MVP)

Jangan menambahkan fitur yang belum diperlukan, seperti:
- Login dan registrasi.
- Multi-user.
- Cloud sync.
- Database server.
- Pencarian kompleks.
- Tema dan animasi kompleks.
- Plugin atau ekstensi.
- Pengelompokan otomatis.

Fokus pada fungsi dasar yang stabil.

## 7. Kriteria Penerimaan

Aplikasi dinyatakan selesai apabila:

1. Aplikasi dapat dijalankan di Windows.
2. Pengguna dapat membuat box dengan judul seperti Development dan Utility.
3. Pengguna dapat mengubah judul, posisi, dan ukuran box.
4. Pengguna dapat menambahkan shortcut, file, dan folder.
5. Pengguna dapat memindahkan ikon antar-box.
6. Klik ganda ikon dapat membuka targetnya.
7. Menghapus ikon dari box tidak menghapus file aslinya.
8. Konfigurasi tersimpan otomatis ke `config.json`.
9. Box dan ikon kembali seperti sebelumnya setelah aplikasi ditutup dan dibuka.
10. Aplikasi dapat diatur agar berjalan otomatis saat pengguna masuk ke Windows.
11. Aplikasi menyediakan system tray untuk show, hide, dan exit.
12. Aplikasi tidak membuka instance ganda.
13. Aplikasi tetap dapat digunakan tanpa koneksi internet.

## 8. Urutan Pengerjaan

### Tahap 1 — Setup
- Buat project WPF menggunakan .NET 10.
- Buat struktur project sederhana.
- Buat model data Box dan Icon.
- Implementasikan baca/tulis `config.json`.

### Tahap 2 — Box
- Tampilkan box di desktop.
- Implementasikan pembuatan, pengubahan judul, dan penghapusan box.
- Implementasikan drag untuk memindahkan box.
- Implementasikan pengubahan ukuran box.
- Simpan perubahan konfigurasi.

### Tahap 3 — Ikon
- Implementasikan penambahan shortcut/file/folder.
- Tampilkan nama dan ikon asli.
- Implementasikan klik ganda untuk membuka item.
- Implementasikan drag-and-drop antar-box.
- Implementasikan penghapusan item dari box.

### Tahap 4 — Startup dan System Tray
- Implementasikan opsi Run at Windows Startup.
- Implementasikan system tray.
- Implementasikan single-instance.
- Uji startup, restart aplikasi, dan pemulihan konfigurasi.

### Tahap 5 — Pengujian
- Uji pada resolusi layar yang berbeda.
- Uji shortcut yang targetnya sudah tidak tersedia.
- Uji posisi box setelah resolusi berubah.
- Pastikan aplikasi tidak mengganggu interaksi dengan aplikasi lain.
- Pastikan penggunaan CPU dan RAM tetap rendah.

## 9. Instruksi untuk Developer / AI Coding Agent

- Implementasikan hanya fitur yang tercantum dalam MVP.
- Pilih solusi yang paling sederhana dan mudah dirawat.
- Hindari dependency eksternal jika fitur dapat dibuat dengan .NET atau Windows API bawaan.
- Gunakan kode yang jelas dan pisahkan tanggung jawab secara wajar.
- Jangan menambahkan backend, database, atau layanan cloud.
- Pastikan aplikasi dapat di-build dan dijalankan sebelum melanjutkan ke fitur berikutnya.
- Berikan instruksi singkat untuk menjalankan dan melakukan build aplikasi.
