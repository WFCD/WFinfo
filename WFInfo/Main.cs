using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Text.RegularExpressions;
using AutoUpdaterDotNET;
using System.Windows;
using System.Windows.Forms;
using WFInfo.Resources;
using WFInfo.Settings;
using WFInfo.Services.Screenshot;
using WFInfo.Services.WarframeProcess;
using WFInfo.Services.WindowInfo;
using Microsoft.Extensions.DependencyInjection;
using WFInfo.Services;
using WFInfo.Services.HDRDetection;
using System.Collections.Concurrent;
using System.Linq;
using Newtonsoft.Json.Linq;
using System.Xml;
using System.Xml.Serialization;
using Windows.Foundation.Metadata;

namespace WFInfo
{
    class Main
    {
        public static Main INSTANCE;
        public static string AppPath { get; } = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData) + @"\WFInfo";
        public static string buildVersion = Assembly.GetExecutingAssembly().GetName().Version.ToString();
        public static Data dataBase;
        // WPF fields initialized lazily to avoid crashing in headless test mode.
        // The static initializer does NOT create these — first access in GUI mode does.
        public static RewardWindow window;
        public static Overlay[] overlays;
        public static EquipmentWindow equipmentWindow;
        public static SettingsWindow settingsWindow;
        public static ThemeAdjuster themeAdjuster;
        public static VerifyCount verifyCount;
        public static AutoCount autoCount;
        public static ErrorDialogue popup;
        public static FullscreenReminder fullscreenpopup;
        public static GFNWarning gfnWarning;
        public static ColorblindWarning colorblindWarning;
        public static SnapItOverlay snapItOverlayWindow;
        public static SearchIt searchBox;
        public static Login login;
        public static ListingHelper listingHelper;
        public static DateTime latestActive;
        public static PlusOne plusOne;
        public static System.Threading.Timer timer;
        public static System.Drawing.Point lastClick;

        // Non-blocking log queue: AddLog enqueues, background timer flushes to disk
        private static readonly ConcurrentQueue<string> _logQueue = new ConcurrentQueue<string>();
        private static readonly System.Threading.Timer _logFlushTimer = new System.Threading.Timer(FlushLogQueue, null, 250, 250);
        private static int _isFlushing = 0; // 0 = not flushing, 1 = flushing (Interlocked)
        private static int _shutdownInProgress = 0; // 0 = normal, 1 = shutting down (Interlocked)
        private static readonly object _logFileWriteLock = new object();
        private static int _consecutiveFlushFailures = 0;
        private const int _flushRetryLimit = 5;

        public static bool Initialized;
        private static event EventHandler OnInitialized;
        private const int minutesTillAfk = 7;

        private static bool UserAway { get; set; }
        private static string LastMarketStatus { get; set; } = "invisible";
        private static string LastMarketStatusB4AFK { get; set; } = "invisible";
        public static string LastStatusMessage { get; private set; }

        // Main service provider
        // TODO: Move to CustomEntryPoint
        private readonly IServiceProvider _services;

        // Instance services
        private IReadOnlyApplicationSettings _settings;
        private IProcessFinder _process;
        private IWindowInfoService _windowInfo;
        private IHDRDetectorService _detector;

        // Resolved via DI
        private ITesseractService _tesseractService;

        // See comment on Ocr.Init for explanation
        private GdiScreenshotService _gdiScreenshot;
        private WindowsCaptureScreenshotService _windowsScreenshot;

        private static readonly object _initLock = new object();

        public static void InitWpfFields()
        {
            if (window != null) return;
            lock (_initLock)
            {
                if (window != null) return;
                var tempWindow = new RewardWindow();
                var tempOverlays = new Overlay[4] { new Overlay(), new Overlay(), new Overlay(), new Overlay() };
                var tempEquipmentWindow = new EquipmentWindow();
                var tempSettingsWindow = new SettingsWindow();
                var tempThemeAdjuster = new ThemeAdjuster();
                var tempVerifyCount = new VerifyCount();
                var tempAutoCount = new AutoCount();
                var tempSearchBox = new SearchIt();
                var tempLogin = new Login();
                var tempListingHelper = new ListingHelper();
                var tempPlusOne = new PlusOne();
                window = tempWindow;
                overlays = tempOverlays;
                equipmentWindow = tempEquipmentWindow;
                settingsWindow = tempSettingsWindow;
                themeAdjuster = tempThemeAdjuster;
                verifyCount = tempVerifyCount;
                autoCount = tempAutoCount;
                searchBox = tempSearchBox;
                login = tempLogin;
                listingHelper = tempListingHelper;
                plusOne = tempPlusOne;
            }
        }

