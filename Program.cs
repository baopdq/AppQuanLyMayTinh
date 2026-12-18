namespace TienIchCaiWinAdminLTE;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        if (!IsRunningAsAdministrator())
        {
            RestartAsAdministrator();
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }

    private static bool IsRunningAsAdministrator()
    {
        using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
        var principal = new System.Security.Principal.WindowsPrincipal(identity);
        return principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
    }

    private static void RestartAsAdministrator()
    {
        var executablePath = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(executablePath))
        {
            return;
        }

        var startInfo = new System.Diagnostics.ProcessStartInfo
        {
            FileName = executablePath,
            UseShellExecute = true,
            Verb = "runas"
        };

        MessageBox.Show(
            "Ứng dụng cần chạy với quyền quản trị viên. Ứng dụng sẽ khởi động lại dưới quyền Administrator.",
            "Yêu cầu quyền quản trị",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning);

        try
        {
            System.Diagnostics.Process.Start(startInfo);
        }
        catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            MessageBox.Show(
                "Bạn đã hủy yêu cầu quyền quản trị. Vui lòng khởi động lại ứng dụng bằng quyền Administrator.",
                "Đã hủy khởi động",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
        catch (System.ComponentModel.Win32Exception)
        {
            MessageBox.Show(
                "Không thể khởi động lại ứng dụng dưới quyền quản trị viên.",
                "Lỗi quyền quản trị",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
