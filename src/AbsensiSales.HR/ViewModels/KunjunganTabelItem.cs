using System.IO;
using AbsensiSales.Core.Api;

namespace AbsensiSales.HR.ViewModels;

public partial class KunjunganTabelItem
{
    public required int Id { get; init; }
    public required string NamaSales { get; init; }
    public required string Nip { get; init; }
    public required string NamaToko { get; init; }
    public required string KodeToko { get; init; }
    public required string WaktuAwal { get; init; }
    public required string WaktuCatat { get; init; }
    public required string Lokasi { get; init; }
    public required string Status { get; init; }
    public required bool AdaWajah { get; init; }

    /// <summary>Path relatif foto bukti (uploads/...). Kosong bila tidak ada.</summary>
    public required string FotoBukti { get; init; }

    public bool AdaFoto => !string.IsNullOrWhiteSpace(FotoBukti);

    /// <summary>Nama berkas saja, untuk ditampilkan di kolom tabel.</summary>
    public string NamaFoto => AdaFoto ? Path.GetFileName(FotoBukti) : "-";

    /// <summary>URL absolut foto, dipakai saat pratinjau dibuka.</summary>
    public string? FotoUrl => AdaFoto
        ? $"{ApiConfig.BaseUrl.TrimEnd('/')}/{FotoBukti.TrimStart('/')}"
        : null;

    public string InfoWajah => AdaWajah ? "Terverifikasi" : "Tidak tersedia";
    public string InfoFoto => AdaFoto ? "Tersedia" : "Tidak tersedia";
}
