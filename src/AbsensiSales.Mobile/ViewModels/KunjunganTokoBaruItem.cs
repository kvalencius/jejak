namespace AbsensiSales.Mobile.ViewModels;

public sealed class KunjunganTokoBaruItem
{
    public required string NamaToko { get; init; }
    public required string NamaPemilik { get; init; }
    public required string Alamat { get; init; }
    public required string HasilKunjungan { get; init; }
    public required string Waktu { get; init; }
    public required string Status { get; init; }
    public string CatatanHr { get; init; } = string.Empty;

    public bool Pending => Status == "Pending";
    public bool Approved => Status == "Approved";
    public bool Rejected => Status == "Rejected";
}
