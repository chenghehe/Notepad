using System.Collections.ObjectModel;

namespace Notepad.Models;

/// <summary>
/// 笔记数据模型
/// </summary>
public class Note
{
    /// <summary>笔记唯一标识</summary>
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..12];

    /// <summary>笔记标题</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>笔记正文内容</summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>所属分类</summary>
    public string Category { get; set; } = "默认";

    /// <summary>是否置顶</summary>
    public bool IsPinned { get; set; }

    /// <summary>创建时间</summary>
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    /// <summary>最后修改时间</summary>
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    /// <summary>附件列表（图片 / 视频）</summary>
    public List<MediaAttachment> Attachments { get; set; } = [];

    /// <summary>内容预览（用于列表卡片展示）</summary>
    public string Preview => Content.Length > 80 ? Content[..80] + "..." : Content;
}
