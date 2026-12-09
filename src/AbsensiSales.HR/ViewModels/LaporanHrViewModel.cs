using System.Collections.ObjectModel;
using System.Text;
using AbsensiSales.Core.Api;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Graphics;

namespace AbsensiSales.HR.ViewModels;

public partial class LaporanHrViewModel : ObservableObject
{
    private readonly ApiService _api;
    private readonly Services.HrNavigationService _nav;
    private readonly List<KunjunganDto> _semua = new();
    private readonly List<KunjunganTabelItem> _terfilter = new();

    public LaporanHrViewModel(ApiService api, Services.HrNavigationService nav)
    {
        _api = api;
        _nav = nav;
        Paginasi.Berubah += (_, _) => TampilkanHalaman();
    }

    // ---- Tabel dinamis ----

    public IReadOnlyList<TabelKolom> KolomKunjungan { get; } = new[]
    {
        new TabelKolom { Nama = "Sales", Lebar = 170 },
        new TabelKolom { Nama = "Toko", Lebar = 170 },
        new TabelKolom { Nama = "Abs. awal", Lebar = 85 },
        new TabelKolom { Nama = "Catat", Lebar = 85 },
        new TabelKolom { Nama = "Lokasi GPS", Lebar = 160 },
        new TabelKolom { Nama = "Foto", Lebar = 130 },
        new TabelKolom { Nama = "Status", Lebar = 110 }
    };

    [ObservableProperty]
    private IReadOnlyList<TabelBaris> _barisKunjungan = Array.Empty<TabelBaris>();

    public Paginasi Paginasi { get; } = new(7);

    [ObservableProperty]
    private string _judulTanggal = string.Empty;

    [ObservableProperty]
    private string _salesHadir = "0 / 0";

    [ObservableProperty]
    private string _totalKunjungan = "0";

    [ObservableProperty]
    private string _berhasilTersimpan = "0";

    [ObservableProperty]
    private string _perluTindakLanjut = "0";

    [ObservableProperty]
    private string _jumlahHasil = string.Empty;

    [ObservableProperty]
    private string _filterStatus = "Semua status";

    public string[] PilihanStatus { get; } =
        { "Semua status", "Valid", "Pending", "Invalid" };

    [ObservableProperty]
    private KunjunganTabelItem? _kunjunganTerpilih;

    [ObservableProperty]
    private bool _isDetailTerbuka;

    [ObservableProperty]
    private string _pesanError = string.Empty;

    [ObservableProperty]
    private bool _adaError;

    /* ---------- Pratinjau foto ---------- */

    [ObservableProperty]
    private bool _isPreviewFotoTerbuka;

    [ObservableProperty]
    private string? _fotoPreviewUrl;

    [ObservableProperty]
    private string _judulPreviewFoto = string.Empty;

    public async Task MuatAsync()
    {
        var sekarang = DateTime.Now;
        var periode = sekarang.ToString("yyyy-MM");
        var tanggal = sekarang.ToString("yyyy-MM-dd");
        JudulTanggal = ApiMapper.TanggalPanjang(sekarang);

        var hasilLaporan = await _api.GetLaporanKunjunganAsync(periode, tanggal);
        var hasilSales = await _api.GetSalesAdminAsync();

        var pesan = new List<string>();
        if (!hasilLaporan.Sukses) pesan.Add(hasilLaporan.Pesan);
        if (!hasilSales.Sukses) pesan.Add(hasilSales.Pesan);
        PesanError = string.Join(" ", pesan.Distinct());
        AdaError = PesanError.Length > 0;

        _semua.Clear();
        if (hasilLaporan.Data is not null)
        {
            _semua.AddRange(hasilLaporan.Data.Items);
        }

        var daftarSales = hasilSales.Data ?? new List<SalesAdminDto>();
        int hadir = _semua.Select(kunjungan => kunjungan.IdSales).Distinct().Count();

        SalesHadir = $"{hadir} / {daftarSales.Count}";
        TotalKunjungan = _semua.Count.ToString();
        BerhasilTersimpan = _semua.Count(k => k.StatusVerifikasi == "Valid").ToString();
        PerluTindakLanjut = _semua.Count(k => k.StatusVerifikasi != "Valid").ToString();

        TerapkanFilter();
    }

