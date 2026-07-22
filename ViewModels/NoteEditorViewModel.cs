using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Notepad.Models;
using Notepad.Services;
using System.Collections.ObjectModel;

namespace Notepad.ViewModels;

/// <summary>
/// 笔记编辑页面 ViewModel，支持富媒体附件和分类选择
/// </summary>
public partial class NoteEditorViewModel : ObservableObject
{
    private readonly YamlNoteService _noteService;

    /// <summary>现有笔记 ID（编辑模式），新建时为 null</summary>
    private string? _noteId;

    /// <summary>草稿 ID，用于新建笔记时预分配媒体存储目录</summary>
    private readonly string _draftNoteId;

    /// <summary>当前有效 ID（编辑用 noteId，新建用 draftNoteId）</summary>
    private string CurrentId => _noteId ?? _draftNoteId;

    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    private string _content = string.Empty;

    [ObservableProperty]
    private string _selectedCategory = "默认";

    [ObservableProperty]
    private bool _isPinned;

    [ObservableProperty]
    private List<string> _categories = [];

    /// <summary>附件列表</summary>
    public ObservableCollection<MediaAttachment> Attachments { get; } = [];

    /// <summary>是否有附件</summary>
    [ObservableProperty]
    private bool _hasAttachments;

    public NoteEditorViewModel(YamlNoteService noteService)
    {
        _noteService = noteService;
        _draftNoteId = Guid.NewGuid().ToString("N")[..12];
        Categories = [.. noteService.Categories];

        Attachments.CollectionChanged += (_, _) =>
            HasAttachments = Attachments.Count > 0;
    }

    /// <summary>
    /// 加载已有笔记用于编辑
    /// </summary>
    public void LoadNote(string noteId)
    {
        var note = _noteService.GetNote(noteId);
        if (note is null)
            return;

        _noteId = note.Id;
        Title = note.Title;
        Content = note.Content;
        SelectedCategory = note.Category;
        IsPinned = note.IsPinned;

        Attachments.Clear();
        foreach (var att in note.Attachments)
            Attachments.Add(att);
    }

    /// <summary>
    /// 刷新分类列表（从服务同步）
    /// </summary>
    public void RefreshCategories()
    {
        Categories = [.. _noteService.Categories];
        // 如果当前选中的分类已被删除，回退到"默认"
        if (!Categories.Contains(SelectedCategory))
            SelectedCategory = "默认";
    }

    /// <summary>
    /// 清理新建笔记未保存的草稿媒体文件
    /// </summary>
    public void CleanupDraft()
    {
        if (_noteId is null && Attachments.Count > 0)
            _noteService.DeleteNoteMedia(_draftNoteId);
    }

    // ==================== 媒体附件命令 ====================

    /// <summary>
    /// 弹出附件选择菜单，拍照 / 相册 / 视频 / 取消
    /// </summary>
    [RelayCommand]
    private async Task AddMediaAsync()
    {
        var action = await Shell.Current.DisplayActionSheetAsync(
            "添加附件", "取消", null,
            "📷 拍照", "🖼️ 从相册选择图片",
            "🎬 录制视频", "🎞️ 从相册选择视频");

        switch (action)
        {
            case "📷 拍照":
                await CapturePhotoAsync();
                break;
            case "🖼️ 从相册选择图片":
                await PickImageAsync();
                break;
            case "🎬 录制视频":
                await CaptureVideoAsync();
                break;
            case "🎞️ 从相册选择视频":
                await PickVideoAsync();
                break;
        }
    }

    private async Task CapturePhotoAsync()
    {
        try
        {
            if (!MediaPicker.Default.IsCaptureSupported)
            {
                await Shell.Current.DisplayAlertAsync("提示", "此设备不支持拍照", "确定");
                return;
            }
            var photo = await MediaPicker.Default.CapturePhotoAsync();
            if (photo is null) return;
            var att = await _noteService.CopyMediaFileAsync(CurrentId, photo.FullPath, MediaType.Image);
            Attachments.Add(att);
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync("错误", $"拍照失败：{ex.Message}", "确定");
        }
    }

    private async Task CaptureVideoAsync()
    {
        try
        {
            if (!MediaPicker.Default.IsCaptureSupported)
            {
                await Shell.Current.DisplayAlertAsync("提示", "此设备不支持录制视频", "确定");
                return;
            }
            var video = await MediaPicker.Default.CaptureVideoAsync();
            if (video is null) return;
            var att = await _noteService.CopyMediaFileAsync(CurrentId, video.FullPath, MediaType.Video);
            Attachments.Add(att);
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync("错误", $"录制视频失败：{ex.Message}", "确定");
        }
    }

    private async Task PickImageAsync()
    {
        try
        {
            var results = await MediaPicker.Default.PickPhotosAsync();
            if (results is null) return;
            foreach (var result in results)
            {
                var att = await _noteService.CopyMediaFileAsync(CurrentId, result.FullPath, MediaType.Image);
                Attachments.Add(att);
            }
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync("错误", $"选择图片失败：{ex.Message}", "确定");
        }
    }

    private async Task PickVideoAsync()
    {
        try
        {
            var results = await MediaPicker.Default.PickVideosAsync();
            if (results is null) return;
            foreach (var result in results)
            {
                var att = await _noteService.CopyMediaFileAsync(CurrentId, result.FullPath, MediaType.Video);
                Attachments.Add(att);
            }
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync("错误", $"选择视频失败：{ex.Message}", "确定");
        }
    }

    [RelayCommand]
    private void RemoveAttachment(MediaAttachment attachment)
    {
        if (attachment is null) return;

        // 删除文件
        var fullPath = attachment.FullPath;
        try { if (File.Exists(fullPath)) File.Delete(fullPath); } catch { }

        Attachments.Remove(attachment);
    }

    [RelayCommand]
    private async Task OpenAttachmentAsync(MediaAttachment attachment)
    {
        if (attachment is null) return;

        var fullPath = attachment.FullPath;
        if (!File.Exists(fullPath))
        {
            await Shell.Current.DisplayAlertAsync("提示", "文件不存在，可能已被删除", "确定");
            return;
        }

        try
        {
            await Launcher.Default.OpenAsync(new OpenFileRequest
            {
                File = new ReadOnlyFile(fullPath)
            });
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync("错误", $"无法打开：{ex.Message}", "确定");
        }
    }

    // ==================== 保存 / 删除 ====================

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(Title) && string.IsNullOrWhiteSpace(Content) && Attachments.Count == 0)
        {
            await Shell.Current.DisplayAlertAsync("提示", "标题、内容和附件不能都为空", "确定");
            return;
        }

        var title = string.IsNullOrWhiteSpace(Title) ? "无标题" : Title.Trim();
        var attachmentList = Attachments.ToList();

        if (_noteId is not null)
        {
            await _noteService.UpdateNoteAsync(_noteId, title, Content, SelectedCategory, IsPinned, attachmentList);
        }
        else
        {
            await _noteService.AddNoteAsync(_draftNoteId, title, Content, SelectedCategory, attachmentList);
            _noteId = _draftNoteId; // 标记为已保存，CleanupDraft 不再删除
        }

        await Shell.Current.GoToAsync("..");
    }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (_noteId is null)
            return;

        var confirm = await Shell.Current.DisplayAlertAsync("确认", "确定要删除这条笔记吗？", "删除", "取消");
        if (confirm)
        {
            await _noteService.DeleteNoteAsync(_noteId);
            await Shell.Current.GoToAsync("..");
        }
    }
}
