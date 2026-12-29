using MsBox.Avalonia;
using MsBox.Avalonia.Enums;
using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace SkyCoopInstaller
{
    public static class Updater
    {
        public static async Task CheckForUpdate()
        {
            string[] args = Environment.GetCommandLineArgs();
            if (args.GetLength(0) > 0)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (args[i].Contains("--instcopy"))
                    {
                        string[] sargs = args[i].Split('|');
                        if(sargs.Length == 3 && int.TryParse(sargs[1], out int cid))
                            Updater.CopyUpdate(cid, sargs[2]);
                        return;
                    }
                    else if(args[i].Contains("--instdel"))
                    {
                        string[] sargs = args[i].Split('|');
                        if (sargs.Length == 3 && int.TryParse(sargs[1], out int did))
                            Updater.DelUpdate(did, sargs[2]);
                        return;
                    }
                }
            }

            if (FileManager.m_LatestInstallerVersion.Replace("\n", "") != BuildInfo.Version)
            {
                string extension = OperatingSystem.IsWindows() ? "exe" : OperatingSystem.IsLinux() ? "linux" : OperatingSystem.IsMacOS() ? "app" : "";
                string downloadedPath = @$"{FileManager.m_TempPath}/SkyCoopInstaller.{extension}";

                try
                {
                    await FastDownloader.DownloadFileAsync($"{GithubManager.LatestInstllaerExe}.{extension}", downloadedPath);
                }
                catch (Exception ex)
                {
                    await MessageBoxManager.GetMessageBoxStandard("ERROR",
                                $"Error while download installer update:\n{ex.Message}",
                                ButtonEnum.Ok, Icon.Error).ShowAsPopupAsync(Program.mainWindow);
                    Environment.Exit(1);
                    return;
                }

                if (Environment.ProcessPath != null)
                {
                    if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
                        File.SetUnixFileMode(downloadedPath,
                            UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

                    Process.Start(new ProcessStartInfo(downloadedPath,
                        $"--instcopy|{Environment.ProcessId}|{Environment.ProcessPath}"));
                    Environment.Exit(1);
                }
            }
        }

        public static async void CopyUpdate(int processId, string path)
        {
            try
            {
                var prevProc = TryGetProcessById(processId);
                if (prevProc != null)
                    await prevProc.WaitForExitAsync();
            }
            catch (Exception e)
            {
                await MessageBoxManager.GetMessageBoxStandard("ERROR",
                        e.Message,
                        ButtonEnum.Ok, Icon.Error).ShowAsPopupAsync(Program.mainWindow);
                Environment.Exit(1);
            }

            if (Environment.ProcessPath != null)
            {
                await FileManager.CopyFile(Environment.ProcessPath, path);
                if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
                    File.SetUnixFileMode(path,
                        UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

                Process.Start(new ProcessStartInfo(path,
                    $"--instdel|{Environment.ProcessId}|{Environment.ProcessPath}"));
                Environment.Exit(1);
            }
        }

        public static async void DelUpdate(int processId, string path)
        {
            try
            {
                var prevProc = TryGetProcessById(processId);
                if (prevProc != null)
                    await prevProc.WaitForExitAsync();
            }
            catch (Exception e)
            {
                await MessageBoxManager.GetMessageBoxStandard("ERROR",
                        e.Message,
                        ButtonEnum.Ok, Icon.Error).ShowAsPopupAsync(Program.mainWindow);
                Environment.Exit(1);
            }

            if (Environment.ProcessPath != null)
                await FileManager.DeleteFile(path);
        }

        private static Process? TryGetProcessById(int pid)
        {
            try
            {
                var proc = Process.GetProcessById(pid);
                return proc.HasExited ? null : proc;
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
