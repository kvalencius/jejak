using AbsensiSales.HR.ViewModels;

namespace AbsensiSales.HR.Views;

public partial class ApprovalTokoBaruPage : ContentPage
{
    private readonly ApprovalTokoBaruViewModel _viewModel;
    private bool _sudahDimuat;

    public ApprovalTokoBaruPage(ApprovalTokoBaruViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (_sudahDimuat)
        {
            return;
        }

        _sudahDimuat = true;
        await _viewModel.MuatAsync();
    }
}
