# 📚 EduTrack Marker

![Platform](https://img.shields.io/badge/Platform-Windows%20Desktop-blue)
![Language](https://img.shields.io/badge/Language-VB.NET-purple)
![Framework](https://img.shields.io/badge/Framework-.NET%20WinForms-512BD4)
![Status](https://img.shields.io/badge/Status-Prototype%20(IF104)-orange)

**EduTrack Marker** adalah aplikasi desktop berbasis **Visual Basic .NET (Windows Forms)** dengan studi kasus **E-Education** yang dirancang untuk membantu mahasiswa perkuliahan daring melacak progres penyelesaian materi, tugas, dan kuis secara *real-time*.

Aplikasi ini terhubung langsung dengan API rekap LMS untuk mengambil daftar perkuliahan terbaru maupun sesi tertentu (Sesi 1–16), mengelompokkannya per mata kuliah, menghitung persentase progres belajar secara otomatis, serta menyimpan status centang dan catatan belajar ke penyimpanan lokal tanpa memerlukan konfigurasi database eksternal.

---

## ✨ Fitur Utama

* **Sinkronisasi API Realtime:** Otomatis memuat rekap **Sesi Terbaru** saat aplikasi dibuka, serta mendukung pemilihan **Sesi 1 hingga Sesi 16** melalui menu *dropdown*.
* **Kategorisasi Item Berbasis Enum:** Membedakan jenis aktivitas kuliah (`MATERI`, `TUGAS`, `QUIZ`) dengan indikator warna teks yang kontras agar tugas dan kuis lebih mudah diprioritaskan.
* **Kalkulasi Progres Otomatis:** Menghitung jumlah item selesai, sisa item belum selesai, dan persentase penyelesaian secara *real-time* yang divisualisasikan melalui `ProgressBar`.
* **Filter Tampilan Cepat:** Menyaring daftar item berdasarkan kategori (*Tampilkan Semua*, *Hanya TUGAS & QUIZ*, atau *Hanya Belum Selesai*).
* **Catatan Target Mata Kuliah (Custom Dialog):** Menambahkan catatan atau target penyelesaian khusus untuk setiap mata kuliah melalui jendela dialog modal.
* **Persistensi Data Lokal Ringan:** Menyimpan ID item yang telah dicentang (`ceklis_tersimpan.txt`) dan catatan mata kuliah (`catatan_matkul.txt`) secara otomatis di direktori lokal aplikasi.
* **Tata Letak Responsif Multi-Monitor:** Ukuran jendela otomatis menyesuaikan **90% area kerja layar** tempat kursor mouse berada dengan kartu mata kuliah melebar penuh (*full-width*).

---

## 🏗️ Arsitektur & Alur Data

```text
┌─────────────────────────────────────────────────────────────────────────────────┐
│   API Endpoint (JSON Rekap LMS)                                                 │
│   [https://edlinkrekap.dhyy.cloud/rekap](https://edlinkrekap.dhyy.cloud/rekap)  │
└───────────────────┬─────────────────────────────────────────────────────────────┘
                    │ HTTP GET (Async)
                    ▼
┌───────────────────────────────────────┐
│   EduTrack Marker (VB.NET WinForms)   │
│   • Parsing JSON & Grouping per Kelas │
│   • Kalkulasi Aritmatika Progres      │
│   • Filter & Custom Dialog Catatan    │
└───────────────────┬───────────────────┘
                    │ Read / Write File I/O
                    ▼
┌───────────────────────────────────────┐
│   Penyimpanan Lokal (.txt)            │
│   • ceklis_tersimpan.txt (ID Selesai) │
│   • catatan_matkul.txt (Catatan Kelas)│
└───────────────────────────────────────┘
```

### Contoh Respons JSON API
Aplikasi memetakan respons dari endpoint `/rekap` maupun `/rekap?sesi={nomor}` ke dalam model objek `RekapApiResponse`:

```json
{
  "sesi": 7,
  "periode": "20261",
  "jumlah_kelas": 8,
  "jumlah_item": 23,
  "items": [
    {
      "kelas": "Pemrograman Visual",
      "tipe": "MATERI",
      "judul": "Materi Deklarasi Variabel dan Konstan",
      "id": 9443261
    },
    {
      "kelas": "Pemrograman Visual",
      "tipe": "QUIZ",
      "judul": "Kuis#7",
      "id": 9443263
    }
  ]
}
```

---

## 🛠️ Teknologi & Prasyarat

* **Bahasa Pemrograman:** Visual Basic .NET (VB.NET)
* **Framework:** .NET 6.0 / .NET 8.0 Windows Forms (`net8.0-windows`)
* **IDE:** Visual Studio 2022
* **Library Bawaan:**
  * `System.Net.Http` (`HttpClient` untuk permintaan HTTP asinkron)
  * `System.Text.Json` (`JsonSerializer` untuk deserialisasi JSON)
  * `System.IO` (Operasi baca/tulis file `.txt`)

---

## 🚀 Cara Menjalankan Proyek

1. **Clone repositori ini:**
   ```bash
   git clone [https://github.com/username/edutrack-marker.git](https://github.com/username/edutrack-marker.git)
   ```
2. **Buka di Visual Studio:**
   Buka file solusi (`.sln`) menggunakan **Visual Studio 2022**.
3. **Build & Jalankan:**
   Tekan `F5` atau klik tombol **Start** untuk mengompilasi dan menjalankan aplikasi.
4. **Lokasi File Penyimpanan Lokal:**
   Saat Anda mencentang item atau menyimpan catatan pertama kali, file `ceklis_tersimpan.txt` dan `catatan_matkul.txt` akan otomatis dibuat di folder output bersama file `.exe`:
   ```text
   bin/Debug/net8.0-windows/
   ├── EduTrackMarker.exe
   ├── ceklis_tersimpan.txt
   └── catatan_matkul.txt
   ```

---

## 📋 Pemetaan Komponen Pemrograman Visual

Proyek ini mengimplementasikan seluruh komponen antarmuka dan logika pemrograman desktop berikut:

| Komponen / Konsep | Implementasi dalam Kode (`Form1.vb`) |
| :--- | :--- |
| **Common Controls** | `Label`, `ComboBox`, `Button`, `CheckBox`, `ProgressBar`, `TextBox` |
| **Container Controls** | `Panel` (`pnlHeader`), `FlowLayoutPanel` (`flpKartuMatkul`), `GroupBox` (kartu per mata kuliah) |
| **Button & Menu Events** | `MenuStrip` (`File`, `Filter Tampilan`, `Tentang`), `btnMuatData.Click`, `btnCatatan.Click`, `chk.CheckedChanged` |
| **Form & Custom Dialog** | `Form1` (Form Utama) & `FormCatatanCustomDialog` (dipanggil secara modal via `.ShowDialog()`) |
| **Message Box** | Konfirmasi reset ceklis, notifikasi pencapaian progres 100%, info kelompok, dan penanganan galat jaringan |
| **Konstanta & Variabel** | `Const API_URL_UTAMA`, `FILE_CEKLIS`, `PERSEN_MAKSIMAL`, `JUMLAH_SESI_KULIAH`, `HashSet`, `Dictionary` |
| **Operator Aritmatika** | Pengurangan (`totalItem - jumlahSelesai`), pembagian & perkalian (`(CDbl(jumlahSelesai) / totalItem) * 100`) |
| **Enumeration** | `Public Enum KategoriItem` (`MATERI`, `TUGAS`, `QUIZ`) untuk penentuan warna dan penyaringan item |

---

## ⚠️ Keterbatasan Prototipe

* **Cakupan Kelas Terbatas (Khusus IF104):** Aplikasi ini masih berstatus prototipe sehingga sumber data endpoint API masih terikat pada daftar mata kuliah mahasiswa kelas **IF104** dan belum mendukung autentikasi akun mahasiswa secara publik.
* **Penyimpanan Lokal Tunggal:** Status centang dan catatan disimpan secara lokal pada perangkat masing-masing pengguna (`.txt`), sehingga belum mendukung sinkronisasi lintas perangkat (*cloud sync*).

---

## 👥 Tim Penyusun

Disusun untuk memenuhi Ujian Tengah Semester (UTS) Mata Kuliah **Pemrograman Visual**:

**DIVA USWATUN HASANAH | 250401010449**
**PRASTYA ARDHI RAMADHAN | 250401010498**
**SHANANDRA ALIVIA RUSDI | 250401010492**
**SHERLY DAMAYANTI | 250401010420**