    partial void OnFilterStatusChanged(string value) => TerapkanFilter();

    private void TerapkanFilter()
    {
        var hasil = FilterStatus switch
        {
            "Valid" => _semua.Where(k => k.StatusVerifikasi == "Valid"),
            "Pending" => _semua.Where(k => k.StatusVerifikasi == "Pending"),
            "Invalid" => _semua.Where(k => k.StatusVerifikasi == "Invalid"),
            _ => _semua
        };

        _terfilter.Clear();
        foreach (var kunjungan in hasil
                     .OrderByDescending(k => ApiMapper.Waktu(k.WaktuCheckin)))
        {
            _terfilter.Add(new KunjunganTabelItem
            {
                Id = kunjungan.IdKunjungan,
                NamaSales = string.IsNullOrWhiteSpace(kunjungan.NamaSales)
                    ? "-"
                    : kunjungan.NamaSales!,
                Nip = string.IsNullOrWhiteSpace(kunjungan.NomorSales)
                    ? "-"
                    : kunjungan.NomorSales!,
                NamaToko = string.IsNullOrWhiteSpace(kunjungan.NamaToko)
                    ? "-"
                    : kunjungan.NamaToko!,
                KodeToko = string.IsNullOrWhiteSpace(kunjungan.KodeToko)
                    ? $"TK-{kunjungan.IdToko}"
                    : kunjungan.KodeToko!,
                WaktuAwal = ApiMapper.Jam(kunjungan.WaktuCheckin),
                WaktuCatat = ApiMapper.Jam(kunjungan.WaktuCheckout),
                Lokasi = FormatLokasi(kunjungan),
                Status = ApiMapper.StatusKunjungan(kunjungan.StatusVerifikasi),
                AdaWajah = (kunjungan.SkorWajah ?? 0) > 0,
                FotoBukti = kunjungan.FotoBukti?.Trim() ?? string.Empty
            });
        }

        Paginasi.Atur(_terfilter.Count, 1);
        JumlahHasil = $"{_terfilter.Count} hasil - seluruh waktu dalam WIB";
    }

    private static string FormatLokasi(KunjunganDto kunjungan)
    {
        if (kunjungan.StatusVerifikasi == "Invalid")
        {
            return "Di luar radius";
        }

        if (kunjungan.JarakMeter.HasValue)
        {
            return $"Sesuai - +/-{kunjungan.JarakMeter.Value:F0} m";
        }

        if (kunjungan.LatitudeCheckin.HasValue && kunjungan.LongitudeCheckin.HasValue)
        {
            return $"{kunjungan.LatitudeCheckin.Value:F4}, {kunjungan.LongitudeCheckin.Value:F4}";
        }

        return "-";
    }

    [RelayCommand]
    private void BukaDetail(KunjunganTabelItem? item)
    {
        if (item is null)
        {
            return;
        }

        _nav.NavigateTo(typeof(Views.DetailKunjunganPage), item.Id);
    }

    [RelayCommand]
    private void TampilkanDetail(KunjunganTabelItem? item)
    {
        if (item is null)
        {
            return;
        }

        KunjunganTerpilih = item;
        IsDetailTerbuka = true;
    }

    [RelayCommand]
    private void TutupDetail()
    {
        IsDetailTerbuka = false;
        KunjunganTerpilih = null;
    }

    [RelayCommand]
    private void BukaPreviewFoto(KunjunganTabelItem? item)
    {
        if (item is null || !item.AdaFoto || string.IsNullOrWhiteSpace(item.FotoUrl))
        {
            return;
        }

        FotoPreviewUrl = item.FotoUrl;
        JudulPreviewFoto = item.NamaFoto;
        IsPreviewFotoTerbuka = true;
    }

