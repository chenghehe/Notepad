using Notepad.ViewModels;

namespace Notepad.Views;

public partial class NoteEditorPage : ContentPage, IQueryAttributable
{
    private readonly NoteEditorViewModel _viewModel;

    public NoteEditorPage(NoteEditorViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
    }

    /// <summary>
    /// 接收导航参数：noteId（编辑模式）或为空（新建模式）
    /// </summary>
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("noteId", out var noteId) && noteId is string id)
        {
            _viewModel.LoadNote(id);
            DeleteBtn.IsVisible = true;
            Title = "编辑笔记";
        }
        else
        {
            DeleteBtn.IsVisible = false;
            Title = "新建笔记";
        }
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        // 每次进入页面时刷新分类列表（可能在其他地方被修改）
        _viewModel.RefreshCategories();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        // 如果离开页面时未保存（新建笔记被取消），清理草稿媒体文件
        // 注意：Save 成功后 _noteId 会被设置，此时不会清理
        _viewModel.CleanupDraft();
    }
}
