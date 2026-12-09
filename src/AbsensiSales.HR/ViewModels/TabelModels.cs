using System.Windows.Input;
using Microsoft.Maui;
using Microsoft.Maui.Graphics;

namespace AbsensiSales.HR.ViewModels;

/// <summary>Satu kolom pada tabel dinamis. Lebar memakai satuan device-independent pixel.</summary>
public sealed class TabelKolom
{
    public required string Nama { get; init; }
    public double Lebar { get; init; } = 140;
    public TextAlignment Rata { get; init; } = TextAlignment.Start;
}

public enum TabelSelJenis
{
    Teks,
    Avatar,
    Badge
}

/// <summary>Isi satu sel tabel dinamis.</summary>
public sealed class TabelSel
{
    public string Teks { get; init; } = string.Empty;
    public string? SubTeks { get; init; }
    public bool AdaSubTeks => !string.IsNullOrWhiteSpace(SubTeks);
    public double Lebar { get; init; } = 140;
    public TextAlignment Rata { get; init; } = TextAlignment.Start;
    public Color Warna { get; init; } = Color.FromArgb("#374151");
    public Color? WarnaLatar { get; init; }
    public string FontFamily { get; init; } = "OpenSansRegular";
    public double UkuranFont { get; init; } = 13;
    public TabelSelJenis Jenis { get; init; } = TabelSelJenis.Teks;

    /// <summary>Bila diisi, sel dapat diketuk (mis. membuka pratinjau foto).</summary>
    public ICommand? PerintahTap { get; init; }
    public object? ParameterTap { get; init; }
}

/// <summary>Warna status yang sama dengan converter badge agar tabel konsisten.</summary>
public static class TabelWarna
{
    public static Color TeksStatus(string? status) => status switch
    {
        "Approved" or "Disetujui" or "Hadir" or "Tersimpan" or "Valid" => Color.FromArgb("#2F7D52"),
        "Rejected" or "Ditolak" or "Tidak hadir" or "Gagal validasi" or "Invalid" => Color.FromArgb("#C82333"),
        _ => Color.FromArgb("#B45309")
    };

    public static Color LatarStatus(string? status) => status switch
    {
        "Approved" or "Disetujui" or "Hadir" or "Tersimpan" or "Valid" => Color.FromArgb("#EEF8F1"),
        "Rejected" or "Ditolak" or "Tidak hadir" or "Gagal validasi" or "Invalid" => Color.FromArgb("#FEF2F2"),
        _ => Color.FromArgb("#FEF9E7")
    };
}

/// <summary>Tombol aksi pada kolom kanan tabel. Gaya mengacu ke kunci di ResourceDictionary.</summary>
public sealed class TabelAksi
{
    public required string Teks { get; init; }
    public string Gaya { get; init; } = "SecondaryButton";
    public ICommand? Perintah { get; init; }
    public object? Parameter { get; init; }
    public bool Tersedia { get; init; } = true;
    public double UkuranFont { get; init; } = 11;
    public double Tinggi { get; init; } = 30;
}

/// <summary>Satu baris tabel dinamis: kumpulan sel data dan tombol aksi opsional.</summary>
public sealed class TabelBaris
{
    public IReadOnlyList<TabelSel> Sel { get; init; } = Array.Empty<TabelSel>();
    public IReadOnlyList<TabelAksi> Aksi { get; init; } = Array.Empty<TabelAksi>();
    public ICommand? PerintahTap { get; init; }
    public object? ParameterTap { get; init; }
    public double Tinggi { get; init; } = 56;
}
