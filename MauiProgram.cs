using Microsoft.Extensions.Logging;
using Notepad.Services;
using Notepad.ViewModels;
using Notepad.Views;

namespace Notepad;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        // 注册服务（单例，整个应用生命周期共享数据）
        builder.Services.AddSingleton<YamlNoteService>();

        // 注册 ViewModels
        builder.Services.AddSingleton<MainViewModel>();
        builder.Services.AddTransient<NoteEditorViewModel>();
        builder.Services.AddTransient<CategoryManageViewModel>();

        // 注册 Pages
        builder.Services.AddSingleton<MainPage>();
        builder.Services.AddTransient<NoteEditorPage>();
        builder.Services.AddTransient<CategoryManagePage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
