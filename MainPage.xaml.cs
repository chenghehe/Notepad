using Notepad.ViewModels;

namespace Notepad;

public partial class MainPage : ContentPage
{
    private readonly MainViewModel _viewModel;

    public MainPage(MainViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        // 每次返回页面时刷新笔记列表
        _viewModel.RefreshNotes();
    }
}
