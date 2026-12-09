using System.Collections.ObjectModel;
using AbsensiSales.Core.Api;
using AbsensiSales.Core.Services;
using AbsensiSales.Mobile.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AbsensiSales.Mobile.ViewModels;

public partial class StatusPermohonanViewModel : ObservableObject
{
    private const int UkuranHalaman = 5;

    private readonly SessionService _session;
    private readonly ApiService _api;
    private readonly NotificationService _notif;
    private readonly List<PermohonanItemViewModel> _semua = new();

    public StatusPermohonanViewModel(
        SessionService session,
        ApiService api,
        NotificationService notif)
    {
        _session = session;
        _api = api;
        _notif = notif;
    }

    /// <summary>Hanya berisi permohonan pada halaman yang sedang ditampilkan (maks. 5).</summary>
    public ObservableCollection<PermohonanItemViewModel> DaftarPermohonan { get; } = new();

    [ObservableProperty]
    private string _infoSales = string.Empty;

    [ObservableProperty]
    private bool _kosong;

    [ObservableProperty]
    private int _halaman;

    [ObservableProperty]
    private int _totalHalaman;

    [ObservableProperty]
    private string _infoHalaman = string.Empty;

    /// <summary>Pagination hanya ditampilkan bila permohonan lebih dari satu halaman.</summary>
    [ObservableProperty]
    private bool _adaPaginasi;

    [ObservableProperty]
    private bool _bisaHalamanSebelumnya;

    [ObservableProperty]
    private bool _bisaHalamanBerikutnya;

    public async void OnAppearing()
    {
        var sales = _session.SalesAktif;
        if (sales is null)
        {
            await Shell.Current.GoToAsync("//login");
            return;
        }

        InfoSales = $"{sales.Nama} - {sales.Nip}";

        var hasil = await _api.GetPermohonanAsync();
        if (!hasil.Sukses)
        {
            _semua.Clear();
            Kosong = true;
            TampilkanHalaman(1);
            await _notif.ShowErrorAsync(hasil.Pesan);
            return;
        }

        _semua.Clear();
        foreach (var p in hasil.Data ?? new List<PermohonanDto>())
        {
            var periode = string.Equals(p.TanggalMulai, p.TanggalSelesai)
                ? ApiMapper.TanggalApi(p.TanggalMulai)
                : $"{ApiMapper.TanggalApi(p.TanggalMulai)} - {ApiMapper.TanggalApi(p.TanggalSelesai)}";

            _semua.Add(new PermohonanItemViewModel
            {
                Jenis = p.Jenis,
                Periode = periode,
                Alasan = string.IsNullOrWhiteSpace(p.Alasan) ? "-" : p.Alasan!,
                Status = ApiMapper.StatusPermohonan(p.Status),
                Diajukan = ApiMapper.TanggalJam(p.CreatedAt)
            });
        }

        Kosong = _semua.Count == 0;
        TampilkanHalaman(1);
    }

    /// <summary>
    /// Menampilkan satu halaman berisi maksimal <see cref="UkuranHalaman"/>
    /// permohonan agar daftar tetap ringan saat data membludak.
    /// </summary>
    private void TampilkanHalaman(int halaman)
    {
        if (_semua.Count == 0)
        {
            DaftarPermohonan.Clear();
            Halaman = 0;
            TotalHalaman = 0;
            InfoHalaman = string.Empty;
            AdaPaginasi = false;
            BisaHalamanSebelumnya = false;
            BisaHalamanBerikutnya = false;
            return;
        }

        TotalHalaman = (int)Math.Ceiling(_semua.Count / (double)UkuranHalaman);
        Halaman = Math.Clamp(halaman, 1, TotalHalaman);

        DaftarPermohonan.Clear();
        foreach (var item in _semua.Skip((Halaman - 1) * UkuranHalaman).Take(UkuranHalaman))
            DaftarPermohonan.Add(item);

        int mulai = (Halaman - 1) * UkuranHalaman + 1;
        int akhir = Math.Min(_semua.Count, Halaman * UkuranHalaman);
        InfoHalaman = $"{mulai}-{akhir} dari{_semua.Count}";
        AdaPaginasi = TotalHalaman > 1;
        BisaHalamanSebelumnya = Halaman > 1;
        BisaHalamanBerikutnya = Halaman < TotalHalaman;
    }

    [RelayCommand]
    private void HalamanSebelumnya() => TampilkanHalaman(Halaman - 1);

    [RelayCommand]
    private void HalamanBerikutnya() => TampilkanHalaman(Halaman + 1);

    [RelayCommand]
    private async Task AjukanBaruAsync() => await Shell.Current.GoToAsync("pengajuan-izin");
}