    [RelayCommand]
    private void TutupPreviewFoto()
    {
        IsPreviewFotoTerbuka = false;
        FotoPreviewUrl = null;
    }

    private void TampilkanHalaman()
    {
        var baris = new List<TabelBaris>();

        foreach (var item in Paginasi.Potong(_terfilter))
        {
            baris.Add(new TabelBaris
            {
                Sel = new TabelSel[]
                {
                    new()
                    {
                        Teks = item.NamaSales,
                        SubTeks = item.Nip,
                        Lebar = 170,
                        FontFamily = "OpenSansSemibold",
                        UkuranFont = 12.5
                    },
                    new()
                    {
                        Teks = item.NamaToko,
                        SubTeks = item.KodeToko,
                        Lebar = 170,
                        UkuranFont = 12.5
                    },
                    new()
                    {
                        Teks = item.WaktuAwal,
                        Lebar = 85,
                        UkuranFont = 12
                    },
                    new()
                    {
                        Teks = item.WaktuCatat,
                        Lebar = 85,
                        UkuranFont = 12
                    },
                    new()
                    {
                        Teks = item.Lokasi,
                        Lebar = 160,
                        UkuranFont = 12,
                        Warna = Color.FromArgb("#2E7D4F")
                    },
                    new()
                    {
                        Teks = item.NamaFoto,
                        Lebar = 130,
                        FontFamily = item.AdaFoto ? "OpenSansSemibold" : "OpenSansRegular",
                        UkuranFont = 11.5,
                        Warna = item.AdaFoto
                            ? Color.FromArgb("#8A5A00")
                            : Color.FromArgb("#9CA3AF"),
                        PerintahTap = BukaPreviewFotoCommand,
                        ParameterTap = item
                    },
                    new()
                    {
                        Jenis = TabelSelJenis.Badge,
                        Teks = item.Status,
                        Lebar = 110,
                        Warna = TabelWarna.TeksStatus(item.Status),
                        WarnaLatar = TabelWarna.LatarStatus(item.Status),
                        FontFamily = "OpenSansSemibold",
                        UkuranFont = 11.5
                    }
                },
                Aksi = new TabelAksi[]
                {
                    new()
                    {
                        Teks = "Detail >",
                        Gaya = "GhostButton",
                        UkuranFont = 12,
                        Tinggi = 32,
                        Perintah = BukaDetailCommand,
                        Parameter = item
                    }
                }
            });
        }

        BarisKunjungan = baris;
    }

    [RelayCommand]
    private async Task EksporAsync()
    {
        try
        {
            var filePath = Path.Combine(
                FileSystem.Current.CacheDirectory,
                $"laporan-kunjungan-{DateTime.Now:yyyyMMdd-HHmmss}.csv");

            var baris = new List<string>
            {
                "Sales,NIP,Toko,Kode toko,Waktu check-in,Waktu check-out,Lokasi,Status"
            };

            foreach (var item in _terfilter)
            {
                baris.Add(string.Join(',', new[]
                {
                    item.NamaSales,
                    item.Nip,
                    item.NamaToko,
                    item.KodeToko,
                    item.WaktuAwal,
                    item.WaktuCatat,
                    item.Lokasi,
                    item.Status
                }.Select(KutipCsv)));
            }

            await File.WriteAllTextAsync(
                filePath,
                string.Join(Environment.NewLine, baris),
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

            await Launcher.Default.OpenAsync(new OpenFileRequest
            {
                File = new ReadOnlyFile(filePath),
                Title = "Laporan kunjungan"
            });
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert(
                "Ekspor gagal",
                "File laporan tidak dapat dibuat atau dibuka.\n\n" + ex.Message,
                "OK");
        }
    }

    private static string KutipCsv(string nilai) =>
        '"' + (nilai ?? string.Empty).Replace("\"", "\"\"") + '"';
}
