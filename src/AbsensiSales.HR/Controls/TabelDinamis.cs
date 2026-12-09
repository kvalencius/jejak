using AbsensiSales.HR.ViewModels;
using Microsoft.Maui.Controls.Shapes;

namespace AbsensiSales.HR.Controls;

/// <summary>
/// Tabel dinamis yang cukup dipanggil lewat elemen <see cref="Kolom"/> dan
/// <see cref="Baris"/>. Area data dapat digeser horizontal bila kolom banyak,
/// sedangkan kolom aksi selalu menempel (sticky) di sisi kanan.
/// </summary>
public sealed class TabelDinamis : ContentView
{
    private const double PaddingHorizontal = 10;
    private const double SpacingKolom = 8;

    public static readonly BindableProperty KolomProperty = BindableProperty.Create(
        nameof(Kolom),
        typeof(IReadOnlyList<TabelKolom>),
        typeof(TabelDinamis),
        Array.Empty<TabelKolom>(),
        propertyChanged: OnPerluBangun);

    public static readonly BindableProperty BarisProperty = BindableProperty.Create(
        nameof(Baris),
        typeof(IReadOnlyList<TabelBaris>),
        typeof(TabelDinamis),
        Array.Empty<TabelBaris>(),
        propertyChanged: OnPerluBangun);

    public static readonly BindableProperty TinggiHeaderProperty = BindableProperty.Create(
        nameof(TinggiHeader),
        typeof(double),
        typeof(TabelDinamis),
        42d,
        propertyChanged: OnPerluBangun);

    public static readonly BindableProperty LebarAksiProperty = BindableProperty.Create(
        nameof(LebarAksi),
        typeof(double),
        typeof(TabelDinamis),
        150d,
        propertyChanged: OnPerluBangun);

    public static readonly BindableProperty JudulAksiProperty = BindableProperty.Create(
        nameof(JudulAksi),
        typeof(string),
        typeof(TabelDinamis),
        "Aksi",
        propertyChanged: OnPerluBangun);

    public IReadOnlyList<TabelKolom> Kolom
    {
        get => (IReadOnlyList<TabelKolom>)GetValue(KolomProperty);
        set => SetValue(KolomProperty, value);
    }

    public IReadOnlyList<TabelBaris> Baris
    {
        get => (IReadOnlyList<TabelBaris>)GetValue(BarisProperty);
        set => SetValue(BarisProperty, value);
    }

    public double TinggiHeader
    {
        get => (double)GetValue(TinggiHeaderProperty);
        set => SetValue(TinggiHeaderProperty, value);
    }

    public double LebarAksi
    {
        get => (double)GetValue(LebarAksiProperty);
        set => SetValue(LebarAksiProperty, value);
    }

    public string JudulAksi
    {
        get => (string)GetValue(JudulAksiProperty);
        set => SetValue(JudulAksiProperty, value);
    }

    public TabelDinamis()
    {
        Bangun();
    }

