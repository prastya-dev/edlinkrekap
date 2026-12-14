Imports System
Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.Drawing
Imports System.IO
Imports System.Linq
Imports System.Net.Http
Imports System.Text.Json
Imports System.Windows.Forms

' =====================================================================
' BAGIAN 1: TIPE ENUMERATION (Syarat Wajib Soal UTS)
' Digunakan untuk mengelompokkan jenis item dari API
' =====================================================================
Public Enum KategoriItem
    MATERI
    TUGAS
    QUIZ
End Enum

Public Class Form1
    Inherits Form

    ' =====================================================================
    ' BAGIAN 2: KONSTANTA & VARIABEL (Syarat Wajib Soal UTS)
    ' =====================================================================
    Private Const API_URL_UTAMA As String = "https://edlinkrekap.dhyy.cloud/rekap"
    Private Const FILE_CEKLIS As String = "ceklis_tersimpan.txt"
    Private Const FILE_CATATAN As String = "catatan_matkul.txt"
    Private Const PERSEN_MAKSIMAL As Integer = 100
    Private Const JUMLAH_SESI_KULIAH As Integer = 16

    Private sesiSekarang As Integer = 0
    Private semuaCheckBox As New List(Of CheckBox)()
    Private daftarIdSelesai As New HashSet(Of Integer)()
    Private catatanMatkul As New Dictionary(Of String, String)()

    ' Kontrol Antarmuka (Common & Container Controls)
    Private menuUtama As MenuStrip
    Private pnlHeader As Panel
    Private cmbSesi As ComboBox
    Private btnMuatData As Button
    Private btnCatatan As Button
    Private pbProgres As ProgressBar
    Private lblInfoProgres As Label
    Private flpKartuMatkul As FlowLayoutPanel

    Public Sub New()
        SiapkanTampilan()
        MuatFilePenyimpanan()
        ' Saat aplikasi dibuka, langsung ambil SESI TERBARU (tanpa ?sesi=)
        AmbilDataDariApi("")
    End Sub

    ' =====================================================================
    ' BAGIAN 3: PEMETAAN UI SEDERHANA (Common Controls & Container Controls)
    ' =====================================================================
    Private Sub SiapkanTampilan()
        ' Deteksi monitor tempat pointer berada -> atur ukuran 90% lebar & tinggi layar
        Dim layarPointer As Screen = Screen.FromPoint(Cursor.Position)
        Dim areaKerja As Rectangle = layarPointer.WorkingArea
        Dim lebarWindow As Integer = CInt(areaKerja.Width * 0.9)
        Dim tinggiWindow As Integer = CInt(areaKerja.Height * 0.9)

        Me.Text = "EduTrack Marker - Pelacak Materi Kuliah Realtime"
        Me.AutoScaleMode = AutoScaleMode.Dpi
        Me.StartPosition = FormStartPosition.Manual
        Me.Size = New Size(lebarWindow, tinggiWindow)
        Me.Location = New Point(
            areaKerja.Left + (areaKerja.Width - lebarWindow) \ 2,
            areaKerja.Top + (areaKerja.Height - tinggiWindow) \ 2
        )
        Me.BackColor = Color.FromArgb(241, 245, 249)
        Me.Font = New Font("Segoe UI", 9.5F)

        ' 1. MenuStrip (Syarat: Menu Events)
        menuUtama = New MenuStrip() With {.BackColor = Color.White}

        Dim menuFile As New ToolStripMenuItem("File")
        menuFile.DropDownItems.Add("Muat Sesi Terbaru", Nothing, Sub(s, e)
                                                                     cmbSesi.SelectedIndex = 0
                                                                     AmbilDataDariApi("")
                                                                 End Sub)
        menuFile.DropDownItems.Add("Reset Semua Ceklis", Nothing, AddressOf MenuReset_Click)
        menuFile.DropDownItems.Add("Keluar", Nothing, Sub(s, e) Me.Close())

        Dim menuFilter As New ToolStripMenuItem("Filter Tampilan")
        menuFilter.DropDownItems.Add("Tampilkan Semua", Nothing, Sub(s, e) FilterKartu("SEMUA"))
        menuFilter.DropDownItems.Add("Hanya TUGAS & QUIZ", Nothing, Sub(s, e) FilterKartu("TUGAS_QUIZ"))
        menuFilter.DropDownItems.Add("Hanya Belum Selesai", Nothing, Sub(s, e) FilterKartu("BELUM"))

        Dim menuTentang As New ToolStripMenuItem("Tentang")
        menuTentang.DropDownItems.Add("Info Kelompok", Nothing, AddressOf MenuTentang_Click)

        menuUtama.Items.AddRange(New ToolStripItem() {menuFile, menuFilter, menuTentang})
        Me.MainMenuStrip = menuUtama
        Me.Controls.Add(menuUtama)

        ' 2. Panel Header (Syarat: Container Control)
        pnlHeader = New Panel() With {
            .Dock = DockStyle.Top,
            .AutoSize = True,
            .AutoSizeMode = AutoSizeMode.GrowAndShrink,
            .BackColor = Color.White,
            .Padding = New Padding(20, 12, 20, 14)
        }
        Me.Controls.Add(pnlHeader)
        pnlHeader.BringToFront()

        ' Baris Atas memakai FlowLayoutPanel mendatar agar elemen otomatis berjajar rapi
        Dim flpBarisAtas As New FlowLayoutPanel() With {
            .Dock = DockStyle.Top,
            .AutoSize = True,
            .AutoSizeMode = AutoSizeMode.GrowAndShrink,
            .FlowDirection = FlowDirection.LeftToRight,
            .WrapContents = True,
            .Margin = New Padding(0)
        }

        Dim lblJudul As New Label() With {
            .Text = "MARKER KELAS IF 104- Pilih Sesi Kuliah:",
            .AutoSize = True,
            .Font = New Font("Segoe UI", 9.5F, FontStyle.Bold),
            .Margin = New Padding(0, 7, 10, 6)
        }

        ' ComboBox Dropdown Sesi Terbaru + Sesi 1 s.d. Sesi 16 (Common Control)
        cmbSesi = New ComboBox() With {
            .Width = 150,
            .DropDownStyle = ComboBoxStyle.DropDownList,
            .Margin = New Padding(0, 4, 10, 6)
        }
        cmbSesi.Items.Add("Sesi Terbaru")
        For i As Integer = 1 To JUMLAH_SESI_KULIAH
            cmbSesi.Items.Add($"Sesi {i}")
        Next
        cmbSesi.SelectedIndex = 0
        AddHandler cmbSesi.SelectedIndexChanged, Sub(s, e) AmbilDataDariApi(AmbilParameterSesiTerpilih())

        ' 3. Button Controls (Syarat: Button Events)
        btnMuatData = New Button() With {
            .Text = "Muat Data",
            .AutoSize = True,
            .Padding = New Padding(12, 4, 12, 4),
            .BackColor = Color.FromArgb(37, 99, 235),
            .ForeColor = Color.White,
            .FlatStyle = FlatStyle.Flat,
            .Cursor = Cursors.Hand,
            .Margin = New Padding(0, 1, 10, 6)
        }
        btnMuatData.FlatAppearance.BorderSize = 0
        AddHandler btnMuatData.Click, Sub(s, e) AmbilDataDariApi(AmbilParameterSesiTerpilih())

        btnCatatan = New Button() With {
            .Text = "Tulis Catatan Matkul",
            .AutoSize = True,
            .Padding = New Padding(12, 4, 12, 4),
            .BackColor = Color.FromArgb(16, 185, 129),
            .ForeColor = Color.White,
            .FlatStyle = FlatStyle.Flat,
            .Cursor = Cursors.Hand,
            .Margin = New Padding(0, 1, 0, 6)
        }
        btnCatatan.FlatAppearance.BorderSize = 0
        AddHandler btnCatatan.Click, AddressOf BtnCatatan_Click

        flpBarisAtas.Controls.AddRange(New Control() {lblJudul, cmbSesi, btnMuatData, btnCatatan})

        pbProgres = New ProgressBar() With {
            .Dock = DockStyle.Top,
            .Height = 22,
            .Maximum = PERSEN_MAKSIMAL
        }

        Dim pnlSpasiProgress As New Panel() With {
            .Dock = DockStyle.Top,
            .Height = 8
        }

        lblInfoProgres = New Label() With {
            .Text = "Memuat data dari server...",
            .Dock = DockStyle.Top,
            .AutoSize = True,
            .Padding = New Padding(0, 6, 0, 0),
            .Font = New Font("Segoe UI", 9.5F, FontStyle.Bold)
        }

        ' Urutan Add dari bawah ke atas karena menggunakan DockStyle.Top
        pnlHeader.Controls.Add(lblInfoProgres)
        pnlHeader.Controls.Add(pbProgres)
        pnlHeader.Controls.Add(pnlSpasiProgress)
        pnlHeader.Controls.Add(flpBarisAtas)

        ' 4. FlowLayoutPanel (Susun kartu vertikal dari atas ke bawah, masing-masing full kesamping)
        flpKartuMatkul = New FlowLayoutPanel() With {
            .Dock = DockStyle.Fill,
            .AutoScroll = True,
            .FlowDirection = FlowDirection.TopDown,
            .WrapContents = False,
            .Padding = New Padding(20, 15, 20, 20),
            .BackColor = Color.FromArgb(241, 245, 249)
        }
        Me.Controls.Add(flpKartuMatkul)
        flpKartuMatkul.BringToFront()

        AddHandler flpKartuMatkul.Resize, Sub(s, e) SesuaikanLebarSemuaKartu()
    End Sub

    Private Function AmbilParameterSesiTerpilih() As String
        ' Index 0 = "Sesi Terbaru" -> kembalikan string kosong agar hit URL tanpa ?sesi=
        If cmbSesi.SelectedIndex <= 0 Then Return ""
        Return cmbSesi.SelectedIndex.ToString()
    End Function

    Private Function HitungLebarKartuFull() As Integer
        Dim ruangScrollbar As Integer = SystemInformation.VerticalScrollBarWidth + 8
        Return Math.Max(400, flpKartuMatkul.ClientSize.Width - flpKartuMatkul.Padding.Horizontal - ruangScrollbar)
    End Function

    Private Sub SesuaikanLebarSemuaKartu()
        Dim lebarFull As Integer = HitungLebarKartuFull()
        For Each kartu As GroupBox In flpKartuMatkul.Controls.OfType(Of GroupBox)()
            kartu.Width = lebarFull
            For Each chk As CheckBox In kartu.Controls.OfType(Of CheckBox)()
                chk.MaximumSize = New Size(lebarFull - 40, 0)
            Next
        Next
    End Sub

    ' =====================================================================
    ' BAGIAN 4: MENGAMBIL DATA JSON DARI API
    ' =====================================================================
    Private Async Sub AmbilDataDariApi(inputSesi As String)
        btnMuatData.Enabled = False
        cmbSesi.Enabled = False
        btnMuatData.Text = "Memuat..."

        Dim urlTujuan As String = API_URL_UTAMA
        If Not String.IsNullOrEmpty(inputSesi) Then
            urlTujuan &= "?sesi=" & inputSesi
        End If

        Try
            Using client As New HttpClient()
                Dim jsonString As String = Await client.GetStringAsync(urlTujuan)
                Dim opsiJson As New JsonSerializerOptions With {.PropertyNameCaseInsensitive = True}
                Dim hasilApi As RekapApiResponse = JsonSerializer.Deserialize(Of RekapApiResponse)(jsonString, opsiJson)

                If hasilApi IsNot Nothing AndAlso hasilApi.Items IsNot Nothing Then
                    sesiSekarang = hasilApi.Sesi
                    TampilkanKartuPerMatkul(hasilApi.Items)
                End If
            End Using
        Catch ex As Exception
            MessageBox.Show("Gagal mengambil data dari server: " & ex.Message,
                            "Koneksi Bermasalah", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            btnMuatData.Enabled = True
            cmbSesi.Enabled = True
            btnMuatData.Text = "Muat Data"
        End Try
    End Sub

    Private Sub TampilkanKartuPerMatkul(daftarItem As List(Of ItemKuliah))
        flpKartuMatkul.SuspendLayout()
        flpKartuMatkul.Controls.Clear()
        semuaCheckBox.Clear()

        Dim lebarFull As Integer = HitungLebarKartuFull()
        Dim grupPerKelas = daftarItem.GroupBy(Function(item) item.Kelas)

        For Each grup In grupPerKelas
            Dim namaMatkul As String = grup.Key

            ' Container Control: GroupBox lebar penuh kesamping
            Dim kartu As New GroupBox() With {
                .Text = "  " & namaMatkul & "  ",
                .Width = lebarFull,
                .BackColor = Color.White,
                .Font = New Font("Segoe UI", 10.0F, FontStyle.Bold),
                .ForeColor = Color.FromArgb(30, 58, 138),
                .Margin = New Padding(0, 0, 0, 14)
            }

            ' Margin atas 38px agar judul kelas tidak bentrok dengan item materi pertama
            Dim posisiY As Integer = 38
            For Each item In grup
                Dim kategori As KategoriItem = KategoriItem.MATERI
                If item.Tipe = "TUGAS" Then kategori = KategoriItem.TUGAS
                If item.Tipe = "QUIZ" Then kategori = KategoriItem.QUIZ

                Dim chk As New CheckBox() With {
                    .Text = $"[{kategori}] {item.Judul}",
                    .Tag = New DataItemTag With {.Id = item.Id, .Kategori = kategori},
                    .Location = New Point(16, posisiY),
                    .AutoSize = True,
                    .MaximumSize = New Size(lebarFull - 40, 0),
                    .Font = New Font("Segoe UI", 9.5F, FontStyle.Regular),
                    .ForeColor = AmbilWarnaEnum(kategori),
                    .Checked = daftarIdSelesai.Contains(item.Id)
                }

                AddHandler chk.CheckedChanged, AddressOf SaatCheckBoxBerubah

                kartu.Controls.Add(chk)
                semuaCheckBox.Add(chk)
                posisiY += chk.PreferredSize.Height + 8
            Next

            ' Label catatan di bagian bawah kartu
            Dim adaCatatan As Boolean = catatanMatkul.ContainsKey(namaMatkul) AndAlso Not String.IsNullOrWhiteSpace(catatanMatkul(namaMatkul))
            Dim lblCat As New Label() With {
                .Name = "lblCatatan",
                .Location = New Point(16, posisiY + 2),
                .AutoSize = True,
                .MaximumSize = New Size(lebarFull - 40, 0),
                .Font = New Font("Segoe UI", 8.5F, FontStyle.Italic),
                .ForeColor = Color.DimGray,
                .Text = If(adaCatatan, "Catatan: " & catatanMatkul(namaMatkul), ""),
                .Visible = adaCatatan
            }
            kartu.Controls.Add(lblCat)

            ' Tinggi kartu menyesuaikan otomatis dengan jumlah isi di dalamnya
            kartu.Height = If(adaCatatan, lblCat.Bottom + 14, posisiY + 10)
            flpKartuMatkul.Controls.Add(kartu)
        Next

        flpKartuMatkul.ResumeLayout()
        HitungProgresBelajar()
    End Sub

    Private Function AmbilWarnaEnum(kategori As KategoriItem) As Color
        Select Case kategori
            Case KategoriItem.TUGAS
                Return Color.Crimson
            Case KategoriItem.QUIZ
                Return Color.DarkOrange
            Case Else
                Return Color.FromArgb(30, 41, 59)
        End Select
    End Function

    ' =====================================================================
    ' BAGIAN 5: OPERATOR ARITMATIKA & SIMPAN CEKLIS OTOMATIS
    ' =====================================================================
    Private Sub SaatCheckBoxBerubah(sender As Object, e As EventArgs)
        Dim chk As CheckBox = DirectCast(sender, CheckBox)
        Dim info As DataItemTag = DirectCast(chk.Tag, DataItemTag)

        If chk.Checked Then
            daftarIdSelesai.Add(info.Id)
        Else
            daftarIdSelesai.Remove(info.Id)
        End If

        SimpanKeFileTxt()
        HitungProgresBelajar()
    End Sub

    Private Sub HitungProgresBelajar()
        Dim totalItem As Integer = semuaCheckBox.Count
        Dim jumlahSelesai As Integer = semuaCheckBox.Where(Function(c) c.Checked).Count()
        Dim sisaBelumSelesai As Integer = totalItem - jumlahSelesai

        Dim persentase As Double = 0
        If totalItem > 0 Then
            persentase = (CDbl(jumlahSelesai) / totalItem) * PERSEN_MAKSIMAL
        End If

        pbProgres.Value = CInt(Math.Round(persentase))
        lblInfoProgres.Text = $"Sesi #{sesiSekarang}   |   Selesai: {jumlahSelesai} dari {totalItem} item   |   Sisa: {sisaBelumSelesai}   |   Progres: {persentase:F1}%"

        If totalItem > 0 AndAlso jumlahSelesai = totalItem Then
            MessageBox.Show($"Selamat! Semua materi, tugas, dan quiz di Sesi {sesiSekarang} sudah selesai 100%!",
                            "Target Tercapai", MessageBoxButtons.OK, MessageBoxIcon.Information)
        End If
    End Sub

    ' =====================================================================
    ' BAGIAN 6: BACA & TULIS FILE TXT (Penyimpanan Ceklis & Catatan)
    ' =====================================================================
    Private Sub SimpanKeFileTxt()
        Dim barisId As IEnumerable(Of String) = daftarIdSelesai.Select(Function(id) id.ToString())
        File.WriteAllLines(FILE_CEKLIS, barisId)

        Dim barisCatatan As IEnumerable(Of String) = catatanMatkul.Select(Function(kv) $"{kv.Key}|{kv.Value}")
        File.WriteAllLines(FILE_CATATAN, barisCatatan)
    End Sub

    Private Sub MuatFilePenyimpanan()
        If File.Exists(FILE_CEKLIS) Then
            For Each baris As String In File.ReadAllLines(FILE_CEKLIS)
                Dim idAngka As Integer
                If Integer.TryParse(baris.Trim(), idAngka) Then
                    daftarIdSelesai.Add(idAngka)
                End If
            Next
        End If

        If File.Exists(FILE_CATATAN) Then
            For Each baris As String In File.ReadAllLines(FILE_CATATAN)
                Dim bagian As String() = baris.Split("|"c)
                If bagian.Length = 2 AndAlso Not String.IsNullOrWhiteSpace(bagian(1)) Then
                    catatanMatkul(bagian(0)) = bagian(1)
                End If
            Next
        End If
    End Sub

    ' =====================================================================
    ' BAGIAN 7: FITUR FILTER, RESET, & CUSTOM DIALOG
    ' =====================================================================
    Private Sub FilterKartu(mode As String)
        For Each kartu As GroupBox In flpKartuMatkul.Controls.OfType(Of GroupBox)()
            Dim jumlahTampil As Integer = 0
            Dim posisiY As Integer = 38

            For Each chk As CheckBox In kartu.Controls.OfType(Of CheckBox)()
                Dim info As DataItemTag = DirectCast(chk.Tag, DataItemTag)
                Dim tampil As Boolean = True

                If mode = "TUGAS_QUIZ" Then
                    tampil = (info.Kategori = KategoriItem.TUGAS OrElse info.Kategori = KategoriItem.QUIZ)
                ElseIf mode = "BELUM" Then
                    tampil = Not chk.Checked
                End If

                chk.Visible = tampil
                If tampil Then
                    chk.Location = New Point(16, posisiY)
                    posisiY += chk.PreferredSize.Height + 8
                    jumlahTampil += 1
                End If
            Next

            Dim lblCat As Label = TryCast(kartu.Controls("lblCatatan"), Label)
            If lblCat IsNot Nothing AndAlso lblCat.Visible Then
                lblCat.Location = New Point(16, posisiY + 2)
                kartu.Height = lblCat.Bottom + 14
            Else
                kartu.Height = posisiY + 10
            End If

            kartu.Visible = (jumlahTampil > 0)
        Next
    End Sub

    Private Sub MenuReset_Click(sender As Object, e As EventArgs)
        Dim konfirmasi As DialogResult = MessageBox.Show(
            "Reset semua centang pada sesi ini?", "Konfirmasi Reset", MessageBoxButtons.YesNo, MessageBoxIcon.Question)

        If konfirmasi = DialogResult.Yes Then
            For Each chk As CheckBox In semuaCheckBox
                chk.Checked = False
            Next
        End If
    End Sub

    Private Sub BtnCatatan_Click(sender As Object, e As EventArgs)
        Dim daftarMatkul As List(Of String) = flpKartuMatkul.Controls.OfType(Of GroupBox)().Select(Function(g) g.Text.Trim()).ToList()
        If daftarMatkul.Count = 0 Then Return

        Using dialog As New FormCatatanCustomDialog(daftarMatkul, catatanMatkul)
            If dialog.ShowDialog() = DialogResult.OK Then
                catatanMatkul(dialog.MatkulTerpilih) = dialog.CatatanInput
                SimpanKeFileTxt()

                For Each kartu As GroupBox In flpKartuMatkul.Controls.OfType(Of GroupBox)()
                    If kartu.Text.Trim() = dialog.MatkulTerpilih Then
                        Dim lblCat As Label = DirectCast(kartu.Controls("lblCatatan"), Label)
                        Dim isiBaru As String = dialog.CatatanInput
                        lblCat.Text = If(Not String.IsNullOrWhiteSpace(isiBaru), "Catatan: " & isiBaru, "")
                        lblCat.Visible = Not String.IsNullOrWhiteSpace(isiBaru)

                        Dim lastChk As CheckBox = kartu.Controls.OfType(Of CheckBox)().Where(Function(c) c.Visible).LastOrDefault()
                        Dim bawahItem As Integer = If(lastChk IsNot Nothing, lastChk.Bottom + 8, 38)
                        lblCat.Location = New Point(16, bawahItem + 2)
                        kartu.Height = If(lblCat.Visible, lblCat.Bottom + 14, bawahItem + 10)
                    End If
                Next

                MessageBox.Show("Catatan berhasil disimpan!", "Sukses", MessageBoxButtons.OK, MessageBoxIcon.Information)
            End If
        End Using
    End Sub

    Private Sub MenuTentang_Click(sender As Object, e As EventArgs)
        MessageBox.Show("EduTrack Marker v1.0" & vbCrLf &
                        "Studi Kasus: E-Education" & vbCrLf & vbCrLf &
                        "Anggota Kelompok:" & vbCrLf &
                        "1. PRASTYA ARDHI RAMADHAN | 250401010498" & vbCrLf &
                        "2. DIVA USWATUN HASANAH | 250401010449" & vbCrLf &
                        "3. SHANANDRA ALIVIA RUSDI | 250401010492" & vbCrLf &
                        "4. SHERLY DAMAYANTI | 250401010420", "Tentang Aplikasi", MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub
End Class

' =====================================================================
' CLASS PENDUKUNG JSON & CUSTOM DIALOG
' =====================================================================
Public Class RekapApiResponse
    Public Property Sesi As Integer
    Public Property Items As List(Of ItemKuliah)
End Class

Public Class ItemKuliah
    Public Property Kelas As String
    Public Property Tipe As String
    Public Property Judul As String
    Public Property Id As Integer
End Class

Public Class DataItemTag
    Public Property Id As Integer
    Public Property Kategori As KategoriItem
End Class

Public Class FormCatatanCustomDialog
    Inherits Form

    <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property MatkulTerpilih As String = ""

    <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property CatatanInput As String = ""

    Private cmbMatkul As ComboBox
    Private txtCatatan As TextBox

    Public Sub New(daftarMatkul As List(Of String), catatanLama As Dictionary(Of String, String))
        Me.Text = "Catatan Mata Kuliah"
        Me.AutoScaleMode = AutoScaleMode.Dpi
        Me.ClientSize = New Size(420, 225)
        Me.FormBorderStyle = FormBorderStyle.FixedDialog
        Me.StartPosition = FormStartPosition.CenterParent
        Me.MaximizeBox = False
        Me.MinimizeBox = False

        Dim lbl1 As New Label() With {.Text = "Pilih Mata Kuliah:", .Location = New Point(20, 15), .AutoSize = True}
        cmbMatkul = New ComboBox() With {.Location = New Point(20, 38), .Width = 380, .DropDownStyle = ComboBoxStyle.DropDownList}
        cmbMatkul.Items.AddRange(daftarMatkul.ToArray())

        Dim lbl2 As New Label() With {.Text = "Catatan / Target:", .Location = New Point(20, 75), .AutoSize = True}
        txtCatatan = New TextBox() With {.Location = New Point(20, 98), .Width = 380, .Height = 58, .Multiline = True}

        AddHandler cmbMatkul.SelectedIndexChanged, Sub(s, e)
                                                       Dim m As String = cmbMatkul.SelectedItem.ToString()
                                                       txtCatatan.Text = If(catatanLama.ContainsKey(m), catatanLama(m), "")
                                                   End Sub
        If cmbMatkul.Items.Count > 0 Then cmbMatkul.SelectedIndex = 0

        Dim btnSimpan As New Button() With {.Text = "Simpan", .Location = New Point(210, 172), .AutoSize = True, .Padding = New Padding(12, 3, 12, 3)}
        AddHandler btnSimpan.Click, Sub(s, e)
                                        MatkulTerpilih = cmbMatkul.SelectedItem.ToString()
                                        CatatanInput = txtCatatan.Text.Replace("|", "-").Trim()
                                        Me.DialogResult = DialogResult.OK
                                        Me.Close()
                                    End Sub

        Dim btnBatal As New Button() With {.Text = "Batal", .Location = New Point(310, 172), .AutoSize = True, .Padding = New Padding(12, 3, 12, 3)}
        AddHandler btnBatal.Click, Sub(s, e)
                                       Me.DialogResult = DialogResult.Cancel
                                       Me.Close()
                                   End Sub

        Me.Controls.AddRange(New Control() {lbl1, cmbMatkul, lbl2, txtCatatan, btnSimpan, btnBatal})
    End Sub
End Class
