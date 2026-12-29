using LightJson;
using System;
using System.Collections.Generic;

namespace SkyCoopInstaller
{
    internal class GithubManager
    {
        public const string InstallerVersion = "1.0.1";
        public const string EmbeddedNews = @"SkyCoop-Steady v1.0.1 (форк SkyCoop Reborn, MIT)

Установка поверх старого мода: установщик заменит SkyCoopClient.dll и SkyCoopServer.dll, остальное оставит.

Что нужно:
- Radmin VPN у всех игроков. Хост создаёт сеть, остальные подключаются, в игре вводится адрес хоста из Radmin (26.x.x.x).
- Одна и та же версия мода у всех. Протокол изменён относительно Reborn Public Beta 1.
- Для прямой передачи синка животных установщик добавит правило брандмауэра (udp 37866).

Диагностика при проблемах: строки [diag], [net] в файле MelonLoader\Latest.log.";
        public const string EmbeddedReleasesJson = @"[{""name"":""SkyCoop-Steady v1.0.1 (RC1)"",""tag_name"":""steady-v1.0.1"",""target_commitish"":""anton/steady-net"",""body"":""Форк SkyCoop Reborn (Filigrani, MIT) для игры вдвоём-втроём через VPN. Протокол пакетов изменён относительно Reborn Public Beta 1: у всех игроков должна быть одна и та же версия.\n\nЧто изменилось\n- Стабильность: позы, машины и одежда идут надёжным каналом; позиция, поворот и наклон одним пакетом без гарантий и не чаще 20 Гц; хост пересылает снимки раз в 50 мс в радиусе 400 м; таймаут разрыва 15 с; автопереподключение до 5 раз.\n- Движение других игроков: интерполяция буфером снимков с адаптивной задержкой и экстраполяцией.\n- Животные: синк раз в 300 мс вместо раза в секунду, без удаления по таймауту 3 с, без скачков при передаче владельца, владелец держится на цели волка, прямая передача синка между игроками (udp 37866).\n- Лампы: брошенная горит у всех и гаснет по топливу, свет от лампы, факела и ракеты в руках.\n- Еда: температура синхронизируется.\n- Машины: отказ кресла сообщается, клиент выходит из машины.\n- Сейвы через .tmp, сторож залипшего состояния, диагностика [diag] и [net] в логе.\n\nЧто нужно\n- Radmin VPN у всех, подключение по адресу хоста из Radmin.\n- Для прямой передачи животных на каждой машине один раз от администратора:\n  netsh advfirewall firewall add rule name=\""SkyCoop-Steady Mesh\"" dir=in action=allow protocol=UDP localport=37866\n\nАрхив рассчитан на установщик SkyCoopSteadyInstaller и распаковывается в Mods. Вручную: заменить SkyCoopClient.dll и SkyCoopServer.dll в папке Mods.\n"",""assets"":[{""name"":""SkyCoopSteady-v1.0.1.zip"",""browser_download_url"":""https://github.com/loginnel01/SkyCoop-Steady/releases/download/steady-v1.0.1/SkyCoopSteady-v1.0.1.zip""}]}]";
        public const string EmbeddedFilteredJson = @"[{""game_version"":""2.60-2.61"",""mod_versions"":[{""tag_name"":""steady-v1.0.1"",""eternal_version"":""1.0.1.0"",""branch"":""anton/steady-net"",""melon_version"":""0.7.3"",""is_prerelease"":false,""melon_url"":""https://github.com/LavaGang/MelonLoader/releases/download/v0.7.3/MelonLoader.x64.zip"",""melon_url_linux"":""https://github.com/LavaGang/MelonLoader/releases/download/v0.7.3/MelonLoader.Linux.x64.zip"",""melon_url_macOS"":""https://github.com/LavaGang/MelonLoader/releases/download/v0.7.3/MelonLoader.macOS.x64.zip"",""dependencies_group"":""Steady"",""uninstall_resources"":[""Mods/SkyModData"",""Mods/SkyCoopClient.dll"",""Mods/SkyCoopServer.dll"",""Mods/SkyCoop.modcomponent"",""Mods/skycoop"",""Plugins/AudioCore.dll"",""UserLibs/LiteNetLib.dll"",""UserLibs/Mono.Nat.dll"",""UserLibs/NAudio.Core.dll"",""UserLibs/NAudio.WinMM.dll"",""UserLibs/OpenVoiceSharp.dll"",""UserLibs/opus.dll"",""UserLibs/OpusDotNet.dll"",""UserLibs/rnnoise.dll"",""UserLibs/RNNoise.NET.dll"",""UserLibs/WebRtcVad.dll"",""UserLibs/WebRtcVadSharp.dll""]}],""dependencies_groups"":[{""name"":""Steady"",""dependencies"":[{""name"":""ModSettings"",""url"":""https://github.com/RED1cat/ModSettings/releases/download/v2.2.7/ModSettings.dll"",""path"":""Mods"",""source"":""Github""},{""name"":""ModComponent"",""url"":""https://github.com/dommrogers/ModComponent/releases/download/7.0.0/ModComponent.dll"",""path"":""Mods"",""source"":""Github""},{""name"":""AudioCore"",""url"":""https://github.com/DigitalzombieTLD/AudioCore/releases/download/v3.1.5/AudioCore.dll"",""path"":""Plugins"",""source"":""Github""},{""name"":""LiteNetLib"",""url"":""https://api.nuget.org/v3-flatcontainer/litenetlib/2.1.4/litenetlib.2.1.4.nupkg"",""path"":""UserLibs"",""source"":""Nuget"",""filePath"":""lib/netstandard2.1""},{""name"":""Mono.Nat"",""url"":""https://api.nuget.org/v3-flatcontainer/mono.nat/3.0.4/mono.nat.3.0.4.nupkg"",""path"":""UserLibs"",""source"":""Nuget"",""filePath"":""lib/netstandard2.1""},{""name"":""NAudio.Core"",""url"":""https://api.nuget.org/v3-flatcontainer/naudio.core/2.2.1/naudio.core.2.2.1.nupkg"",""path"":""UserLibs"",""source"":""Nuget"",""filePath"":""lib/netstandard2.0""},{""name"":""NAudio.WinMM"",""url"":""https://api.nuget.org/v3-flatcontainer/naudio.winmm/2.2.1/naudio.winmm.2.2.1.nupkg"",""path"":""UserLibs"",""source"":""Nuget"",""filePath"":""lib/netstandard2.0""},{""name"":""OpenVoiceSharp"",""url"":""https://api.nuget.org/v3-flatcontainer/openvoicesharp/1.0.3/openvoicesharp.1.0.3.nupkg"",""path"":""UserLibs"",""source"":""Nuget"",""filePath"":""lib/netstandard2.1""},{""name"":""opus"",""url"":""https://api.nuget.org/v3-flatcontainer/opusdotnet.opus.win-x64/1.3.1/opusdotnet.opus.win-x64.1.3.1.nupkg"",""path"":""UserLibs"",""source"":""Nuget"",""filePath"":""runtimes/win-x64/native""},{""name"":""OpusDotNet"",""url"":""https://api.nuget.org/v3-flatcontainer/opusdotnet/1.0.3/opusdotnet.1.0.3.nupkg"",""path"":""UserLibs"",""source"":""Nuget"",""filePath"":""lib/netstandard2.0""},{""name"":""rnnoise"",""url"":""https://api.nuget.org/v3-flatcontainer/yellowdogman.rrnoise.net/0.1.6/yellowdogman.rrnoise.net.0.1.6.nupkg"",""path"":""UserLibs"",""source"":""Nuget"",""filePath"":""runtimes/win-x64/native""},{""name"":""RNNoise.NET"",""url"":""https://api.nuget.org/v3-flatcontainer/yellowdogman.rrnoise.net/0.1.6/yellowdogman.rrnoise.net.0.1.6.nupkg"",""path"":""UserLibs"",""source"":""Nuget"",""filePath"":""lib/netstandard2.0""},{""name"":""WebRtcVad"",""url"":""https://api.nuget.org/v3-flatcontainer/webrtcvadsharp/1.3.2/webrtcvadsharp.1.3.2.nupkg"",""path"":""UserLibs"",""source"":""Nuget"",""filePath"":""build/win-x64/native""},{""name"":""WebRtcVadSharp"",""url"":""https://api.nuget.org/v3-flatcontainer/webrtcvadsharp/1.3.2/webrtcvadsharp.1.3.2.nupkg"",""path"":""UserLibs"",""source"":""Nuget"",""filePath"":""lib/netstandard2.0""}]}]}]";
        public const string MetadataURL = "https://raw.githubusercontent.com/RED1cat/SkyCoopInstaller/refs/heads/avaloniaupdate/Releases.json";
        public const string FilteredURL = "https://raw.githubusercontent.com/RED1cat/SkyCoopInstaller/refs/heads/avaloniaupdate/FilteredReleases.json";
        public const string NewsURL = "https://raw.githubusercontent.com/RED1cat/SkyCoopInstaller/refs/heads/avaloniaupdate/News.txt";
        public const string LatestInstllaerVersionURL = "https://raw.githubusercontent.com/RED1cat/SkyCoopInstaller/refs/heads/avaloniaupdate/Version.txt";
        public const string LatestInstllaerExe = "https://github.com/RED1cat/SkyCoopInstaller/releases/latest/download/SkyCoopInstaller";
        public static string GitJson = "";
        public static string FilteredJson = "";
        public static List<ReleaseMeta> Releaes = new List<ReleaseMeta>();
        public static List<string> GameVersions = new List<string>();
        public static Dictionary<string, List<AvalibleRelease>> AvailableReleaes = new Dictionary<string, List<AvalibleRelease>>();
        public static Dictionary<string, List<DependenceMeta>> Dependencies = new Dictionary<string, List<DependenceMeta>>();

        public class ReleaseMeta
        {
            public string m_ReleaseName = "";
            public string m_Tag = "";
            public string m_DownloadURL = "";
            public string m_ChangeLog = "";
            public string m_TargetBranch = "";
        }
        public class DependenceMeta
        {
            public string m_Name = "";
            public string m_Source = "";
            public string m_DownloadURL = "";
            public string m_Path = "";
            public bool m_IsZip = false;
            public string m_nuGetFilePath = "";
        }
        public class AvalibleRelease
        {
            public ReleaseMeta m_ReleaseMeta = new ReleaseMeta();
            public List<DependenceMeta> m_Dependencies = new List<DependenceMeta>();
            public bool m_IsPreRelease = false;
            public string m_RequiredMelon = "";
            public string m_MelonURL = "";
            public string m_FromBranch = "";
            public string m_EternalVersion = "";
            public List<string> m_UninstallContent = new List<string>();
        }

        public static async void PrepareReleasesList() 
        {
            Releaes.Clear();
            Dependencies.Clear();
            GameVersions.Clear();
            AvailableReleaes.Clear();

            GitJson = EmbeddedReleasesJson;
            FilteredJson = EmbeddedFilteredJson;

            JsonArray JsonData = JsonValue.Parse(GitJson).AsJsonArray;
            foreach (JsonValue release in JsonData)
            {
                ReleaseMeta Meta = new ReleaseMeta();
                JsonArray assets = release["assets"].AsJsonArray;
                if (assets.Count <= 0)
                {
                    continue;
                }
                Meta.m_ReleaseName = release["name"].AsString;
                Meta.m_Tag = release["tag_name"].AsString;
                Meta.m_DownloadURL = assets[0]["browser_download_url"].AsString;
                Meta.m_ChangeLog = release["body"].AsString;
                Meta.m_TargetBranch = release["target_commitish"].AsString;
                Releaes.Add(Meta);
            }
            JsonArray FilteredJsonData = JsonValue.Parse(FilteredJson).AsJsonArray;

            foreach (JsonValue json in FilteredJsonData)
            {
                List<AvalibleRelease> ReleasesForGameVersion = new List<AvalibleRelease>();
                foreach (JsonValue dependencies_group in json["dependencies_groups"].AsJsonArray)
                {
                    string GroupName = dependencies_group["name"].AsString;
                    List<DependenceMeta> Metas = new List<DependenceMeta>();

                    foreach (JsonValue Dependence in dependencies_group["dependencies"].AsJsonArray)
                    {
                        DependenceMeta DepMeta = new DependenceMeta();
                        DepMeta.m_Name = Dependence["name"].AsString;
                        DepMeta.m_Path = @"/" + Dependence["path"].AsString;
                        DepMeta.m_Source = Dependence["source"].AsString;
                        DepMeta.m_DownloadURL = Dependence["url"].AsString;

                        switch (DepMeta.m_Source)
                        {
                            case "Nuget":
                                DepMeta.m_nuGetFilePath = Dependence["filePath"].AsString;
                                break;
                        }

                        string[] Slices = DepMeta.m_DownloadURL.Split('.');
                        if (Slices.Length > 1)
                        {
                            if (Slices[Slices.Length - 1].ToLower() == "zip" || Slices[Slices.Length - 1].ToLower() == "nupkg")
                            {
                                DepMeta.m_IsZip = true;
                            }
                        }

                        Metas.Add(DepMeta);
                    }
                    Dependencies.Add(GroupName, Metas);
                }
            }


            foreach (JsonValue gameversion in FilteredJsonData)
            {
                string g_version = gameversion["game_version"].AsString;
                GameVersions.Add(g_version);
                List<AvalibleRelease> ReleasesForGameVersion = new List<AvalibleRelease>();
                foreach (JsonValue modversion in gameversion["mod_versions"].AsJsonArray)
                {
                    AvalibleRelease AvRelease = new AvalibleRelease();
                    AvRelease.m_IsPreRelease = modversion["is_prerelease"].AsBoolean;
                    AvRelease.m_RequiredMelon = modversion["melon_version"].AsString;

                    if (OperatingSystem.IsWindows())
                    {
                        AvRelease.m_MelonURL = modversion["melon_url"].AsString;
                    }
                    else if (OperatingSystem.IsLinux())
                    {
                        AvRelease.m_MelonURL = modversion["melon_url_linux"].AsString;
                    }
                    else if (OperatingSystem.IsMacOS())
                    {
                        AvRelease.m_MelonURL = modversion["melon_url_macOS"].AsString;
                    }

                    AvRelease.m_FromBranch = modversion["branch"].AsString;
                    AvRelease.m_EternalVersion = modversion["eternal_version"].AsString;
                    foreach (JsonValue Uninstall in modversion["uninstall_resources"].AsJsonArray)
                    {
                        AvRelease.m_UninstallContent.Add(Uninstall.AsString);
                    }
                    foreach (ReleaseMeta Meta in Releaes)
                    {
                        if(Meta.m_Tag == modversion["tag_name"].AsString && Meta.m_TargetBranch == modversion["branch"].AsString)
                        {
                            AvRelease.m_ReleaseMeta = Meta;
                            break;
                        }
                    }

                    string DependeciesGroup = modversion["dependencies_group"].AsString;
                    List<DependenceMeta> Deps;
                    if (Dependencies.TryGetValue(DependeciesGroup, out Deps))
                    {
                        AvRelease.m_Dependencies = Deps;
                    }
                    ReleasesForGameVersion.Add(AvRelease);
                }
                AvailableReleaes.Add(g_version, ReleasesForGameVersion);
            }
        }

        public static List<AvalibleRelease> GetReleasesForGameVersion(string game_version, bool HidePreReleases = true)
        {
            List<AvalibleRelease> AllReleases;
            if(AvailableReleaes.TryGetValue(game_version, out AllReleases))
            {
                if (!HidePreReleases)
                {
                    return AllReleases;
                } else
                {
                    List<AvalibleRelease> OnlyStable = new List<AvalibleRelease>();
                    foreach (AvalibleRelease Release in AllReleases)
                    {
                        if (!Release.m_IsPreRelease)
                        {
                            OnlyStable.Add(Release);
                        }
                    }
                    return OnlyStable;
                }
            }
            return null;
        }

        public static AvalibleRelease GetReleasesByEternalVersion(string game_version, string EternalVersion)
        {
            List<AvalibleRelease> AllReleases;
            if (AvailableReleaes.TryGetValue(game_version, out AllReleases))
            {
                foreach (AvalibleRelease Release in AllReleases)
                {
                    if (Release.m_EternalVersion == EternalVersion)
                    {
                        return Release;
                    }
                }
            }
            return null;
        }
        public static AvalibleRelease GetLatestReleaseMeta(string game_version, bool HidePreReleases)
        {
            List<AvalibleRelease> AllReleases = GetReleasesForGameVersion(game_version, HidePreReleases);
            if(AllReleases.Count > 0)
            {
                return AllReleases[0];
            }
            return null;
        }
    }
}