        public Main()
        {
            InitWpfFields();
            INSTANCE = this;
            StartMessage();
            buildVersion = buildVersion.Substring(0, buildVersion.LastIndexOf("."));

            AutoUpdater.CheckForUpdateEvent += AutoUpdaterOnCheckForUpdateEvent;
            AutoUpdater.ParseUpdateInfoEvent += ParseUpdateInfo;

            _services = ConfigureServices(new ServiceCollection()).BuildServiceProvider();
            InitializeLegacyServices(_services);

            Task.Run(ThreadedDataLoad);
        }

        public static async Task UpdateMarketStatusAsync(string msg)
        {
            Debug.WriteLine($"New market status received: {msg}");
            if (!UserAway)
            {
                // AFK system only cares about a status that the user set
                LastMarketStatus = msg;
                Debug.WriteLine($"User is not away. last known market status will be: {LastMarketStatus}");
            }

            // Use async UI dispatcher call
            var wnd = MainWindow.INSTANCE;
            var disp = wnd?.Dispatcher;
            if (wnd != null && disp != null && !disp.HasShutdownStarted && !disp.HasShutdownFinished)
            {
                try
                {
                    await disp.InvokeAsync(() => wnd.UpdateMarketStatus(msg)).Task;
                }
                catch (TaskCanceledException) { }
                catch (OperationCanceledException) { }
                catch (InvalidOperationException) { }
            }
        }

        public bool UpdateChannelIsNightly { get; private set; }

        internal void CaptureUpdateChannel(bool isNightly)
        {
            UpdateChannelIsNightly = isNightly;
        }

        private static IServiceCollection ConfigureServices(IServiceCollection services)
        {
            services.AddSingleton(ApplicationSettings.GlobalReadonlySettings);
            services.AddProcessFinder();
            services.AddWin32WindowInfo();
            services.AddHDRDetection();
            services.AddSingleton<ITesseractService, TesseractService>();

            services.AddGDIScreenshots();

            // Only add windows capture on supported plarforms (W10+ 2004 / Build 20348 and above)
            if (ApiInformation.IsTypePresent("Windows.Graphics.Capture.GraphicsCaptureSession") && ApiInformation.IsPropertyPresent("Windows.Graphics.Capture.GraphicsCaptureSession", "IsBorderRequired"))
            {
                services.AddWindowsCaptureScreenshots();
            }

            return services;
        }

        private void InitializeLegacyServices(IServiceProvider services)
        {
            // TODO: Ideally we also inject into Main
            _settings = services.GetRequiredService<IReadOnlyApplicationSettings>();
            _process = services.GetRequiredService<IProcessFinder>();
            _windowInfo = services.GetRequiredService<IWindowInfoService>();
            _detector = services.GetRequiredService<IHDRDetectorService>();

            _tesseractService = services.GetRequiredService<ITesseractService>();
            dataBase = new Data(ApplicationSettings.GlobalReadonlySettings, _process, _windowInfo);
            SettingsViewModel.Instance.InjectServices(_windowInfo, _process);
            snapItOverlayWindow = new SnapItOverlay(_windowInfo);

            // See comment on Ocr.Init for explanation
            var screenshotServices = services.GetServices<IScreenshotService>();
            _gdiScreenshot = screenshotServices.First(ss => ss is GdiScreenshotService) as GdiScreenshotService;
            _windowsScreenshot = screenshotServices.FirstOrDefault(ss => ss is WindowsCaptureScreenshotService) as WindowsCaptureScreenshotService;
        }

