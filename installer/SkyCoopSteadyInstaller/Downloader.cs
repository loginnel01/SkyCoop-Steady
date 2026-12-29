using MsBox.Avalonia;
using MsBox.Avalonia.Enums;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace SkyCoopInstaller;

internal class Downloader
{
    private static List<DownloadQueueElement> m_DownloadQueue;
    private static DownloadQueueElement m_CurrentlyDownloadingFile;
    private static string m_ModVersion;
    public static bool SilentMode = false;
    public static string m_CurrentGamePath = "";
    public class DownloadQueueElement
    {
        public string m_Source = "";
        public string m_nuGetFilePath = "";
        public string m_URL = "";
        public string m_Path = "";
        public string m_FileName = "";
        public bool m_IsZip = false;
        public bool m_IsSingleFile = false;

        public DownloadQueueElement(string url, string path, string filename, bool iszip, bool isSingleFile,
            string source, string nuGetFilePath = "")
        {
            m_URL = url;
            m_Path = path;
            m_FileName = filename;
            m_IsZip = iszip;
            m_IsSingleFile = isSingleFile;

            if (source == "Nuget")
            {
                m_Source = source;
                m_nuGetFilePath= nuGetFilePath;
            }
        }
    }

    public static async void Start(GithubManager.AvalibleRelease release, string gamePath, string melonVersion)
    {
        m_CurrentGamePath = gamePath;
        m_ModVersion = release.m_EternalVersion;
        m_DownloadQueue = new List<DownloadQueueElement>();
        m_CurrentlyDownloadingFile = null;
        m_DownloadQueue.Clear();

        if (!Directory.Exists(FileManager.m_DownLoadTempPath))
        {
            if (System.OperatingSystem.IsWindows())
            {
                Directory.CreateDirectory(FileManager.m_DownLoadTempPath);
            }
            else if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
            {
                Directory.CreateDirectory(FileManager.m_DownLoadTempPath, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            }
        }

        if (!SilentMode)
        {
            Program.mainWindow.ClearInstallLog();
        }

        if (File.Exists(@$"{m_CurrentGamePath}/Mods/SkyCoop.dll")) //legacy check
        {
            Program.mainWindow.AddInstallLog("SkyCoop legacy detected, it will been moved to SkyCoopLegacy folder in game root folder...");
            await FileManager.CopyFilesRecursively(new DirectoryInfo(@$"{m_CurrentGamePath}/MelonLoader"), new DirectoryInfo(@$"{m_CurrentGamePath}/SkyCoopLegacy/MelonLoader"), true);
            await FileManager.CopyFilesRecursively(new DirectoryInfo(@$"{m_CurrentGamePath}/Mods"), new DirectoryInfo(@$"{m_CurrentGamePath}/SkyCoopLegacy/Mods"), true);
            await FileManager.CopyFilesRecursively(new DirectoryInfo(@$"{m_CurrentGamePath}/Plugins"), new DirectoryInfo(@$"{m_CurrentGamePath}/SkyCoopLegacy/Plugins"), true);
            await FileManager.CopyFilesRecursively(new DirectoryInfo(@$"{m_CurrentGamePath}/UserLibs"), new DirectoryInfo(@$"{m_CurrentGamePath}/SkyCoopLegacy/UserLibs"), true);
        }

        if(await FileManager.CreateDirectory(@$"{m_CurrentGamePath}/Plugins"))
        {
            Log("Creating Plugins folder...");
        }
        if (File.Exists(@$"{m_CurrentGamePath}/Plugins/AutoUpdatingPlugin.dll"))
        {
            if (!SilentMode)
            {
                await MessageBoxManager.GetMessageBoxStandard("Information",
                            $"Sky Co-Op {release.m_ReleaseMeta.m_ReleaseName} using specific versions of the dependency mods.\nAutoUpdatingPlugin will be deleted.",
                            ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Warning).ShowAsPopupAsync(Program.mainWindow);
            }

            await FileManager.DeleteFile(@$"{m_CurrentGamePath}/Plugins/AutoUpdatingPlugin.dll");
        }

        if (await FileManager.CreateDirectory(@$"{m_CurrentGamePath}/Mods"))
        {
            Log("Creating Mods folder...");
        }

        if (await FileManager.CreateDirectory(@$"{m_CurrentGamePath}/UserLibs"))
        {
            Log("Creating UserLibs folder...");
        }

        if (!SilentMode)
        {
            Log("Checking currently installed Melonloader...");

            if (MelonChecker.CheckInstalledMelonVersion(m_CurrentGamePath, melonVersion) == false)
            {
                Log($"Melonloader {melonVersion} going to be installed");
                m_DownloadQueue.Add(new DownloadQueueElement(release.m_MelonURL, "", "Melonloader", true, false, "Github"));
            }
            else
            {
                Log($"Melonloader {melonVersion} is already installed, skipping");
                Program.mainWindow.UpdateTotalProgressBar(1);
            }
        }
        else
        {
            Console.WriteLine($"Melonloader {melonVersion} going to be installed");
            m_DownloadQueue.Add(new DownloadQueueElement(release.m_MelonURL, "", "Melonloader", true, false, "Github"));
        }

        m_DownloadQueue.Add(new DownloadQueueElement(release.m_ReleaseMeta.m_DownloadURL, "Mods", "SkyCoop", true, false, "Github"));

        Log($"SkyCoop-Steady {release.m_ReleaseMeta.m_ReleaseName} from {release.m_FromBranch} branch going to be installed");

        foreach (GithubManager.DependenceMeta dependenceMeta in release.m_Dependencies)
        {
            m_DownloadQueue.Add(new DownloadQueueElement(dependenceMeta.m_DownloadURL, dependenceMeta.m_Path, dependenceMeta.m_Name, dependenceMeta.m_IsZip, true, dependenceMeta.m_Source, dependenceMeta.m_nuGetFilePath));
        }

        Log($"Found {release.m_Dependencies.Count} dependencies needed to be installed");

        if (!SilentMode)
        {
            Program.mainWindow.SetMaximumValueProgressBar(release.m_Dependencies.Count + 2);
        }
        DownloadNextFileFromQueue();
    }

    private static void Log(string message)
    {
        if (SilentMode)
        {
            Console.WriteLine(message);
            return;
        }
        Avalonia.Threading.Dispatcher.UIThread.Post(() => Program.mainWindow.AddInstallLog(message));
    }

    private static void ProgressChanged(int percent)
    {
        if (!SilentMode)
        {
            Avalonia.Threading.Dispatcher.UIThread.Post(() => Program.mainWindow.UpdateCurrentFileProgressBar(percent, m_CurrentlyDownloadingFile.m_FileName));
        }
    }

    private static async void DownloadNextFileFromQueue()
    {
        if(m_DownloadQueue.Count > 0)
        {
            m_CurrentlyDownloadingFile = m_DownloadQueue[0];
            m_DownloadQueue.RemoveAt(0);
        }
        else
        {
            m_CurrentlyDownloadingFile = null;
            DownloadingQueueFinished();
            return;
        }

        string FileName = m_CurrentlyDownloadingFile.m_FileName;

        Log($"Downloading {FileName} ...");

        if (m_CurrentlyDownloadingFile.m_IsZip)
        {
            if(m_CurrentlyDownloadingFile.m_Source == "Nuget")
            {
                FileName += ".nupkg";
            }
            else
            {
                FileName += ".zip";
            }
        }
        else
        {
            FileName += ".dll";
        }
        string PathPlusName = $"{FileManager.m_DownLoadTempPath}/{FileName}";

        try
        {
            await FastDownloader.DownloadFileAsync(m_CurrentlyDownloadingFile.m_URL, PathPlusName, ProgressChanged, Log);
        }
        catch (Exception ex)
        {
            CancelDownload(ex.Message);
            return;
        }

        Log($"{m_CurrentlyDownloadingFile.m_FileName} downloaded!");
        await ProcessDownloadedFile();
    }

    private static async Task ProcessDownloadedFile()
    {
        DownloadQueueElement file = m_CurrentlyDownloadingFile;

        if (file.m_IsZip)
        {
            Log($"Unzipping {file.m_FileName}...");

            try
            {
                new ICSharpCode.SharpZipLib.Zip.FastZip().ExtractZip(@$"{FileManager.m_DownLoadTempPath}/{file.m_FileName}.{(file.m_Source == "Nuget" ? "nupkg" : "zip")}",
                    @$"{FileManager.m_DownLoadTempPath}/{file.m_FileName}", null);
            }
            catch(Exception ex)
            {
                CancelDownload(ex.Message);
                return;
            }

            bool copied;
            if(file.m_IsSingleFile)
            {
                copied = await FileManager.CopyFile(@$"{FileManager.m_DownLoadTempPath}/{file.m_FileName}/{(file.m_Source == "Nuget" ? $"{file.m_nuGetFilePath}/" : "")}{file.m_FileName}.dll",
                    @$"{m_CurrentGamePath}/{file.m_Path}/{file.m_FileName}.dll", true);
            }
            else
            {
                copied = await FileManager.CopyFilesRecursively(new DirectoryInfo(@$"{FileManager.m_DownLoadTempPath}/{file.m_FileName}/"),
                    new DirectoryInfo(@$"{m_CurrentGamePath}/{file.m_Path}/"));
            }
            if(!copied)
            {
                CancelDownload("");
                return;
            }

            Log($"{file.m_FileName} successfully extracted!");
        }
        else
        {
            if (file.m_IsSingleFile)
            {
                if(!await FileManager.CopyFile(@$"{FileManager.m_DownLoadTempPath}/{file.m_FileName}.dll",
                    @$"{m_CurrentGamePath}/{file.m_Path}/{file.m_FileName}.dll", true))
                {
                    CancelDownload("");
                    return;
                }
            }
        }

        if (!SilentMode)
        {
            Program.mainWindow.UpdateTotalProgressBar(1);
        }
        DownloadNextFileFromQueue();
    }

    private static void DownloadingQueueFinished()
    {
        FileManager.DeletingDonwloadData();

        try
        {
            System.Diagnostics.Process P = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("netsh", "advfirewall firewall add rule name=\"SkyCoop-Steady Mesh\" dir=in action=allow protocol=UDP localport=37866") { UseShellExecute = false, CreateNoWindow = true });
            P?.WaitForExit(10000);
            Log(P != null && P.ExitCode == 0 ? "Firewall rule added: SkyCoop-Steady Mesh (udp 37866)" : "Firewall rule not added (run the installer as administrator or add it manually)");
        }
        catch (Exception E)
        {
            Log("Firewall rule skipped: " + E.Message);
        }

        if (!SilentMode)
        {
            Program.mainWindow.InstallFinished("Installation", m_ModVersion);
        }
        else
        {
            Console.WriteLine($"Downloader finished version {m_ModVersion}");
            AutoSetup.Installing = false;
        }
    }

    private static async void CancelDownload(string msg)
    {
        m_DownloadQueue.Clear();
        FileManager.DeletingDonwloadData();
        if (!SilentMode)
        {
            Program.mainWindow.AddInstallLog($"Download canceled!\n{msg}");
            await MessageBoxManager.GetMessageBoxStandard("Info",
                        $"Download canceled\n{msg}",
                        ButtonEnum.Ok, MsBox.Avalonia.Enums.Icon.Info).ShowAsPopupAsync(Program.mainWindow);

            Program.mainWindow.DONE_Button.IsEnabled = true;
        }
        else
        {
            Console.WriteLine($"Download canceled! {msg}");
            AutoSetup.Failed = true;
            AutoSetup.Installing = false;
        }
    }
}
