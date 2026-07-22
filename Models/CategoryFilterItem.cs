using CommunityToolkit.Mvvm.ComponentModel;

namespace Notepad.Models;

/// <summary>
/// 分类筛选标签项（包装字符串，支持选中状态绑定）
/// </summary>
public partial class CategoryFilterItem : ObservableObject
{
    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private bool _isSelected;
}