        private void ParseUpdateInfo(ParseUpdateInfoEventArgs args)
        {
            if (!UpdateChannelIsNightly)
            {
                using (var reader = new XmlTextReader(new StringReader(args.RemoteData)) { XmlResolver = null })
                {
                    args.UpdateInfo = (UpdateInfoEventArgs)new XmlSerializer(typeof(UpdateInfoEventArgs)).Deserialize(reader);
                }
                return;
            }

            var releases = JArray.Parse(args.RemoteData);
            var release = releases.OfType<JObject>().FirstOrDefault(item =>
                item["prerelease"]?.Value<bool>() == true && item["draft"]?.Value<bool>() == false);
            for (int page = 2; release == null; page++)
            {
                string pageUrl = $"https://api.github.com/repos/WFCD/WFinfo/releases?per_page=2&page={page}";
                using (var webClient = CustomEntrypoint.CreateNewWebClient())
                {
                    var pageReleases = JArray.Parse(webClient.DownloadString(pageUrl));
                    if (pageReleases.Count == 0)
                        break;
                    release = pageReleases.OfType<JObject>().FirstOrDefault(item =>
                        item["prerelease"]?.Value<bool>() == true && item["draft"]?.Value<bool>() == false);
                }
            }
            if (release == null)
            {
                throw new InvalidOperationException("No GitHub prerelease is available.");
            }

            var assets = release["assets"] as JArray;
            var updateXmlUrl = assets?.OfType<JObject>()
                .FirstOrDefault(asset => string.Equals(asset["name"]?.Value<string>(), "update.xml", StringComparison.OrdinalIgnoreCase))?["browser_download_url"]?.Value<string>();
            var packageUrl = assets?.OfType<JObject>()
                .FirstOrDefault(asset => string.Equals(asset["name"]?.Value<string>(), "WFInfo.zip", StringComparison.OrdinalIgnoreCase))?["browser_download_url"]?.Value<string>();
            if (string.IsNullOrEmpty(updateXmlUrl) || string.IsNullOrEmpty(packageUrl))
            {
                throw new InvalidOperationException("Latest GitHub prerelease is missing update.xml or WFInfo.zip asset.");
            }

            using (var webClient = CustomEntrypoint.CreateNewWebClient())
            using (var reader = new XmlTextReader(new StringReader(webClient.DownloadString(updateXmlUrl))) { XmlResolver = null })
            {
                args.UpdateInfo = (UpdateInfoEventArgs)new XmlSerializer(typeof(UpdateInfoEventArgs)).Deserialize(reader);
            }
            args.UpdateInfo.DownloadURL = packageUrl;
            args.UpdateInfo.ChangelogURL = release["html_url"]?.Value<string>();
        }

        private void AutoUpdaterOnCheckForUpdateEvent(UpdateInfoEventArgs args)
        {
            if (args.Error != null)
            {
                AddLog("Update info error arg: " + args.Error);
                return;
            }
            try
            {
                _ = new UpdateDialogue(args, UpdateChannelIsNightly);
            }
            catch (Exception e) 
            { 
                AddLog("Update checker error: " + e);
                SpawnErrorPopup(DateTime.Now, 0);
            }
        }

        public async void ThreadedDataLoad()
        {
            try
            {
                //RelicsWindow.LoadNodesOnThread();

                // Too many dependencies?
                StatusUpdate("Initializing OCR engine...", 0);
                OCR.Init(_tesseractService, new SoundPlayer(), ApplicationSettings.GlobalReadonlySettings, _windowInfo, _detector, _gdiScreenshot, _windowsScreenshot, _process);

                StatusUpdate("Updating Databases...", 0);

                // Properly await the async Update method
                await dataBase.Update();

                if (ApplicationSettings.GlobalReadonlySettings.Auto)
                    dataBase.EnableLogCapture();
                if (dataBase.IsJWTvalid().Result)
                {
                    // Call Main.LoggedIn() to ensure AFK timer and startup status logic runs
                    INSTANCE.LoggedIn();
                }
                StatusUpdate("WFInfo Initialization Complete", 0);
                AddLog("WFInfo has launched successfully");
                FinishedLoading();
            }
            catch (Exception e)
            {
                StatusUpdate("WFInfo Failed to Initialize", 0);
                AddLog(e.ToString());
                RunOnUIThread(() => SpawnErrorPopup(DateTime.UtcNow, 1800));
            }
        }

