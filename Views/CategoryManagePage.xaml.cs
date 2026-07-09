using Notepad.ViewModels;

namespace Notepad.Views;

public partial class CategoryManagePage : ContentPage
{
    private readonly CategoryManageViewModel _viewModel;

    public CategoryManagePage(CategoryManageViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.Refresh();
    }
}
