using Notepad.Models;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace Notepad.Services;

/// <summary>
/// 基于 YAML 本地文件的笔记存储服务（异步 I/O），支持媒体附件和分类管理
/// </summary>
public class YamlNoteService
{
    private readonly string _dataDir;
    private readonly string _dataFilePath;

    private readonly IDeserializer _deserializer;
    private readonly ISerializer _serializer;

    public List<Note> Notes { get; private set; } = [];
    public List<string> Categories { get; private set; } = ["默认", "个人", "工作", "学习", "生活", "旅行"];

    private bool _loaded;
    private readonly object _loadLock = new();

    public YamlNoteService()
    {
        _dataDir = FileSystem.AppDataDirectory;
        Directory.CreateDirectory(_dataDir);
        _dataFilePath = Path.Combine(_dataDir, "notepad_data.yaml");

        _deserializer = new DeserializerBuilder()
            .WithNamingConvention(UnderscoredNamingConvention.Instance)
            .IgnoreUnmatchedProperties()
            .Build();

        _serializer = new SerializerBuilder()
            .WithNamingConvention(UnderscoredNamingConvention.Instance)
            .Build();

        // 构造器不做同步 I/O，首次访问时懒加载
    }

    // ==================== 数据持久化 ====================

    /// <summary>确保数据已加载（首次调用时异步读取文件）</summary>
    private async Task EnsureLoadedAsync()
    {
        if (_loaded)
            return;

        lock (_loadLock)
        {
            if (_loaded)
                return;
        }

        if (!File.Exists(_dataFilePath))
        {
            _loaded = true;
            return;
        }

        try
        {
            var yaml = await File.ReadAllTextAsync(_dataFilePath);
            if (!string.IsNullOrWhiteSpace(yaml))
            {
                var data = _deserializer.Deserialize<DataFile>(yaml);
                Notes = data?.Notes ?? [];
                if (data?.Categories is { Count: > 0 })
                    Categories = data.Categories;

                foreach (var note in Notes)
                    note.Attachments ??= [];
            }
        }
        catch
        {
            Notes = [];
        }
        finally
        {
            _loaded = true;
        }
    }

    /// <summary>同步后备加载（供非 async 方法调用）</summary>
    private void EnsureLoaded()
    {
        if (_loaded)
            return;

        lock (_loadLock)
        {
            if (_loaded)
                return;
        }

        if (!File.Exists(_dataFilePath))
        {
            _loaded = true;
            return;
        }

        try
        {
            var yaml = File.ReadAllText(_dataFilePath);
            if (!string.IsNullOrWhiteSpace(yaml))
            {
                var data = _deserializer.Deserialize<DataFile>(yaml);
                Notes = data?.Notes ?? [];
                if (data?.Categories is { Count: > 0 })
                    Categories = data.Categories;

                foreach (var note in Notes)
                    note.Attachments ??= [];
            }
        }
        catch
        {
            Notes = [];
        }
        finally
        {
            _loaded = true;
        }
    }

    /// <summary>重新从磁盘加载数据（强制重新读取）</summary>
    public async Task LoadAsync()
    {
        _loaded = false;
        await EnsureLoadedAsync();
    }

    public async Task SaveAsync()
    {
        await EnsureLoadedAsync();
        var data = new DataFile
        {
            Categories = Categories,
            Notes = Notes
        };
        var yaml = _serializer.Serialize(data);
        await File.WriteAllTextAsync(_dataFilePath, yaml);
    }

    // ==================== 笔记 CRUD（异步 I/O） ====================

    public async Task<Note> AddNoteAsync(string id, string title, string content, string category, List<MediaAttachment> attachments)
    {
        await EnsureLoadedAsync();
        var note = new Note
        {
            Id = id,
            Title = title,
            Content = content,
            Category = category,
            Attachments = attachments,
            CreatedAt = DateTime.Now,
            UpdatedAt = DateTime.Now
        };

        Notes.Add(note);
        await SaveAsync();
        return note;
    }

    public async Task<Note?> UpdateNoteAsync(string id, string title, string content, string category, bool isPinned, List<MediaAttachment> attachments)
    {
        await EnsureLoadedAsync();
        var note = Notes.FirstOrDefault(n => n.Id == id);
        if (note is null)
            return null;

        // 清理已被删除的附件
        var removed = note.Attachments
            .Where(old => !attachments.Any(a => a.Id == old.Id))
            .ToList();
        foreach (var att in removed)
            DeleteAttachmentFile(att);

        note.Title = title;
        note.Content = content;
        note.Category = category;
        note.IsPinned = isPinned;
        note.Attachments = attachments;
        note.UpdatedAt = DateTime.Now;

        await SaveAsync();
        return note;
    }

