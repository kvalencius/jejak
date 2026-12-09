namespace AbsensiSales.Mobile.Controls;

/// <summary>
/// Navbar bawah aplikasi. Setiap halaman utama cukup memanggil elemen ini
/// dan menentukan tab aktifnya, misal <c>ActiveTab="absensi"</c>.
///
/// Penanda tab aktif adalah pil kuning tua yang menjulang sedikit ke atas
/// seperti tab pembatas buku. Pil langsung berpindah tanpa animasi supaya
/// navbar tetap ringan dan tidak berkedip saat perpindahan tab.
/// </summary>
public partial class BottomNavBar : ContentView
{
    public const string TabAbsensi = "absensi";
    public const string TabTokoBaru = "toko-baru";
    public const string TabLaporan = "laporan";
    public const string TabProfil = "profil";

    private const double LebarPenandaMaks = 74;
    private const double LebarPenandaMin = 44;
    private const int JumlahTab = 4;

    private static readonly string[] RutePerTab =
    {
        "//utama/absensi",
        "//utama/toko-baru",
        "//utama/laporan",
        "//utama/profil"
    };

    /// <summary>
    /// Tab yang sedang benar-benar tampil. Diperbarui dari Appearing halaman,
    /// jadi tetap akurat walau halaman dibuka lewat tombol back.
    /// </summary>
    private static int _tabAktif;

    // Shell tidak suka dua GoToAsync berjalan bersamaan (halaman bisa salah
    // atau kosong). Tap cepat dirapikan lewat satu antrean: hanya satu navigasi
    // berjalan, dan tap terbaru selalu menang.
    private static readonly object KunciPindah = new();
    private static bool _pompaJalan;
    private static int _tujuanTertunda = -1;

    private bool _geometriSiap;
    private ContentPage? _halaman;

    public static readonly BindableProperty ActiveTabProperty = BindableProperty.Create(
        nameof(ActiveTab),
        typeof(string),
        typeof(BottomNavBar),
        TabAbsensi);

    public string ActiveTab
    {
        get => (string)GetValue(ActiveTabProperty);
        set => SetValue(ActiveTabProperty, value);
    }

    public BottomNavBar()
    {
        InitializeComponent();
        Items.SizeChanged += OnItemsSizeChanged;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object? sender, EventArgs e)
    {
        if (_halaman is not null)
        {
            return;
        }

        // Ikuti Appearing halaman induk agar penanda tetap akurat ketika
        // halaman yang sudah pernah dibuka ditampilkan kembali oleh Shell.
        _halaman = CariHalamanInduk(this);
        if (_halaman is not null)
        {
            _halaman.Appearing += OnHalamanAppearing;
        }
    }

    private void OnUnloaded(object? sender, EventArgs e)
    {
        if (_halaman is not null)
        {
            _halaman.Appearing -= OnHalamanAppearing;
            _halaman = null;
        }
    }

    private void OnHalamanAppearing(object? sender, EventArgs e)
    {
        // Navbar tiap halaman hanya menampilkan tab miliknya sendiri, jadi
        // Appearing yang telat dari halaman lain tidak bisa menggeser pil ke
        // tab yang salah.
        var index = ActiveIndex;

        // Halaman perantara saat pompa berpindah tidak boleh menimpa tab tujuan.
        if (!_pompaJalan)
        {
            _tabAktif = index;
        }

        PosisikanPenanda(index);
    }

    private void OnItemsSizeChanged(object? sender, EventArgs e)
    {
        if (Items.Width <= 0)
        {
            return;
        }

        AturLebarPenanda();

        if (!_geometriSiap)
        {
            _geometriSiap = true;
        }

        // Pasang ulang posisi saat lebar kolom berubah (mis. rotasi layar)
        // maupun saat geometri baru siap.
        PosisikanPenanda(ActiveIndex);
    }