        private async void TimeoutCheck()
        {
            if (!await dataBase.IsJWTvalid().ConfigureAwait(true) || _process.GameIsStreamed)
                return;
            DateTime now = DateTime.UtcNow;
            Debug.WriteLine($"Checking if the user has been inactive \nNow: {now}, Lastactive: {latestActive}");

            if (!_process.IsRunning && LastMarketStatus != "invisible")
            {//set user offline if Warframe has closed but no new game was found
                Debug.WriteLine($"Warframe was detected as closed");
                //reset warframe process variables, and reset LogCapture so new game process gets noticed
                dataBase.DisableLogCapture();
                if (ApplicationSettings.GlobalReadonlySettings.Auto)
                    dataBase.EnableLogCapture();

                await Task.Run(async () =>
                {
                    if (!await dataBase.IsJWTvalid().ConfigureAwait(true))
                        return;
                    //IDE0058 - computed value is never used.  Ever. Consider changing the return signature of SetWebsocketStatus to void instead
                    await dataBase.SetWebsocketStatus("invisible").ConfigureAwait(false);
                    StatusUpdate("WFM status set invisible, Warframe was closed", 0);
                }).ConfigureAwait(false);
            }
            else if (UserAway && latestActive > now)
            {
                Debug.WriteLine($"User has returned. Last Status was: {LastMarketStatusB4AFK}");
 
                UserAway = false;
                if (LastMarketStatusB4AFK != "invisible")
                {
                    await Task.Run(async () =>
                    {
                        await dataBase.SetWebsocketStatus(LastMarketStatusB4AFK).ConfigureAwait(false);
                        string user = string.IsNullOrEmpty(dataBase.inGameName) ? "user" : dataBase.inGameName;
                        StatusUpdate($"Welcome back {user}, restored as {LastMarketStatusB4AFK}", 0);
                    }).ConfigureAwait(false);
                }
                else
                {
                    StatusUpdate($"Welcome back user", 0);
                }
            }
            else if (!UserAway && latestActive <= now)
            {//set users offline if afk for longer than set timer
                LastMarketStatusB4AFK = LastMarketStatus;
                Debug.WriteLine($"User is now away - Storing last known user status as: {LastMarketStatusB4AFK}");
                
                UserAway = true;
                if (LastMarketStatus != "invisible")
                {
                    await Task.Run(async () =>
                    {
                        await dataBase.SetWebsocketStatus("invisible").ConfigureAwait(false);
                        StatusUpdate($"User has been inactive for {minutesTillAfk} minutes", 0);
                    }).ConfigureAwait(false);
                }
            }
            else
            {
                if (UserAway)
                {
                    Debug.WriteLine($"User is away - no status change needed.  Last known status was: {LastMarketStatusB4AFK}");
                }
                else
                {
                    Debug.WriteLine($"User is active - no status change needed");
                }
            }
        }


        public static void RunOnUIThread(Action act)
        {
            var mw = MainWindow.INSTANCE;
            if (mw?.Dispatcher != null && !mw.Dispatcher.HasShutdownStarted && !mw.Dispatcher.HasShutdownFinished)
            {
                if (mw.Dispatcher.CheckAccess())
                    act();
                else
                    mw.Dispatcher.Invoke(act);
            }
        }

        public static void RunOnUIThread(Action<MainWindow> act)
        {
            var mw = MainWindow.INSTANCE;
            if (mw?.Dispatcher != null && !mw.Dispatcher.HasShutdownStarted && !mw.Dispatcher.HasShutdownFinished)
            {
                if (mw.Dispatcher.CheckAccess())
                    act(mw);
                else
                    mw.Dispatcher.Invoke(() => act(mw));
            }
        }

        public static void StartMessage()
        {
            Directory.CreateDirectory(AppPath);
            Directory.CreateDirectory(AppPath + @"\debug");
            lock (_logFileWriteLock)
            {
                using (StreamWriter sw = File.AppendText(AppPath + @"\debug.log"))
                {
                    sw.WriteLine("--------------------------------------------------------------------------------------------------------------------------------------------");
                    sw.WriteLine("   STARTING WFINFO " + buildVersion + " at " + DateTime.UtcNow);
                    sw.WriteLine("--------------------------------------------------------------------------------------------------------------------------------------------");
                }
            }
        }

