using AbsensiSales.Mobile.Services;

namespace AbsensiSales.Mobile;

public partial class AppShell : Shell
{
    private readonly AbsensiFlowState _flow;

    public AppShell(AbsensiFlowState flow)
    {
        _flow = flow;
        InitializeComponent();

        Navigating += CegahMundurSaatAbsensi;

        Routing.RegisterRoute("pengisian-toko", typeof(Views.PengisianTokoPage));
        Routing.RegisterRoute("verifikasi-wajah", typeof(Views.VerifikasiWajahPage));
        Routing.RegisterRoute("daftar-wajah", typeof(Views.DaftarWajahPage));
        Routing.RegisterRoute("foto-toko", typeof(Views.FotoTokoPage));
        Routing.RegisterRoute("verifikasi-data", typeof(Views.VerifikasiDataPage));
        Routing.RegisterRoute("form-kunjungan-toko-baru", typeof(Views.FormKunjunganTokoBaruPage));
        Routing.RegisterRoute("pengajuan-izin", typeof(Views.PengajuanIzinPage));
        Routing.RegisterRoute("status-permohonan", typeof(Views.StatusPermohonanPage));
        Routing.RegisterRoute("register", typeof(Views.RegisterPage));
    }

    /// <summary>
    /// Selama alur absensi berjalan, navigasi mundur (tombol/gesture kembali)
    /// dibatalkan agar absensi yang sudah dimulai harus diselesaikan.
    /// </summary>
    private void CegahMundurSaatAbsensi(object? sender, ShellNavigatingEventArgs e)
    {
        if (!_flow.AbsensiBerjalan)
            return;

        if (e.Source is not (ShellNavigationSource.Pop or ShellNavigationSource.PopToRoot))
            return;

        // Halaman pendaftaran wajah boleh kembali ke verifikasi wajah
        // (bagian dari alur, bukan mundur ke langkah sebelumnya).
        var lokasi = e.Current?.Location.OriginalString ?? string.Empty;
        if (lokasi.Contains("daftar-wajah", StringComparison.OrdinalIgnoreCase))
            return;

        e.Cancel();
    }
}
