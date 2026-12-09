using AbsensiSales.Mobile.ViewModels;

namespace AbsensiSales.Mobile.Views;

public partial class KunjunganTokoBaruPage : ContentPage
{
    private readonly KunjunganTokoBaruViewModel _viewModel;

    public KunjunganTokoBaruPage(KunjunganTokoBaruViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.OnAppearing();
    }
}
