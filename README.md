<p align="left">
  <img src="assets/openctt.png" alt="OpenCTT Logo" width="72" />
</p>

# OpenCTT — Aplikasi Analisis Butir Soal Gratis & Open Source

**OpenCTT** adalah perangkat lunak desktop Windows **gratis, open source (MIT), 100% offline, dan ringan (~140 KB, single `.exe`)** untuk analisis butir soal dan psikometri tes objektif berbasis *Classical Test Theory* (CTT).

> Tanpa perlu install R, Python, Java, atau dependensi tambahan. Langsung berjalan native di Windows 10/11 menggunakan .NET Framework bawaan Windows.

---

## Fitur Utama

### Input Data Fleksibel (Drag & Drop atau Browse)
- **Format Header Klasik 4 Baris (`.ods`, `.xlsx`, `.csv`, `.txt`):** Otomatis membaca struktur header 4 baris (`044 O N 04`, kunci jawaban huruf `A–E` atau angka `1–5`, jumlah opsi `2–9`, status skor `Y/N`, serta data peserta), termasuk dukungan langsung **`.ods` (LibreOffice Calc)**, **`Omit` (`O`)**, dan **`Not Admin` (`N`)**.
- **Pilihan Ganda (Excel / CSV):** Otomatis mendeteksi baris `KUNCI`/`KEY`, atau input/upload file kunci terpisah.
- **Skor Biner (`0`/`1`):** Untuk data yang sudah diskor sebelumnya.
- **Copy-Paste Langsung** dari Microsoft Excel, LibreOffice Calc, atau Notepad.

### Pilihan Mode Rumus CTT
1. **Klasik CTT *(default)*:** Uncorrected Point-Biserial (`RIT`), varians/SD populasi, `Skew`, `Kurtosis`, dan *Ability Grouping 27%* berbasis cutoff skor (termasuk nilai seri).
2. **Klasik CTT Terkoreksi:** Corrected Point-Biserial (`R-pbis`), Biserial (`R-bis`), KR-20 klasik, `Alpha w/o`, Split-Half & Spearman-Brown.
3. **Standar CTT Modern (R / SPSS / jamovi):** Konsisten varians sampel ($N-1$) dan *corrected item-total correlation*.

### Output & Visualisasi Lengkap
- **Laporan Teks Klasik (`.txt`):** Format tabel monospace rapi (*Analysis Summary*, *Item & Alternative Statistics* dengan peringatan otomatis `CHECK THE KEY`, *Scale Statistics*, dan *Score Distribution Table* beserta histogram ASCII).
- **Export Excel (`.xlsx`)** native OOXML multi-sheet (*Ringkasan Tes*, *Analisis Butir Soal*, *Option Statistics*, *Distribusi Frekuensi*, *Skor Peserta*).
- **Export Input Header Klasik (`.txt`)**: Konversi cepat `.ods` / `.xlsx` menjadi file teks input 4 baris.
- **Simulasi Edit Kunci Live:** Ubah kolom **Kunci** langsung di tabel hasil untuk melihat perubahan statistik secara real-time.
- **Grafik Native (GDI+):** Peta *Tingkat Kesukaran vs Daya Pembeda (DD-Plot)*, *Histogram Skor Total*, dan *Quantile Plot 5 Kelompok (0–100%)*.

---

## Struktur Proyek

```text
├── dist/
│   └── OpenCTT.exe                  # Aplikasi native Windows siap pakai (~140 KB)
├── src/
│   ├── Program.cs                   # Entry point & --self-test CLI
│   ├── MainForm.cs                  # Antarmuka Windows Forms (6 tab)
│   ├── Models.cs                    # Struktur data & konfigurasi
│   ├── FileParsers.cs               # Parser .ods, .xlsx, .csv, & .txt header klasik
│   ├── PsychometricEngine.cs        # Engine statistik CTT (Klasik / Terkoreksi / Modern)
│   ├── Exporters.cs                 # Export Laporan Teks (.txt), Input (.txt), .xlsx, .csv
│   └── ChartControls.cs             # Grafik GDI+ (DD-Plot, Histogram, Quantile Plot)
├── web/
│   └── openctt.html                 # Versi alternatif berbasis browser (1 file HTML offline)
├── samples/
│   ├── contoh-format-klasik.txt     # Contoh data format header 4 baris (10 soal x 40 peserta)
│   ├── contoh-pilihan-ganda.csv     # Contoh data pilihan ganda (20 soal x 60 peserta)
│   └── contoh-biner.csv             # Contoh data skor biner 0/1 (15 soal x 60 peserta)
├── build.bat                        # Script compile 1-klik pakai csc.exe bawaan Windows
├── OpenCTT.csproj                   # Project file (Visual Studio / MSBuild)
└── .github/workflows/build-release.yml
```

---

## Cara Menggunakan

1. Jalankan **`dist/OpenCTT.exe`** (tidak perlu instalasi).
2. Di tab **1. Files & Input**, pilih file `.ods` / `.xlsx` / `.csv` / `.txt` (atau seret/drag-and-drop file ke jendela aplikasi).
3. Klik **`Run Analisis Butir Soal`**.
4. Lihat hasil di tab **Ringkasan & Butir Soal**, **Laporan Teks Klasik**, **Option Statistics & Quantile Plot**, atau **Grafik**.
5. Simpan laporan via tombol **Output Teks (.txt)** atau **Export Excel (.xlsx)**.

---

## Cara Build Sendiri (Dari Source)

Cukup jalankan `build.bat` di Windows (menggunakan `csc.exe` .NET Framework 4.x bawaan Windows):

```bat
build.bat
```

File hasil kompilasi akan muncul di `dist\OpenCTT.exe`.

---

## Kompatibilitas Format & Disclaimer

- **OpenCTT** dikembangkan sepenuhnya secara independen dari nol (*clean-room implementation*) menggunakan rumus matematika dan statistik publik *Classical Test Theory* (CTT).
- Proyek ini **tidak menggunakan source code, biner, maupun aset** milik perangkat lunak komersial mana pun.
- Dukungan format input header 4 baris dan struktur laporan teks klasik disediakan semata-mata untuk kemudahan interoperabilitas dan migrasi data bagi pengguna yang sebelumnya terbiasa bekerja dengan format file teks analisis butir soal klasik (seperti format file input/output **ITEMAN®**). Seluruh merek dagang yang disebutkan merupakan milik pemegang haknya masing-masing; OpenCTT tidak berafiliasi dengan maupun didukung oleh Assessment Systems Corporation.

---

## Lisensi

Dirilis di bawah lisensi **MIT** — lihat file [LICENSE](LICENSE).
