using System.Collections.ObjectModel;
using AbsensiSales.Core.Api;
using AbsensiSales.Core.Services;
using AbsensiSales.Mobile.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AbsensiSales.Mobile.ViewModels;

/// <summary>
/// Tab "Toko Baru": daftar kunjungan ke toko yang belum ada di master data,
/// beserta status approval HR. Form pengisian dibuka sebagai halaman terpisah.
/// </summary>
public partial class KunjunganTokoBaruViewModel : ObservableObject
{
    private readonly SessionService _session;
    private readonly ApiService _api;
    private readonly NotificationService _notif;

    public KunjunganTokoBaruViewModel(
        SessionService session,
        ApiService api,
        NotificationService notif)
    {
        _session = session;
        _api = api;
        _notif = notif;
    }

    public ObservableCollection<KunjunganTokoBaruItem> Daftar { get; } = new();

    [ObservableProperty]
    private bool _kosong;

    [ObservableProperty]
    private bool _sedangMemuat;

    [ObservableProperty]
    private string _ringkasan = string.Empty;

    public async void OnAppearing()
    {
        if (_session.SalesAktif is null)
        {
            await Shell.Current.GoToAsync("//login");
            return;
        }

        await MuatAsync();
    }

    private async Task MuatAsync()
    {
        if (SedangMemuat)
        {
            return;
        }

        SedangMemuat = true;
        try
        {
            var hasil = await _api.GetKunjunganTokoBaruAsync();
            if (!hasil.Sukses)
            {
                Daftar.Clear();
                Kosong = true;
                Ringkasan = "Data kunjungan toko baru belum dapat dimuat.";
                await _notif.ShowErrorAsync(hasil.Pesan);
                return;
            }

            var data = hasil.Data ?? new List<KunjunganTokoBaruDto>();

            Daftar.Clear();
            foreach (var k in data.OrderByDescending(k => ApiMapper.Waktu(k.WaktuKunjungan)))
            {
                Daftar.Add(new KunjunganTokoBaruItem
                {
                    NamaToko = string.IsNullOrWhiteSpace(k.NamaToko) ? "Toko" : k.NamaToko,
                    NamaPemilik = ApiMapper.AtauDash(k.NamaPemilik),
                    Alamat = ApiMapper.AtauDash(k.Alamat),
                    HasilKunjungan = ApiMapper.AtauDash(k.HasilKunjungan),
                    Waktu = ApiMapper.TanggalJam(k.WaktuKunjungan),
                    Status = k.Status,
                    CatatanHr = k.CatatanHr ?? string.Empty
                });
            }

            Kosong = Daftar.Count == 0;
            var pending = data.Count(d => string.Equals(d.Status, "Pending", StringComparison.OrdinalIgnoreCase));
            Ringkasan = $"{data.Count} kunjungan - {pending} menunggu persetujuan";
        }
        finally
        {
            SedangMemuat = false;
        }
    }

    [RelayCommand]
    private async Task TambahAsync() => await Shell.Current.GoToAsync("form-kunjungan-toko-baru");

    [RelayCommand]
    private async Task SegarkanAsync() => await MuatAsync();
}
