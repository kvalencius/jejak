using AbsensiSales.Core.Api;
using AbsensiSales.Core.Services;
using AbsensiSales.Mobile.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AbsensiSales.Mobile.ViewModels;

/// <summary>
/// Form kunjungan ke toko baru. Halaman tunggal: data toko (tanpa lat/long),
/// hasil kunjungan, verifikasi wajah, dan foto bersama toko. Setelah dikirim,
/// data menunggu persetujuan HR.
/// </summary>
public partial class FormKunjunganTokoBaruViewModel : ObservableObject
{
    private const int MaksPercobaan = 3;

    private readonly SessionService _session;
    private readonly ApiService _api;
    private readonly FaceService _face;
    private readonly NotificationService _notif;

    private string? _token;
    private byte[]? _foto;
    private double _skor;
    private int _percobaan;
    private bool _menyiapkanWajah;
    private bool _sudahKirim;

    public FormKunjunganTokoBaruViewModel(
        SessionService session,
        ApiService api,
        FaceService face,
        NotificationService notif)
    {
        _session = session;
        _api = api;
        _face = face;
        _notif = notif;
    }

    public string[] PilihanHasil { get; } =
    {
        "Penawaran produk",
        "Survey pasar",
        "Pengenalan produk",
        "Follow up",
        "Lainnya"
    };

    /* ---------- Data toko ---------- */

    [ObservableProperty]
    private string _namaToko = string.Empty;

    [ObservableProperty]
    private string _namaPemilik = string.Empty;

    [ObservableProperty]
    private string _alamat = string.Empty;

    [ObservableProperty]
    private string _hasilKunjungan = "Penawaran produk";

    [ObservableProperty]
    private string _hasilLainnya = string.Empty;

    [ObservableProperty]
    private string _catatan = string.Empty;

    public bool HasilLainnyaTerpilih =>
        string.Equals(HasilKunjungan, "Lainnya", StringComparison.OrdinalIgnoreCase);

    partial void OnHasilKunjunganChanged(string value) =>
        OnPropertyChanged(nameof(HasilLainnyaTerpilih));

    /* ---------- Verifikasi wajah ---------- */

    [ObservableProperty]
    private string _judulWajah = "Verifikasi wajah";

    [ObservableProperty]
    private string _pesanWajah = "Hadapkan wajah lurus ke kamera untuk verifikasi.";

    [ObservableProperty]
    private string _labelSkor = string.Empty;

    [ObservableProperty]
    private bool _terverifikasi;

    [ObservableProperty]
    private bool _perluDaftar;

    [ObservableProperty]
    private bool _modelTidakSiap;

    [ObservableProperty]
    private bool _sedangMemindai;

    public bool BisaPindai =>
        !PerluDaftar && !ModelTidakSiap && !string.IsNullOrWhiteSpace(_token)
        && !Terverifikasi && !SedangMemindai;

    partial void OnPerluDaftarChanged(bool value) => OnPropertyChanged(nameof(BisaPindai));
    partial void OnModelTidakSiapChanged(bool value) => OnPropertyChanged(nameof(BisaPindai));
    partial void OnTerverifikasiChanged(bool value) => OnPropertyChanged(nameof(BisaPindai));
    partial void OnSedangMemindaiChanged(bool value) => OnPropertyChanged(nameof(BisaPindai));

    /* ---------- Foto bersama toko ---------- */

    [ObservableProperty]
    private ImageSource? _pratinjauFoto;

    [ObservableProperty]
    private bool _adaFoto;

    /* ---------- Status simpan ---------- */

    [ObservableProperty]
    private bool _sedangMenyimpan;

    public async void OnAppearing()
    {
        if (_session.SalesAktif is null)
        {
            await Shell.Current.GoToAsync("//login");
            return;
        }

        if (_menyiapkanWajah)
        {
            return;
        }

        await SiapkanWajahAsync();
    }

    private async Task SiapkanWajahAsync()
    {
        _menyiapkanWajah = true;
        try
        {
            JudulWajah = "Memuat model wajah...";
            PesanWajah = "Proses pertama bisa memakan waktu beberapa detik.";

            if (!await _face.PastikanSiapAsync())
            {
                ModelTidakSiap = true;
                JudulWajah = "Model wajah belum tersedia";
                PesanWajah = _face.Pesan ?? "Model wajah tidak ditemukan di perangkat ini.";
                return;
            }

            ModelTidakSiap = false;

            JudulWajah = "Memeriksa data wajah...";
            PesanWajah = "Menghubungi server.";

            var status = await _api.GetStatusWajahAsync();
            if (!status.Sukses || status.Data is null)
            {
                JudulWajah = "Data wajah gagal dimuat";
                PesanWajah = status.Pesan;
                return;
            }

            if (!status.Data.Terdaftar || string.IsNullOrWhiteSpace(status.Data.FaceData))
            {
                PerluDaftar = true;
                JudulWajah = "Wajah belum terdaftar";
                PesanWajah = "Daftarkan wajah Anda dulu sebelum mencatat kunjungan toko baru.";
                return;
            }

            _token = status.Data.FaceData;
            if (_session.SalesAktif is { } sales)
            {
                sales.FaceData = _token;
            }

            PerluDaftar = false;
            OnPropertyChanged(nameof(BisaPindai));
            JudulWajah = "Siap memindai";
            PesanWajah = "Tekan Pindai wajah, lalu hadapkan wajah lurus ke kamera.";
        }
        finally
        {
            _menyiapkanWajah = false;
        }
    }

