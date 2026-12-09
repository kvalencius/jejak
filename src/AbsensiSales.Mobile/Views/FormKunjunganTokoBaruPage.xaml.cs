using AbsensiSales.Mobile.ViewModels;

namespace AbsensiSales.Mobile.Views;

public partial class FormKunjunganTokoBaruPage : ContentPage
{
    private readonly FormKunjunganTokoBaruViewModel _viewModel;

    public FormKunjunganTokoBaruPage(FormKunjunganTokoBaruViewModel viewModel)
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