    /// <summary>Menempatkan pil tepat di tab aktif, tanpa animasi.</summary>
    private void PosisikanPenanda(int index)
    {
        if (!_geometriSiap)
        {
            return;
        }

        Indicator.TranslationX = XUntukIndex(index);
    }

    private static int IndexDari(string? tab) => tab?.ToLowerInvariant() switch
    {
        TabTokoBaru => 1,
        TabLaporan => 2,
        TabProfil => 3,
        _ => 0
    };

    private int ActiveIndex => IndexDari(ActiveTab);

    /// <summary>Lebar pil mengikuti lebar kolom, dibatasi agar tidak terlalu gemuk.</summary>
    private static double LebarPenanda(double lebarKolom) =>
        Math.Max(LebarPenandaMin, Math.Min(LebarPenandaMaks, lebarKolom - 20));

    private double XUntukIndex(int index)
    {
        var lebarKolom = Items.Width / JumlahTab;
        return (index * lebarKolom) + ((lebarKolom - LebarPenanda(lebarKolom)) / 2);
    }

    private void AturLebarPenanda()
    {
        var lebarKolom = Items.Width / JumlahTab;
        Indicator.WidthRequest = LebarPenanda(lebarKolom);
    }

    private static ContentPage? CariHalamanInduk(Element elemen)
    {
        var induk = elemen.Parent;
        while (induk is not null)
        {
            if (induk is ContentPage halaman)
            {
                return halaman;
            }

            induk = induk.Parent;
        }

        return null;
    }

    private static async Task PindahKeAsync(int index)
    {
        if (index < 0 || index >= JumlahTab)
        {
            return;
        }

        lock (KunciPindah)
        {
            // Tap ke tab yang sedang dituju atau sedang tampil memang tidak perlu
            // apa-apa. Selain itu semua tap diterima langsung — tanpa jeda —
            // supaya perpindahan cepat terasa responsif.
            if (index == _tujuanTertunda || (index == _tabAktif && _tujuanTertunda < 0))
            {
                return;
            }

            // Selalu catat tujuan terbaru. Kalau pompa sedang berjalan, tap ini
            // akan dieksekusi setelahnya dan mengalahkan tap sebelumnya.
            _tujuanTertunda = index;

            if (_pompaJalan)
            {
                return;
            }

            _pompaJalan = true;
        }

        try
        {
            while (true)
            {
                int tujuan;
                lock (KunciPindah)
                {
                    tujuan = _tujuanTertunda;
                    _tujuanTertunda = -1;

                    // Kunci dilepas hanya saat tidak ada tujuan baru, supaya tap
                    // yang datang di sela ini memulai pompa baru, bukan hilang.
                    if (tujuan < 0)
                    {
                        _pompaJalan = false;
                        return;
                    }
                }

                if (tujuan == _tabAktif)
                {
                    continue;
                }

                var shell = Shell.Current;
                if (shell is null)
                {
                    continue;
                }

                _tabAktif = tujuan;

                try
                {
                    await shell.GoToAsync(RutePerTab[tujuan], false);
                }
                catch (Exception)
                {
                    // Navigasi gagal (mis. route tidak dikenal). Biarkan tab
                    // aktif kembali ke halaman yang benar-benar tampil agar tap
                    // berikutnya tidak dianggap "sudah di tab itu".
                    _tabAktif = -1;
                }
            }
        }
        finally
        {
            lock (KunciPindah)
            {
                _pompaJalan = false;
            }
        }
    }

    private async void OnAbsensiTapped(object? sender, TappedEventArgs e) =>
        await PindahKeAsync(0);

    private async void OnTokoBaruTapped(object? sender, TappedEventArgs e) =>
        await PindahKeAsync(1);

    private async void OnLaporanTapped(object? sender, TappedEventArgs e) =>
        await PindahKeAsync(2);

    private async void OnProfilTapped(object? sender, TappedEventArgs e) =>
        await PindahKeAsync(3);
}