        public static void AddLog(string argm)
        { //write to the debug file, includes version and UTCtime
            Debug.WriteLine(argm);
            string logEntry = "[" + DateTime.UtcNow + " " + buildVersion + "]   " + argm;
            
            // During shutdown, write synchronously to avoid losing logs
            if (System.Threading.Interlocked.CompareExchange(ref _shutdownInProgress, 0, 0) == 1)
            {
                lock (_logFileWriteLock)
                {
                    try
                    {
                        Directory.CreateDirectory(AppPath);
                        using (StreamWriter sw = File.AppendText(AppPath + @"\debug.log"))
                        {
                            sw.WriteLine(logEntry);
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"AddLog synchronous write error during shutdown: {ex}");
                    }
                }
            }
            else
            {
                _logQueue.Enqueue(logEntry);
            }
        }

        private static void FlushLogQueue(object state)
        {
            if (_logQueue.IsEmpty) return;
            
            // Serialize flushes: return immediately if another flush is in progress
            if (System.Threading.Interlocked.Exchange(ref _isFlushing, 1) != 0)
                return;
            
            // Drain queue to temporary list before attempting file write
            var tempList = new List<string>();
            while (_logQueue.TryDequeue(out string line))
            {
                tempList.Add(line);
            }
            
            if (tempList.Count == 0)
            {
                System.Threading.Interlocked.Exchange(ref _isFlushing, 0);
                return;
            }
            
            lock (_logFileWriteLock)
            {
                try
                {
                    Directory.CreateDirectory(AppPath);
                    using (StreamWriter sw = File.AppendText(AppPath + @"\debug.log"))
                    {
                        foreach (string line in tempList)
                        {
                            sw.WriteLine(line);
                        }
                    }
                    System.Threading.Interlocked.Exchange(ref _consecutiveFlushFailures, 0);
                }
                catch (Exception ex)
                {
                    int failures = System.Threading.Interlocked.Increment(ref _consecutiveFlushFailures);
                    System.Diagnostics.Debug.WriteLine($"AddLog disk I/O error (attempt {failures}/{_flushRetryLimit}): {ex}");
                    bool isShuttingDown = System.Threading.Interlocked.CompareExchange(ref _shutdownInProgress, 0, 0) == 1;
                    if (failures < _flushRetryLimit && !isShuttingDown)
                    {
                        // Re-enqueue the items back to preserve diagnostic logs
                        foreach (string line in tempList)
                        {
                            _logQueue.Enqueue(line);
                        }
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine($"Dropping {tempList.Count} log entries after {failures} consecutive failures (shutdown={isShuttingDown})");
                    }
                }
            }
            System.Threading.Interlocked.Exchange(ref _isFlushing, 0);
        }

        /// <summary>
        /// Flushes any remaining log entries to disk. Call on shutdown.
        /// </summary>
        public static void FlushLog()
        {
            // Signal shutdown mode first so new AddLog calls write synchronously
            System.Threading.Interlocked.Exchange(ref _shutdownInProgress, 1);
            
            // Stop the background timer
            _logFlushTimer.Change(System.Threading.Timeout.Infinite, System.Threading.Timeout.Infinite);
            
            // Keep flushing until queue is empty and no flush in progress
            int emptyCount = 0;
            int maxAttempts = _flushRetryLimit * 3; // Total loop iterations before giving up
            int attempts = 0;
            while (emptyCount < 3 && attempts < maxAttempts)
            {
                attempts++;
                
                // Wait for any in-flight flush to complete
                System.Threading.SpinWait.SpinUntil(() => _isFlushing == 0);
                
                // Bail if we've exceeded consecutive failure limit
                if (_consecutiveFlushFailures >= _flushRetryLimit)
                {
                    System.Diagnostics.Debug.WriteLine($"FlushLog: aborting after {_consecutiveFlushFailures} consecutive flush failures");
                    break;
                }
                
                // Try to flush
                FlushLogQueue(null);
                
                // Wait for flush to complete
                System.Threading.SpinWait.SpinUntil(() => _isFlushing == 0);
                
                // Check if queue is empty
                if (_logQueue.IsEmpty)
                {
                    emptyCount++;
                }
                else
                {
                    emptyCount = 0;
                }
                
                // Small delay to let any concurrent producers finish
                if (emptyCount < 3)
                {
                    System.Threading.Thread.Sleep(50);
                }
            }
            
            if (attempts >= maxAttempts)
            {
                System.Diagnostics.Debug.WriteLine($"FlushLog: gave up after {maxAttempts} attempts, {_logQueue.Count} entries remaining");
            }
        }

