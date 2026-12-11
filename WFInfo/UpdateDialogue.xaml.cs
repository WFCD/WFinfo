using AutoUpdaterDotNET;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Net;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WFInfo.Settings;

namespace WFInfo
{
    /// <summary>
    /// Interaction logic for errorDialogue.xaml
    /// </summary>
    public partial class UpdateDialogue : Window
    {
        UpdateInfoEventArgs updateInfo;
        readonly WebClient WebClient;
        private readonly SettingsViewModel settings = SettingsViewModel.Instance;

        public UpdateDialogue(UpdateInfoEventArgs args, bool isNightlyUpdateChannel)
        {
            InitializeComponent();
            updateInfo = args;

            string version = args.CurrentVersion.ToString();
            if (!args.IsUpdateAvailable || (settings.Ignored == version))
                return;
            if (!isNightlyUpdateChannel)
                version = version.Substring(0, version.LastIndexOf("."));

            NewVersionText.Text = "WFInfo version " + version + " has been released!";
            string installedVersion = isNightlyUpdateChannel ? args.InstalledVersion.ToString() : Main.BuildVersion;
            OldVersionText.Text = "You have version " + installedVersion + " installed.";

            WebClient = CustomEntrypoint.CreateNewWebClient();
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            for (int page = 1; ; page++)
            {
                string releasesUrl = $"https://api.github.com/repos/WFCD/WFInfo/releases?per_page=30&page={page}";
                JArray releases;
                try
                {
                    releases = JsonConvert.DeserializeObject<JArray>(WebClient.DownloadString(releasesUrl));
                }
                catch (Exception)
                {
                    break;
                }
                if (releases.Count == 0)
                    break;

                bool installedReleaseFound = false;
                foreach (JObject prop in releases)
                {
                    bool isPrerelease = prop["prerelease"]?.ToObject<bool>() == true;
                    bool isDraft = prop["draft"]?.ToObject<bool>() == true;
                    bool includeRelease = isNightlyUpdateChannel
                        ? !isDraft
                        : !isPrerelease;
                    if (includeRelease)
                    {
                        string tag_name = prop["tag_name"].ToString();
                        Version releaseVersion = null;
                        if (tag_name.Length > 1 && tag_name.StartsWith("v", StringComparison.OrdinalIgnoreCase))
                            Version.TryParse(tag_name.Substring(1), out releaseVersion);
                        if (isNightlyUpdateChannel
                            ? (HasInstalledReleaseVersion(prop["body"]?.ToString(), args.InstalledVersion)
                                || (releaseVersion != null && args.InstalledVersion != null && releaseVersion <= args.InstalledVersion))
                            : tag_name.Length > 1 && tag_name.Substring(1) == Main.BuildVersion)
                        {
                            installedReleaseFound = true;
                            break;
                        }
                        TextBlock tag = new TextBlock();
                        tag.Text = tag_name;
                        tag.FontWeight = FontWeights.Bold;
                        ReleaseNotes.Children.Add(tag);
                        TextBlock body = new TextBlock();
                        body.Text = prop["body"].ToString() + "\n";
                        body.Padding = new Thickness(10, 0, 0, 0);
                        body.TextWrapping = TextWrapping.Wrap;
                        ReleaseNotes.Children.Add(body);
                    }
                }
                if (installedReleaseFound)
                    break;
            }

            Show();
            Focus();
        }

        private static bool HasInstalledReleaseVersion(string releaseBody, Version installedVersion)
        {
            if (string.IsNullOrEmpty(releaseBody))
                return false;

            MatchCollection matches = Regex.Matches(releaseBody, @"assembly version\s+(\d+(?:\.\d+){1,3})", RegexOptions.IgnoreCase);
            foreach (Match match in matches)
            {
                if (Version.TryParse(match.Groups[1].Value, out Version releaseVersion)
                    && releaseVersion <= installedVersion)
                    return true;
            }

            return false;
        }

        public void YesClick(object sender, RoutedEventArgs e)
        {
            try
            {
                e.Handled = true;
                if (AutoUpdater.DownloadUpdate(updateInfo))
                    WFInfo.MainWindow.INSTANCE.Exit(null, null);
            }
            catch (Exception exception)
            {
                MessageBox.Show(exception.Message, exception.GetType().ToString(), MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Skip(object sender, RoutedEventArgs e)
        {
            settings.Ignored = updateInfo.CurrentVersion.ToString();
            SettingsWindow.Save();
            Close();
        }

        private void Exit(object sender, RoutedEventArgs e)
        {
            Close();
        }

        // Allows the draging of the window
        private new void MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
                DragMove();
        }

    }
}
