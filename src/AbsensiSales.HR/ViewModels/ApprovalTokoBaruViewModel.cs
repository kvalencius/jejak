using System.Collections.ObjectModel;
using System.Globalization;
using AbsensiSales.Core.Api;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AbsensiSales.HR.ViewModels;

/// <summary>
/// Approval kunjungan toko baru: daftar kunjungan yang dikirim sales,
/// dengan aksi setujui / tolak. Saat disetujui, backend menyalin data ke
/// tbl_toko_baru_dikunjungi.
/// </summary>
public partial class ApprovalTokoBaruViewModel : ObservableObject
{
    private readonly ApiService _api;
    private readonly List<TokoBaruItem> _semua = new();

    public ApprovalTokoBaruViewModel(ApiService api)
    {
        _api = api;
        Paginasi.Berubah += (_, _) => TampilkanHalaman();
        PerbaruiPagination();
    }

    public ObservableCollection<TokoBaruItem> DaftarTokoBaruHalaman { get; } = new();

    public Paginasi Paginasi { get; } = new(6);

    [ObservableProperty]
    private bool _tidakAdaData = true;

    [ObservableProperty]
    private string _totalKunjungan = "0";

    [ObservableProperty]
    private string _jumlahPending = "0";

    [ObservableProperty]
    private string _jumlahDisetujui = "0";

    [ObservableProperty]
    private string _jumlahDitolak = "0";

    [ObservableProperty]
    private string _updatePada = string.Empty;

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

    [RelayCommand]
    private void BukaPreviewFoto(TokoBaruItem? item)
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

    public async Task MuatAsync()
    {
        var hasil = await _api.GetKunjunganTokoBaruAsync();

        PesanError = hasil.Sukses ? string.Empty : hasil.Pesan;
        AdaError = PesanError.Length > 0;

        _semua.Clear();
        if (hasil.Data is not null)
        {
            foreach (var item in hasil.Data.Select(TokoBaruItem.DariApi))
            {
                item.BukaPreviewCommand = BukaPreviewFotoCommand;
                item.ApproveCommand = ApproveCommand;
                item.RejectCommand = RejectCommand;
                _semua.Add(item);
            }
        }

        PerbaruiRingkasan();
        Paginasi.Atur(_semua.Count, 1);
        TampilkanHalaman();

        UpdatePada = $"Diperbarui {DateTime.Now.ToString("dd MMM yyyy HH.mm", CultureInfo.GetCultureInfo("id-ID"))} WIB";
    }

    [RelayCommand]
    private async Task ApproveAsync(TokoBaruItem? item)
    {
        if (item is null || !item.Pending)
        {
            return;
        }

        var hasil = await _api.SetujuiKunjunganTokoBaruAsync(
            item.Id,
            setujui: true,
            catatan: "Disetujui oleh HR.");

        if (!hasil.Sukses)
        {
            await Shell.Current.DisplayAlert("Gagal menyetujui", hasil.Pesan, "OK");
            return;
        }

        item.Status = ApiMapper.StatusPermohonan(hasil.Data?.Status ?? "Approved");
        item.CatatanHr = string.IsNullOrWhiteSpace(hasil.Data?.CatatanHr)
            ? "Disetujui oleh HR."
            : hasil.Data!.CatatanHr!;

        PerbaruiRingkasan();
        PerbaruiPagination();

        await Shell.Current.DisplayAlert(
            "Kunjungan toko baru disetujui",
            $"Kunjungan ke {item.NamaToko} oleh {item.NamaSales} disetujui dan masuk ke data toko baru dikunjungi.",
            "OK");
    }

    [RelayCommand]
    private async Task RejectAsync(TokoBaruItem? item)
    {
        if (item is null || !item.Pending)
        {
            return;
        }

        var alasan = await Shell.Current.DisplayPromptAsync(
            "Tolak kunjungan",
            $"Masukkan alasan penolakan untuk kunjungan {item.NamaToko}:",
            accept: "Tolak",
            cancel: "Batal",
            placeholder: "Contoh: data toko belum lengkap atau foto tidak jelas.",
            maxLength: 250,
            keyboard: Keyboard.Text);

        if (alasan is null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(alasan))
        {
            await Shell.Current.DisplayAlert(
                "Alasan wajib diisi",
                "Alasan penolakan tidak boleh kosong.",
                "OK");
            return;
        }

        var hasil = await _api.SetujuiKunjunganTokoBaruAsync(
            item.Id,
            setujui: false,
            catatan: alasan.Trim());

        if (!hasil.Sukses)
        {
            await Shell.Current.DisplayAlert("Gagal menolak", hasil.Pesan, "OK");
            return;
        }

        item.Status = ApiMapper.StatusPermohonan(hasil.Data?.Status ?? "Rejected");
        item.CatatanHr = alasan.Trim();

        PerbaruiRingkasan();
        PerbaruiPagination();

        await Shell.Current.DisplayAlert(
            "Kunjungan toko baru ditolak",
            $"Kunjungan ke {item.NamaToko} oleh {item.NamaSales} ditolak.",
            "OK");
    }

    [RelayCommand]
    private async Task SegarkanAsync() => await MuatAsync();

    private void TampilkanHalaman()
    {
        DaftarTokoBaruHalaman.Clear();
        foreach (var item in Paginasi.Potong(_semua))
        {
            DaftarTokoBaruHalaman.Add(item);
        }

        TidakAdaData = DaftarTokoBaruHalaman.Count == 0;
    }

    private void PerbaruiRingkasan()
    {
        TotalKunjungan = _semua.Count.ToString();
        JumlahPending = _semua.Count(item => item.Pending).ToString();
        JumlahDisetujui = _semua.Count(item => item.Approved).ToString();
        JumlahDitolak = _semua.Count(item => item.Rejected).ToString();
    }

    private void PerbaruiPagination()
    {
        Paginasi.Atur(_semua.Count, 1);
        TampilkanHalaman();
    }
}