        /// <summary>
        /// Sets the status on the main window
        /// </summary>
        /// <param name="message">The string to be displayed</param>
        /// <param name="severity">0 = normal, 1 = red, 2 = orange, 3 =yellow</param>
        public static void StatusUpdate(string message, int severity)
        {
            LastStatusMessage = message;
            RunOnUIThread(mw => mw.ChangeStatus(message, severity));
        }

        public void ActivationKeyPressed(Object key)
        {
            //Log activation. Can't set activation key to left or right mouse button via UI so not differentiating between MouseButton and Key should be fine
            Main.AddLog($"User is activating with pressing key: {key} and is holding down:\n" +
                $"Delete:{Keyboard.IsKeyDown(Key.Delete)}\n" +
                $"Snapit, {_settings.SnapitModifierKey}:{Keyboard.IsKeyDown(_settings.SnapitModifierKey)}\n" +
                $"Searchit, {_settings.SearchItModifierKey}:{Keyboard.IsKeyDown(_settings.SearchItModifierKey)}\n" +
                $"Masterit, {_settings.MasterItModifierKey}:{Keyboard.IsKeyDown(_settings.MasterItModifierKey)}\n" +
                $"debug, {_settings.DebugModifierKey}:{Keyboard.IsKeyDown(_settings.DebugModifierKey)}");

            if (Keyboard.IsKeyDown(Key.Delete))
            { 
                //Close all overlays if hotkey + delete is held down
                foreach (Window overlay in App.Current.Windows)
                {
                    if (overlay.GetType().ToString() == "WFInfo.Overlay")
                    {
                        overlay.Hide();
                    }
                }
                StatusUpdate("Overlays dismissed", 1);
                return;
            }

            if (_settings.Debug && Keyboard.IsKeyDown(_settings.DebugModifierKey) && Keyboard.IsKeyDown(_settings.SnapitModifierKey))
            { //snapit debug
                AddLog("Loading screenshot from file for snapit");
                StatusUpdate("Offline testing with screenshot for snapit", 0);
                LoadScreenshot(ScreenshotType.SNAPIT);
            } 
            else if (_settings.Debug && Keyboard.IsKeyDown(_settings.DebugModifierKey) && Keyboard.IsKeyDown(_settings.MasterItModifierKey))
            { //master debug
                AddLog("Loading screenshot from file for masterit");
                StatusUpdate("Offline testing with screenshot for masterit", 0);
                LoadScreenshot(ScreenshotType.MASTERIT);
            }
            else if (_settings.Debug && Keyboard.IsKeyDown(_settings.DebugModifierKey))
            {//normal debug
                AddLog("Loading screenshot from file");
                StatusUpdate("Offline testing with screenshot", 0);
                LoadScreenshot(ScreenshotType.NORMAL);
            }
            else if (Keyboard.IsKeyDown(_settings.SnapitModifierKey))
            {//snapit
                AddLog("Starting snap it");
                StatusUpdate("Starting snap it", 0);
                OCR.SnapScreenshot();
            }
            else if (Keyboard.IsKeyDown(_settings.SearchItModifierKey))
            { //Searchit  
                AddLog("Starting search it");
                StatusUpdate("Starting search it", 0);
                searchBox.Start();
            }
            else if (Keyboard.IsKeyDown(_settings.MasterItModifierKey))
            {//masterit
                AddLog("Starting master it");
                StatusUpdate("Starting master it", 0);
                Task.Run(() => {
                    Bitmap bigScreenshot = OCR.CaptureScreenshot();
                    if (bigScreenshot == null)
                    {
                        AddLog("MasterIt activation failed: Screenshot failed");
                        return;
                    }
                    using (bigScreenshot)
                    {
                        OCR.ProcessProfileScreen(bigScreenshot);
                    }
                });
            }
            else if (_settings.Debug || _process.IsRunning)
            {
                Task.Run(() => OCR.ProcessRewardScreen());
            }
        }

