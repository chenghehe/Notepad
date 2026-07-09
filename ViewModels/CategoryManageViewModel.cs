using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Notepad.Services;

namespace Notepad.ViewModels;

/// <summary>
/// 分类管理页面 ViewModel
/// </summary>
public partial class CategoryManageViewModel : ObservableObject
{
    private readonly YamlNoteService _noteService;

    [ObservableProperty]
    private ObservableCollection<string> _categories = [];

    public CategoryManageViewModel(YamlNoteService noteService)
    {
        _noteService = noteService;
        Refresh();
    }

    /// <summary>
    /// 刷新分类列表
    /// </summary>
    public void Refresh()
    {
        Categories = new ObservableCollection<string>(
            _noteService.Categories.Where(c => c != "默认"));
    }

    /// <summary>
    /// 添加分类
    /// </summary>
    [RelayCommand]
    private async Task AddCategoryAsync()
    {
        var name = await Shell.Current.DisplayPromptAsync(
            "添加分类", "请输入分类名称：", "确定", "取消",
            placeholder: "例如：旅行、读书...",
            maxLength: 20);

        if (string.IsNullOrWhiteSpace(name))
            return;

        var trimmed = name.Trim();
        if (_noteService.Categories.Contains(trimmed))
        {
            await Shell.Current.DisplayAlertAsync("提示", $"分类「{trimmed}」已存在", "确定");
            return;
        }

        await _noteService.AddCategoryAsync(trimmed);
        Refresh();
    }

    /// <summary>
    /// 重命名分类
    /// </summary>
    [RelayCommand]
    private async Task RenameCategoryAsync(string oldName)
    {
        if (string.IsNullOrWhiteSpace(oldName) || oldName == "默认")
            return;

        var newName = await Shell.Current.DisplayPromptAsync(
            "重命名分类", $"为「{oldName}」输入新名称：", "确定", "取消",
            initialValue: oldName,
            maxLength: 20);

        if (string.IsNullOrWhiteSpace(newName) || newName.Trim() == oldName)
            return;

        var trimmed = newName.Trim();
        if (_noteService.Categories.Contains(trimmed))
        {
            await Shell.Current.DisplayAlertAsync("提示", $"分类「{trimmed}」已存在", "确定");
            return;
        }

        await _noteService.RenameCategoryAsync(oldName, trimmed);
        Refresh();
    }

    /// <summary>
    /// 删除分类（笔记自动移到"默认"）
    /// </summary>
    [RelayCommand]
    private async Task DeleteCategoryAsync(string name)
    {
        if (name == "默认")
            return;

        var confirm = await Shell.Current.DisplayAlertAsync(
            "确认删除",
            $"删除分类「{name}」后，该分类下的笔记将移至「默认」。\n确定删除？",
            "删除", "取消");

        if (!confirm)
            return;

        await _noteService.DeleteCategoryAsync(name);
        Refresh();
    }
}
