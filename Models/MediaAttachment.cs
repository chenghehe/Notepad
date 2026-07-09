using YamlDotNet.Serialization;

namespace Notepad.Models;

public enum MediaType { Image, Video }

public class MediaAttachment
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string FileName { get; set; } = string.Empty;
    public MediaType Type { get; set; }

    /// <summary>相对存储路径（相对于 AppDataDirectory），YAML 持久化</summary>
    public string LocalPath { get; set; } = string.Empty;

    // === 以下为运行时计算属性，不序列化到 YAML ===

    [YamlIgnore]
    public string FullPath => Path.Combine(FileSystem.AppDataDirectory, LocalPath);

    [YamlIgnore]
    public bool IsImage => Type == MediaType.Image;

    [YamlIgnore]
    public bool IsVideo => Type == MediaType.Video;

    [YamlIgnore]
    public bool FileExists => File.Exists(FullPath);
}