    public async Task<bool> DeleteNoteAsync(string id)
    {
        await EnsureLoadedAsync();
        var note = Notes.FirstOrDefault(n => n.Id == id);
        if (note is null)
            return false;

        DeleteNoteMedia(id);
        Notes.Remove(note);
        await SaveAsync();
        return true;
    }

    public async Task<bool> TogglePinAsync(string id)
    {
        await EnsureLoadedAsync();
        var note = Notes.FirstOrDefault(n => n.Id == id);
        if (note is null)
            return false;

        note.IsPinned = !note.IsPinned;
        await SaveAsync();
        return note.IsPinned;
    }

    public Note? GetNote(string id)
    {
        EnsureLoaded();
        return Notes.FirstOrDefault(n => n.Id == id);
    }

    public List<Note> Search(string keyword, string? category = null)
    {
        EnsureLoaded();
        var query = Notes.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            query = query.Where(n =>
                n.Title.Contains(keyword, StringComparison.CurrentCultureIgnoreCase) ||
                n.Content.Contains(keyword, StringComparison.CurrentCultureIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(category) && category != "全部")
            query = query.Where(n => n.Category == category);

        return query
            .OrderByDescending(n => n.IsPinned)
            .ThenByDescending(n => n.UpdatedAt)
            .ToList();
    }

    // ==================== 媒体文件管理 ====================

    /// <summary>异步复制外部文件到应用媒体目录</summary>
    public async Task<MediaAttachment> CopyMediaFileAsync(string noteId, string sourceFilePath, MediaType type)
    {
            var attachmentId = Guid.NewGuid().ToString("N")[..8];
            var fileName = Path.GetFileName(sourceFilePath);
            var relativeDir = Path.Combine("media", noteId);
            var relativePath = Path.Combine(relativeDir, $"{attachmentId}_{fileName}");

            var fullDir = Path.Combine(_dataDir, relativeDir);
            Directory.CreateDirectory(fullDir);

            var fullPath = Path.Combine(_dataDir, relativePath);

            await using var sourceStream = new FileStream(sourceFilePath, FileMode.Open, FileAccess.Read);
            await using var destStream = new FileStream(fullPath, FileMode.Create, FileAccess.Write);
            await sourceStream.CopyToAsync(destStream);

            return new MediaAttachment
            {
                Id = attachmentId,
                FileName = fileName,
                Type = type,
                LocalPath = relativePath
            };
    }

    /// <summary>删除笔记的所有媒体文件（不涉及 YAML，无需 async）</summary>
    public void DeleteNoteMedia(string noteId)
    {
        try
        {
            var dir = Path.Combine(_dataDir, "media", noteId);
            if (Directory.Exists(dir))
                Directory.Delete(dir, recursive: true);
        }
        catch { }
    }

    private static void DeleteAttachmentFile(MediaAttachment attachment)
    {
        try
        {
            var fullPath = attachment.FullPath;
            if (File.Exists(fullPath))
                File.Delete(fullPath);
        }
        catch { }
    }

    // ==================== 分类管理 ====================

    public async Task<bool> AddCategoryAsync(string name)
    {
        await EnsureLoadedAsync();
        name = name.Trim();
        if (string.IsNullOrWhiteSpace(name) || Categories.Contains(name))
            return false;

        Categories.Add(name);
        await SaveAsync();
        return true;
    }

    public async Task<bool> RenameCategoryAsync(string oldName, string newName)
    {
        await EnsureLoadedAsync();
        newName = newName.Trim();
        if (string.IsNullOrWhiteSpace(newName) || oldName == newName)
            return false;

        if (oldName == "默认")
            return false;

        if (Categories.Contains(newName))
            return false;

        var index = Categories.IndexOf(oldName);
        if (index < 0)
            return false;

        Categories[index] = newName;
        foreach (var note in Notes.Where(n => n.Category == oldName))
            note.Category = newName;

        await SaveAsync();
        return true;
    }

    public async Task<bool> DeleteCategoryAsync(string name)
    {
        await EnsureLoadedAsync();
        if (name == "默认" || !Categories.Contains(name))
            return false;

        Categories.Remove(name);
        foreach (var note in Notes.Where(n => n.Category == name))
            note.Category = "默认";

        await SaveAsync();
        return true;
    }
}

internal class DataFile
{
    public List<Note> Notes { get; set; } = [];
    public List<string> Categories { get; set; } = [];
}