    [RelayCommand]
    private async Task PindaiAsync()
    {
        if (SedangMemindai || Terverifikasi)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(_token))
        {
            await _notif.ShowErrorAsync("Token wajah belum tersedia. Daftarkan wajah terlebih dahulu.");
            return;
        }

        SedangMemindai = true;
        try
        {
            var (foto, pesan) = await KameraFoto.AmbilAsync();
            if (foto is null)
            {
                JudulWajah = "Foto belum siap";
                PesanWajah = pesan ?? "Coba lagi.";
                await _notif.ShowInfoAsync(pesan ?? "Verifikasi dibatalkan.");
                return;
            }

            JudulWajah = "Membandingkan wajah...";
            PesanWajah = "Menghitung kemiripan dengan token tersimpan.";

            var hasil = await _face.VerifikasiAsync(foto, _token);
            LabelSkor = $"Kemiripan {hasil.Skor:P0} (batas {FaceScore.Threshold:P0})";

            if (hasil.Cocok)
            {
                Terverifikasi = true;
                _skor = hasil.Skor;
                JudulWajah = "Wajah terverifikasi";
                PesanWajah = hasil.Pesan;
                await _notif.ShowSuccessAsync("Wajah cocok.");
                return;
            }

            _percobaan++;
            JudulWajah = "Wajah tidak cocok";
            PesanWajah = _percobaan >= MaksPercobaan
                ? $"{hasil.Pesan} Sudah {_percobaan}x percobaan. Pastikan cahaya cukup dan hanya wajah Anda yang terlihat."
                : $"{hasil.Pesan} Sudah {_percobaan}x percobaan dari batas {MaksPercobaan}.";
            await _notif.ShowErrorAsync(hasil.Pesan);
        }
        finally
        {
            SedangMemindai = false;
        }
    }

    [RelayCommand]
    private async Task DaftarWajahAsync() =>
        await Shell.Current.GoToAsync("daftar-wajah?asal=toko-baru");

    [RelayCommand]
    private async Task AmbilFotoAsync()
    {
        var (foto, pesan) = await KameraFoto.AmbilAsync();
        if (foto is null)
        {
            await _notif.ShowInfoAsync(pesan ?? "Pengambilan foto dibatalkan.");
            return;
        }

        _foto = foto;
        PratinjauFoto = ImageSource.FromStream(() => new MemoryStream(foto));
        AdaFoto = true;
        await _notif.ShowSuccessAsync("Foto bersama toko siap.");
    }

    [RelayCommand]
    private async Task KirimAsync()
    {
        if (SedangMenyimpan || _sudahKirim)
        {
            return;
        }

        if (_session.SalesAktif is null)
        {
            await Shell.Current.GoToAsync("//login");
            return;
        }

        if (string.IsNullOrWhiteSpace(NamaToko))
        {
            await _notif.ShowErrorAsync("Nama toko wajib diisi.");
            return;
        }

        if (string.IsNullOrWhiteSpace(Alamat))
        {
            await _notif.ShowErrorAsync("Alamat toko wajib diisi.");
            return;
        }

        var hasilKunjungan = HasilLainnyaTerpilih ? HasilLainnya.Trim() : HasilKunjungan.Trim();
        if (string.IsNullOrWhiteSpace(hasilKunjungan))
        {
            await _notif.ShowErrorAsync("Hasil kunjungan wajib diisi.");
            return;
        }

        if (!Terverifikasi)
        {
            await _notif.ShowErrorAsync("Verifikasi wajah terlebih dahulu.");
            return;
        }

        if (_foto is null || _foto.Length == 0)
        {
            await _notif.ShowErrorAsync("Ambil foto bersama toko terlebih dahulu.");
            return;
        }

        SedangMenyimpan = true;
        try
        {
            var unggah = await _api.UploadFotoAsync(_foto);
            if (!unggah.Sukses || unggah.Data is null)
            {
                await _notif.ShowErrorAsync(unggah.Pesan);
                return;
            }

            var hasil = await _api.KirimKunjunganTokoBaruAsync(new KunjunganTokoBaruRequest
            {
                NamaToko = NamaToko.Trim(),
                NamaPemilik = string.IsNullOrWhiteSpace(NamaPemilik) ? null : NamaPemilik.Trim(),
                Alamat = Alamat.Trim(),
                HasilKunjungan = hasilKunjungan,
                Catatan = string.IsNullOrWhiteSpace(Catatan) ? null : Catatan.Trim(),
                FotoBukti = unggah.Data.File,
                SkorWajah = _skor
            });

            if (!hasil.Sukses)
            {
                await _notif.ShowErrorAsync(hasil.Pesan);
                return;
            }

            _sudahKirim = true;
            await _notif.ShowSuccessAsync("Kunjungan toko baru terkirim. Menunggu persetujuan HR.");
            await Task.Delay(600);
            await Shell.Current.GoToAsync("..");
        }
        finally
        {
            SedangMenyimpan = false;
        }
    }
}
