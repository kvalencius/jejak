using System.Text.Json;
using AbsensiSales.Core.Models;
using AbsensiSales.Core.Services;

namespace AbsensiSales.Mobile.Services;

/// <summary>Ringkasan absensi yang belum selesai, untuk tombol "lanjutkan".</summary>
public sealed class AbsensiDraftInfo
{
    public string NamaToko { get; init; } = string.Empty;

    /// <summary>Route halaman tempat absensi harus dilanjutkan.</summary>
    public string Langkah { get; init; } = string.Empty;
}

/// <summary>
/// Menyimpan alur absensi yang sedang berjalan ke penyimpanan perangkat
/// (state + foto wajah + foto toko). Dengan begitu absensi bisa dilanjutkan
/// setelah aplikasi tertutup paksa atau ponsel dimatikan, tanpa mengulang
/// verifikasi wajah dan pengambilan foto dari awal.
/// </summary>
public class AbsensiDraftService
{
    private const string FolderName = "absensi_draft";
    private const string MetaFile = "draft.json";
    private const string FotoWajahFile = "foto_wajah.jpg";
    private const string FotoTokoFile = "foto_toko.jpg";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false
    };

    private readonly AbsensiFlowState _flow;
    private readonly SessionService _session;
    private readonly SemaphoreSlim _kunci = new(1, 1);

    public AbsensiDraftService(AbsensiFlowState flow, SessionService session)
    {
        _flow = flow;
        _session = session;
    }

    private static string Folder => Path.Combine(FileSystem.AppDataDirectory, FolderName);
    private static string MetaPath => Path.Combine(Folder, MetaFile);
    private static string FotoWajahPath => Path.Combine(Folder, FotoWajahFile);
    private static string FotoTokoPath => Path.Combine(Folder, FotoTokoFile);

    /// <summary>Info draft yang sah untuk sales &amp; tanggal hari ini, atau null.</summary>
    public AbsensiDraftInfo? Info()
    {
        var dto = BacaValid();
        if (dto is null)
            return null;

        return new AbsensiDraftInfo
        {
            NamaToko = dto.Toko?.NamaToko ?? string.Empty,
            Langkah = LangkahDari(dto)
        };
    }

    /// <summary>Route halaman berikutnya berdasarkan state di memori.</summary>
    public string LangkahSaatIni() => LangkahDari(BuatDto());

    public async Task SimpanAsync()
    {
        if (_session.SalesAktif is null)
            return;

        await _kunci.WaitAsync();
        try
        {
            Directory.CreateDirectory(Folder);
            var json = JsonSerializer.Serialize(BuatDto(), JsonOptions);
            await File.WriteAllTextAsync(MetaPath, json);

            await TulisFotoAsync(FotoWajahPath, _flow.FotoWajah);
            await TulisFotoAsync(FotoTokoPath, _flow.FotoBukti);
        }
        catch
        {
            // Draft bersifat best-effort; kegagalan simpan tidak boleh
            // menghentikan proses absensi yang sedang berjalan.
        }
        finally
        {
            _kunci.Release();
        }
    }

    /// <summary>Memulihkan state absensi yang tertunda ke <see cref="AbsensiFlowState"/>.</summary>
    public async Task<bool> MuatAsync()
    {
        var dto = BacaValid();
        if (dto is null)
            return false;

        _flow.NomorAbsensi = dto.NomorAbsensi;
        _flow.Tanggal = dto.Tanggal;
        _flow.WaktuAbsensiAwal = dto.WaktuAbsensiAwal;
        _flow.TokoTerpilih = dto.Toko;
        _flow.Latitude = dto.Latitude;
        _flow.Longitude = dto.Longitude;
        _flow.JarakMeter = dto.JarakMeter;
        _flow.DalamRadius = dto.DalamRadius;
        _flow.TujuanKunjungan = dto.TujuanKunjungan;
        _flow.Catatan = dto.Catatan;
        _flow.SkorWajah = dto.SkorWajah;
        _flow.WaktuVerifikasiWajah = dto.WaktuVerifikasiWajah;
        _flow.WaktuFoto = dto.WaktuFoto;
        _flow.FotoWajah = await BacaFotoAsync(FotoWajahPath);
        _flow.FotoBukti = await BacaFotoAsync(FotoTokoPath);
        return true;
    }

    public void Hapus()
    {
        try
        {
            if (Directory.Exists(Folder))
                Directory.Delete(Folder, recursive: true);
        }
        catch
        {
            // Abaikan; draft akan ditimpa pada absensi berikutnya.
        }
    }

    private DraftDto BuatDto() => new()
    {
        SalesId = _session.SalesAktif?.Id ?? 0,
        Tanggal = string.IsNullOrWhiteSpace(_flow.Tanggal)
            ? _session.TanggalHariIni
            : _flow.Tanggal,
        NomorAbsensi = _flow.NomorAbsensi,
        WaktuAbsensiAwal = _flow.WaktuAbsensiAwal,
        Toko = _flow.TokoTerpilih,
        Latitude = _flow.Latitude,
        Longitude = _flow.Longitude,
        JarakMeter = _flow.JarakMeter,
        DalamRadius = _flow.DalamRadius,
        TujuanKunjungan = _flow.TujuanKunjungan,
        Catatan = _flow.Catatan,
        SkorWajah = _flow.SkorWajah,
        WaktuVerifikasiWajah = _flow.WaktuVerifikasiWajah,
        WaktuFoto = _flow.WaktuFoto,
        PunyaFotoWajah = _flow.FotoWajah is { Length: > 0 },
        PunyaFotoToko = _flow.FotoBukti is { Length: > 0 }
    };

    private DraftDto? BacaValid()
    {
        try
        {
            if (!File.Exists(MetaPath))
                return null;

            var dto = JsonSerializer.Deserialize<DraftDto>(File.ReadAllText(MetaPath), JsonOptions);
            if (dto is null)
                return null;

            var sales = _session.SalesAktif;
            if (sales is null || sales.Id != dto.SalesId)
                return null;

            if (!string.Equals(dto.Tanggal, _session.TanggalHariIni, StringComparison.Ordinal))
            {
                // Draft dari hari lain tidak berlaku lagi.
                Hapus();
                return null;
            }

            return dto;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Menentukan halaman lanjutan: kembali ke langkah paling awal yang
    /// datanya belum lengkap, sehingga tidak perlu mengulang dari nol.
    /// </summary>
    private static string LangkahDari(DraftDto dto)
    {
        if (dto.Toko is null || string.IsNullOrWhiteSpace(dto.TujuanKunjungan))
            return "pengisian-toko";

        if (dto.SkorWajah < FaceScore.Threshold || !dto.PunyaFotoWajah)
            return "verifikasi-wajah";

        return "foto-toko";
    }

    private static async Task TulisFotoAsync(string path, byte[]? data)
    {
        if (data is { Length: > 0 })
            await File.WriteAllBytesAsync(path, data);
        else if (File.Exists(path))
            File.Delete(path);
    }

    private static async Task<byte[]?> BacaFotoAsync(string path)
    {
        try
        {
            return File.Exists(path) ? await File.ReadAllBytesAsync(path) : null;
        }
        catch
        {
            return null;
        }
    }

    private sealed class DraftDto
    {
        public int SalesId { get; set; }
        public string Tanggal { get; set; } = string.Empty;
        public int NomorAbsensi { get; set; }
        public string WaktuAbsensiAwal { get; set; } = string.Empty;
        public Toko? Toko { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public double JarakMeter { get; set; }
        public bool DalamRadius { get; set; }
        public string TujuanKunjungan { get; set; } = string.Empty;
        public string Catatan { get; set; } = string.Empty;
        public double SkorWajah { get; set; }
        public string WaktuVerifikasiWajah { get; set; } = string.Empty;
        public string WaktuFoto { get; set; } = string.Empty;
        public bool PunyaFotoWajah { get; set; }
        public bool PunyaFotoToko { get; set; }
    }
}
