using Notepad.Views;

namespace Notepad;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        // 注册页面路由
        Routing.RegisterRoute("editor", typeof(NoteEditorPage));
        Routing.RegisterRoute("categories", typeof(CategoryManagePage));
    }
}