        public void OnMouseAction(MouseButton key)
        {
            latestActive = DateTime.UtcNow.AddMinutes(minutesTillAfk);

            if (_settings.ActivationMouseButton != null && key == _settings.ActivationMouseButton)
            { //check if user pressed activation key


                if (searchBox.IsInUse)
                { //if key is pressed and searchbox is active then rederect keystokes to it.
                    if (Keyboard.IsKeyDown(Key.Escape))
                    { // close it if esc is used.
                        searchBox.Finish();
                        return;
                    }
                    searchBox.searchField.Focus();
                    return;
                }

                ActivationKeyPressed(key);


            }
            else if (key == MouseButton.Left && _process.Warframe != null && !_process.Warframe.HasExited && !_process.GameIsStreamed && Overlay.rewardsDisplaying)
            {
                if (_settings.Display != Display.Overlay && !_settings.AutoList && !_settings.AutoCSV && !_settings.AutoCount)
                {
                    Overlay.rewardsDisplaying = false; //only "naturally" set to false on overlay disappearing and/or specific log message with auto-list enabled
                    return;
                }
                Task.Run((() =>
                {
                    lastClick = System.Windows.Forms.Cursor.Position;
                    int index = OCR.GetSelectedReward(lastClick);
                    Main.AddLog("Chosen reward index: " + index);
                    if (index < 0) return;
                    listingHelper.SelectedRewardIndex = (short)index;
                }));
            }
        }

        public void OnKeyAction(Key key)
        {
            latestActive = DateTime.UtcNow.AddMinutes(minutesTillAfk);

            // close the snapit overlay when *any* key is pressed down
            if (snapItOverlayWindow.isEnabled && KeyInterop.KeyFromVirtualKey((int)key) != Key.None)
            {
                snapItOverlayWindow.closeOverlay();
                StatusUpdate("Closed snapit", 0);
                return;
            }

            if (searchBox.IsInUse)
            { //if key is pressed and searchbox is active then rederect keystokes to it.
                if (key == Key.Escape)
                { // close it if esc is used.
                    searchBox.Finish();
                    return;
                }
                searchBox.searchField.Focus();
                return;
            }

            
            if (key == _settings.ActivationKeyKey)
            { //check if user pressed activation key

                ActivationKeyPressed(key);

            }
        }

        // timestamp is the time to look for, and gap is the threshold of seconds different
        public static void SpawnErrorPopup(DateTime timeStamp, int gap = 30)
        {
            popup = new ErrorDialogue(timeStamp, gap);
        }
        
        public static void SpawnFullscreenReminder()
        {
            fullscreenpopup = new FullscreenReminder();
        }

        public static void SpawnGFNWarning()
        {
            gfnWarning = new GFNWarning();
        }

        public static void SpawnColorblindWarning()
        {
            try
            {
                // Avoid stacking duplicate windows
                if (colorblindWarning != null)
                {
                    try
                    {
                        if (colorblindWarning.IsVisible) return;
                    }
                    catch
                    {
                        // Window was closed/disposed — fall through to create new one
                    }
                }

                colorblindWarning = new ColorblindWarning();
            }
            catch
            {
                // swallow — best-effort check
            }
        }

