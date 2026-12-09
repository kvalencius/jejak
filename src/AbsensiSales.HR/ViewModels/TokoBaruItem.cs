using System.IO;
using System.Windows.Input;
using AbsensiSales.Core.Api;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AbsensiSales.HR.ViewModels;

/// <summary>
/// Item tampilan untuk approval kunjungan toko baru. Status dan catatan HR
/// dibuat observable agar kartu langsung berubah setelah approve/reject.
/// </summary>
public partial class TokoBaruItem : ObservableObject
{
    public required int Id { get; init; }
    public int SalesId { get; init; }
    public required string NamaSales { get; init; }
    public required string Nip { get; init; }
    public required string NamaToko { get; init; }
    public required string NamaPemilik { get; init; }
    public required string Alamat { get; init; }
    public required string HasilKunjungan { get; init; }
    public required string Catatan { get; init; }
    public required string FotoBukti { get; init; }
    public required string Diajukan { get; init; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Pending))]
    [NotifyPropertyChangedFor(nameof(Approved))]
    [NotifyPropertyChangedFor(nameof(Rejected))]
    [NotifyPropertyChangedFor(nameof(Selesai))]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    private string _status = "Pending";

    [ObservableProperty]
    private string _catatanHr = string.Empty;

    public bool Pending => Status == "Pending";
    public bool Approved => Status is "Approved" or "Disetujui";
    public bool Rejected => Status is "Rejected" or "Ditolak";
    public bool Selesai => !Pending;

    public string StatusText => Status switch
    {
        "Approved" or "Disetujui" => "Approved",
        "Rejected" or "Ditolak" => "Rejected",
        _ => "Pending"
    };

    public string Inisial => string.IsNullOrWhiteSpace(NamaSales)
        ? "?"
        : string.Concat(NamaSales
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Take(2)
            .Select(part => char.ToUpperInvariant(part[0])));

    /// <summary>True bila ada berkas foto bukti yang tersimpan.</summary>
    public bool AdaFoto => !string.IsNullOrWhiteSpace(FotoBukti) && FotoBukti != "-";

    /// <summary>Nama berkas saja, untuk ditampilkan di kolom tabel.</summary>
    public string NamaFoto => AdaFoto ? Path.GetFileName(FotoBukti) : "-";

    /// <summary>URL absolut foto, dipakai saat pratinjau dibuka.</summary>
    public string? FotoUrl => AdaFoto
        ? $"{ApiConfig.BaseUrl.TrimEnd('/')}/{FotoBukti.TrimStart('/')}"
        : null;

    /// <summary>
    /// Perintah halaman (pratinjau foto, setujui, tolak) dipasang langsung ke
    /// item. Binding RelativeSource/FindAncestorBindingContext gagal di item
    /// BindableLayout karena binding dievaluasi sebelum baris menempel ke
    /// visual tree, sehingga source-nya null dan TypedBinding melempar NRE.
    /// </summary>
    public ICommand? BukaPreviewCommand { get; set; }

    public ICommand? ApproveCommand { get; set; }

    public ICommand? RejectCommand { get; set; }

    public static TokoBaruItem DariApi(KunjunganTokoBaruDto kunjungan) => new()
    {
        Id = kunjungan.IdKunjunganBaru,
        SalesId = kunjungan.IdSales,
        NamaSales = string.IsNullOrWhiteSpace(kunjungan.NamaSales)
            ? "Karyawan"
            : kunjungan.NamaSales!,
        Nip = string.IsNullOrWhiteSpace(kunjungan.NomorSales)
            ? "-"
            : kunjungan.NomorSales!,
        NamaToko = string.IsNullOrWhiteSpace(kunjungan.NamaToko)
            ? "Toko"
            : kunjungan.NamaToko,
        NamaPemilik = ApiMapper.AtauDash(kunjungan.NamaPemilik),
        Alamat = ApiMapper.AtauDash(kunjungan.Alamat),
        HasilKunjungan = ApiMapper.AtauDash(kunjungan.HasilKunjungan),
        Catatan = ApiMapper.AtauDash(kunjungan.Catatan),
        FotoBukti = ApiMapper.AtauDash(kunjungan.FotoBukti),
        Diajukan = ApiMapper.TanggalJam(kunjungan.WaktuKunjungan),
        Status = ApiMapper.StatusPermohonan(kunjungan.Status),
        CatatanHr = string.IsNullOrWhiteSpace(kunjungan.CatatanHr)
            ? "-"
            : kunjungan.CatatanHr!
    };
}