    private static void OnPerluBangun(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is TabelDinamis tabel)
        {
            tabel.Bangun();
        }
    }

    private void Bangun()
    {
        bool adaAksi = Baris.Any(baris => baris.Aksi.Count > 0);
        bool adaTap = Baris.Any(baris => baris.PerintahTap is not null);

        var tabel = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };

        tabel.Add(BuatAreaData(adaAksi, adaTap), 0, 0);

        if (adaAksi)
        {
            tabel.Add(BuatAreaAksi(), 1, 0);
        }

        Content = tabel;
    }

    private View BuatAreaData(bool adaAksi, bool adaTap)
    {
        var isi = new VerticalStackLayout { Spacing = 0 };

        var header = new HorizontalStackLayout
        {
            Spacing = SpacingKolom,
            HeightRequest = TinggiHeader,
            Padding = new Thickness(PaddingHorizontal, 0)
        };

        foreach (var kolom in Kolom)
        {
            var label = Gaya(new Label
            {
                Text = kolom.Nama,
                WidthRequest = kolom.Lebar,
                HorizontalTextAlignment = kolom.Rata,
                VerticalTextAlignment = TextAlignment.Center
            }, "TableHeader");
            label.Padding = 0;
            header.Add(label);
        }

        isi.Add(new Border
        {
            BackgroundColor = Warna("SurfaceAlt"),
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle
            {
                CornerRadius = adaAksi
                    ? new CornerRadius(8, 0, 0, 8)
                    : new CornerRadius(8)
            },
            Content = header
        });

        foreach (var baris in Baris)
        {
            var deret = new HorizontalStackLayout
            {
                Spacing = SpacingKolom,
                HeightRequest = baris.Tinggi,
                Padding = new Thickness(PaddingHorizontal, 0)
            };

            foreach (var sel in baris.Sel)
            {
                var tampilan = BuatSel(sel);

                if (sel.PerintahTap is not null)
                {
                    tampilan.GestureRecognizers.Add(new TapGestureRecognizer
                    {
                        Command = sel.PerintahTap,
                        CommandParameter = sel.ParameterTap
                    });
                }

                deret.Add(tampilan);
            }

            if (adaTap && baris.PerintahTap is not null)
            {
                deret.GestureRecognizers.Add(new TapGestureRecognizer
                {
                    Command = baris.PerintahTap,
                    CommandParameter = baris.ParameterTap
                });
            }

            isi.Add(deret);
            isi.Add(new BoxView { HeightRequest = 1, Color = Warna("BorderSoft") });
        }

        return new ScrollView
        {
            Orientation = ScrollOrientation.Horizontal,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Default,
            Content = isi
        };
    }

    private View BuatAreaAksi()
    {
        var isi = new VerticalStackLayout { Spacing = 0, WidthRequest = LebarAksi };

        var header = new Label
        {
            Text = JudulAksi,
            HeightRequest = TinggiHeader,
            VerticalTextAlignment = TextAlignment.Center,
            HorizontalTextAlignment = TextAlignment.Start
        };
        Gaya(header, "TableHeader");
        header.Padding = 0;

        isi.Add(new Border
        {
            BackgroundColor = Warna("SurfaceAlt"),
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(0, 8, 8, 0) },
            Content = new HorizontalStackLayout
            {
                Padding = new Thickness(PaddingHorizontal, 0),
                Children = { header }
            }
        });

        foreach (var baris in Baris)
        {
            var deret = new HorizontalStackLayout
            {
                Spacing = 6,
                HeightRequest = baris.Tinggi,
                Padding = new Thickness(PaddingHorizontal, 0),
                VerticalOptions = LayoutOptions.Center
            };

            foreach (var aksi in baris.Aksi)
            {
                deret.Add(Gaya(new Button
                {
                    Text = aksi.Teks,
                    FontSize = aksi.UkuranFont,
                    HeightRequest = aksi.Tinggi,
                    Padding = new Thickness(8, 0),
                    IsEnabled = aksi.Tersedia,
                    Command = aksi.Perintah,
                    CommandParameter = aksi.Parameter,
                    VerticalOptions = LayoutOptions.Center
                }, aksi.Gaya));
            }

            isi.Add(deret);
            isi.Add(new BoxView { HeightRequest = 1, Color = Warna("BorderSoft") });
        }

        return isi;
    }

    private View BuatSel(TabelSel sel)
    {
        switch (sel.Jenis)
        {
            case TabelSelJenis.Avatar:
                var avatar = new Border
                {
                    WidthRequest = 36,
                    HeightRequest = 36,
                    StrokeThickness = 0,
                    StrokeShape = new RoundRectangle { CornerRadius = 18 },
                    BackgroundColor = sel.WarnaLatar ?? Warna("AvatarBackground"),
                    VerticalOptions = LayoutOptions.Center
                };
                avatar.Content = new Label
                {
                    Text = sel.Teks,
                    TextColor = sel.Warna,
                    FontFamily = sel.FontFamily,
                    FontSize = sel.UkuranFont,
                    HorizontalTextAlignment = TextAlignment.Center,
                    VerticalTextAlignment = TextAlignment.Center
                };
                return new Grid
                {
                    WidthRequest = sel.Lebar,
                    Children = { avatar }
                };

            case TabelSelJenis.Badge:
                var badge = new Border
                {
                    WidthRequest = sel.Lebar,
                    StrokeThickness = 0,
                    StrokeShape = new RoundRectangle { CornerRadius = 8 },
                    BackgroundColor = sel.WarnaLatar ?? Warna("SurfaceAlt"),
                    Padding = new Thickness(8, 4),
                    HorizontalOptions = LayoutOptions.Start,
                    VerticalOptions = LayoutOptions.Center
                };
                badge.Content = new Label
                {
                    Text = sel.Teks,
                    TextColor = sel.Warna,
                    FontFamily = sel.FontFamily,
                    FontSize = sel.UkuranFont,
                    HorizontalTextAlignment = sel.Rata,
                    LineBreakMode = LineBreakMode.TailTruncation
                };
                return badge;

            default:
                var selTeks = new VerticalStackLayout
                {
                    WidthRequest = sel.Lebar,
                    Spacing = 1,
                    VerticalOptions = LayoutOptions.Center
                };
                selTeks.Add(new Label
                {
                    Text = sel.Teks,
                    TextColor = sel.Warna,
                    FontFamily = sel.FontFamily,
                    FontSize = sel.UkuranFont,
                    HorizontalTextAlignment = sel.Rata,
                    LineBreakMode = LineBreakMode.TailTruncation
                });
                if (sel.AdaSubTeks)
                {
                    selTeks.Add(new Label
                    {
                        Text = sel.SubTeks,
                        TextColor = Warna("TextSecondary"),
                        FontSize = 10.5,
                        HorizontalTextAlignment = sel.Rata,
                        LineBreakMode = LineBreakMode.TailTruncation
                    });
                }

                return selTeks;
        }
    }

    private static T Gaya<T>(T elemen, string kunci) where T : VisualElement
    {
        if (Application.Current?.Resources.TryGetValue(kunci, out var nilai) == true && nilai is Style gaya)
        {
            elemen.Style = gaya;
        }

        return elemen;
    }

    private static Color Warna(string kunci) =>
        Application.Current?.Resources.TryGetValue(kunci, out var nilai) == true && nilai is Color warna
            ? warna
            : Colors.Gray;
}