        public enum ScreenshotType 
        {
            NORMAL,
            SNAPIT,
            MASTERIT
        }
        private void LoadScreenshot(ScreenshotType type)
        {
            // Using WinForms for the openFileDialog because it's simpler and much easier
            using (OpenFileDialog openFileDialog = new OpenFileDialog())
            {
                openFileDialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
                openFileDialog.Filter = "image files (*.png)|*.png|All files (*.*)|*.*";
                openFileDialog.FilterIndex = 2;
                openFileDialog.RestoreDirectory = true;
                openFileDialog.Multiselect = true;

                if (openFileDialog.ShowDialog() == DialogResult.OK)
                {
                    string[] fileNames = openFileDialog.FileNames;
                    Task.Run(
                        () =>
                    {
                        try
                        {
                            // TODO: This
                            foreach (string file in fileNames)
                            {
                                if (type == ScreenshotType.NORMAL)
                                {
                                    AddLog("Testing file: " + file);

                                    //Get the path of specified file
                                    using (Bitmap image = new Bitmap(file))
                                    {
                                        _windowInfo.UseImage(image);
                                        OCR.ProcessRewardScreen(image);
                                    }
                                } else if (type == ScreenshotType.SNAPIT)
                                {
                                    AddLog("Testing snapit on file: " + file);

                                    using (Bitmap image = new Bitmap(file))
                                    {
                                        _windowInfo.UseImage(image);
                                        OCR.ProcessSnapIt(image, image, new System.Drawing.Point(0, 0));
                                    }
                                } else if (type == ScreenshotType.MASTERIT)
                                {
                                    AddLog("Testing masterit on file: " + file);

                                    using (Bitmap image = new Bitmap(file))
                                    {
                                        _windowInfo.UseImage(image);
                                        OCR.ProcessProfileScreen(image);
                                    }
                                }
                            }
                        }
                        catch (Exception e)
                        {
                            AddLog(e.Message);
                            AddLog(e.StackTrace);
                            StatusUpdate("Failed to load image", 1);
                        }
                    });
                }
                else
                {
                    StatusUpdate("Failed to load image", 1);
                    if (type == ScreenshotType.NORMAL)
                    {
                        OCR.processingActive = false;
                    }
                }
            }
        }

        // Switch to logged in mode for warfrane.market systems
        public void LoggedIn()
        { //this is bullshit, but I couldn't call it in login.xaml.cs because it doesn't properly get to the main window
            RunOnUIThread(mw => mw.LoggedIn());

            // start the AFK timer
            latestActive = DateTime.UtcNow.AddMinutes(1);
            TimeSpan startTimeSpan = TimeSpan.Zero;
            TimeSpan periodTimeSpan = TimeSpan.FromMinutes(1);
            
            // Dispose previous timer to prevent accumulating orphaned timers
            timer?.Dispose();
            timer = new System.Threading.Timer((e) =>
            {
                TimeoutCheck();
            }, null, startTimeSpan, periodTimeSpan);
        }

        /// <summary>
        /// Register a callback to be ran once initialization (including data load) is complete. 
        /// If initialization is already done, callback gets invoked immediately
        /// The callback is always ran on the GUI thread
        /// </summary>
        /// <param name="onLoading">The callback</param>
        public static void RegisterOnFinishedLoading(EventHandler onLoading)
        {
            System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
            {
                if (Initialized)
                {
                    onLoading(null, EventArgs.Empty);
                }
                else
                {
                    OnInitialized += onLoading;
                }
            });
        }


        public static void FinishedLoading()
        {
            System.Windows.Application.Current.Dispatcher.Invoke(() => 
            { 
                Initialized = true;
                OnInitialized?.Invoke(null, EventArgs.Empty);
            });
        }
        public static void UpdateMarketStatus(string msg)
        {
            _ = UpdateMarketStatusAsync(msg);
        }

        public static string BuildVersion { get => buildVersion; }

        public static int VersionToInteger(string vers)
        {
            int ret = 0;
            string[] versParts = Regex.Replace(vers, "[^0-9.]+", "").Split('.');
            if (versParts.Length == 3)
                for (int i = 0; i < versParts.Length; i++)
                {
                    if (versParts[i].Length == 0)
                        return -1;
                    ret += Convert.ToInt32(int.Parse(versParts[i], Main.culture) * Math.Pow(100, 2 - i));
                }

            return ret;
        }

        // Glob
        public static System.Globalization.CultureInfo culture = new System.Globalization.CultureInfo("en", false);

        public static void SignOut()
        {
            timer?.Dispose();
            timer = null;
            RunOnUIThread(mw => mw.SignOut());
        }
    }

    public class Status
    {
        public string Message { get; set; }
        public int Severity { get; set; }

        public Status(string msg, int ser)
        {
            Message = msg;
            Severity = ser;
        }
    }

}
