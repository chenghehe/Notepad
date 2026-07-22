using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Notepad.Models;
using Notepad.Services;

namespace Notepad.ViewModels;

/// <summary>
/// 主页 ViewModel，管理笔记列表、搜索、分类筛选、置顶等
/// </summary>
public partial class MainViewModel : ObservableObject
{
    private readonly YamlNoteService _noteService;

    private bool _isRefreshing;

    /// <summary>所有分类筛选标签（含"全部"选项）</summary>
    public ObservableCollection<CategoryFilterItem> CategoryFilters { get; } = [];

    /// <summary>当前显示的笔记列表</summary>
    [ObservableProperty]
    private ObservableCollection<Note> _notes = [];

    /// <summary>搜索关键词</summary>
    [ObservableProperty]
    private string _searchText = string.Empty;

    /// <summary>当前选中的分类筛选</summary>
    [ObservableProperty]
    private string _selectedCategory = "全部";

    public MainViewModel(YamlNoteService noteService)
    {
        _noteService = noteService;
        RefreshCategoryFilters();
        RefreshNotes();
    }

    /// <summary>
    /// 刷新分类筛选列表（不触发 SelectedCategoryChanged）
    /// </summary>
    private void RefreshCategoryFilters()
    {
        var expected = new List<string> { "全部" };
        expected.AddRange(_noteService.Categories);

        // 如果数量或顺序变了，整体重建
        var current = CategoryFilters.Select(f => f.Name).ToList();
        if (!current.SequenceEqual(expected))
        {
            CategoryFilters.Clear();
            foreach (var name in expected)
                CategoryFilters.Add(new CategoryFilterItem { Name = name });
        }

        // 更新选中状态
        foreach (var item in CategoryFilters)
            item.IsSelected = item.Name == SelectedCategory;
    }

    /// <summary>
    /// 点击分类筛选标签时调用
    /// </summary>
    [RelayCommand]
    private void SelectCategory(string categoryName)
    {
        if (string.IsNullOrEmpty(categoryName))
            return;

        SelectedCategory = categoryName;

        // 更新 UI 选中状态
        foreach (var item in CategoryFilters)
            item.IsSelected = item.Name == categoryName;
    }

    /// <summary>
    /// 刷新笔记列表（根据搜索词和分类筛选）
    /// </summary>
    public void RefreshNotes()
    {
        if (_isRefreshing) return;
        _isRefreshing = true;

        try
        {
            RefreshCategoryFilters();
            var results = _noteService.Search(SearchText, SelectedCategory);
            Notes = new ObservableCollection<Note>(results);
        }
        finally
        {
            _isRefreshing = false;
        }
    }

    /// <summary>
    /// 搜索文本变化时触发
    /// </summary>
    partial void OnSearchTextChanged(string value)
    {
        RefreshNotes();
    }

    /// <summary>
    /// 分类筛选变化时触发
    /// </summary>
    partial void OnSelectedCategoryChanged(string value)
    {
        if (_isRefreshing) return;
        RefreshNotes();
    }

    /// <summary>
    /// 跳转到新建笔记页面
    /// </summary>
    [RelayCommand]
    private async Task AddNoteAsync()
    {
        await Shell.Current.GoToAsync("editor");
    }

    /// <summary>
    /// 点击笔记进入编辑
    /// </summary>
    [RelayCommand]
    private async Task EditNoteAsync(Note note)
    {
        if (note is null)
            return;

        await Shell.Current.GoToAsync($"editor?noteId={note.Id}");
    }

    /// <summary>
    /// 切换笔记置顶状态
    /// </summary>
    [RelayCommand]
    private async Task TogglePinAsync(Note note)
    {
        if (note is null)
            return;

        await _noteService.TogglePinAsync(note.Id);
        RefreshNotes();
    }

    /// <summary>
    /// 跳转到分类管理页面
    /// </summary>
    [RelayCommand]
    private async Task ManageCategoriesAsync()
    {
        await Shell.Current.GoToAsync("categories");
    }

    /// <summary>
    /// 删除笔记
    /// </summary>
    [RelayCommand]
    private async Task DeleteNoteAsync(Note note)
    {
        if (note is null)
            return;

        var confirm = await Shell.Current.DisplayAlertAsync("确认", $"确定要删除「{note.Title}」吗？", "删除", "取消");
        if (confirm)
        {
            await _noteService.DeleteNoteAsync(note.Id);
            RefreshNotes();
        }
    }
}
