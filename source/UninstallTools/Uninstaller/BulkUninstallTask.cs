/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Threading;
using Klocman.Extensions;
using Klocman.Localising;
using UninstallTools.Winget;

namespace UninstallTools.Uninstaller
{
    public sealed class BulkUninstallTask : IDisposable
    {
        private readonly object _operationLock = new();
        private int _concurrentUninstallerCount = 1;
        private bool _finished;
        private Thread _workerThread;

        /// <exception cref="ArgumentNullException"><paramref name="taskList" /> is null.</exception>
        /// <exception cref="OverflowException">
        ///     The number of elements in <paramref name="taskList" /> is larger than
        ///     <see cref="F:System.Int32.MaxValue" />.
        /// </exception>
        internal BulkUninstallTask(IReadOnlyList<BulkUninstallEntry> taskList, BulkUninstallConfiguration configuration)
        {
            Configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));

            if (taskList == null) throw new ArgumentNullException(nameof(taskList));
            if (taskList.Count < 1) throw new ArgumentException("Task list can't be empty");

            AllUninstallersList = new List<BulkUninstallEntry>();
            for (var index = 0; index < taskList.Count; index++)
            {
                var bulkUninstallEntry = taskList[index];
                bulkUninstallEntry.Id = index + 1;
                AllUninstallersList.Add(bulkUninstallEntry);
            }

            _finished = false;
            Aborted = false;
        }

        /// <summary>
        ///     Stop the task: waiting entries are skipped and the running ones are abandoned (their processes are
        ///     left running and are no longer watched).
        /// </summary>
        public bool Aborted { get; set; }

        /// <summary>
        ///     Skip the waiting entries and start no other. The running entries are not touched and the task
        ///     finishes when they do.
        /// </summary>
        public bool StopStarting
        {
            get => _stopStarting;
            set => _stopStarting = value;
        }

        private volatile bool _stopStarting;
        public BulkUninstallConfiguration Configuration { get; }

        public bool Finished
        {
            get { return _finished; }
            private set
            {
                if (_finished == value) return;

                _finished = value;
                OnStatusChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public IList<BulkUninstallEntry> AllUninstallersList { get; }

        public int ConcurrentUninstallerCount
        {
            get { return _concurrentUninstallerCount; }
            set { _concurrentUninstallerCount = Math.Min(1000, Math.Max(1, value)); }
        }

        public static IEnumerable<T> SortIntelligently<T>(IEnumerable<T> entries, Func<T, BulkUninstallEntry> entryGetter)
        {
            var query = from x in entries
                        let item = entryGetter(x)
                        orderby
                            // For safety always run simple deletes last so that actual uninstallers have a chance to run
                            item.UninstallerEntry.UninstallerKind == UninstallerType.SimpleDelete ascending,
                            // Run interactive uninstallers first
                            item.IsSilentPossible ascending,
                            // Updates usually get uninstalled by their parent uninstallers
                            item.UninstallerEntry.IsUpdate ascending,
                            // SysCmps and Protected usually get uninstalled by their parent, user-visible uninstallers
                            item.UninstallerEntry.SystemComponent ascending,
                            item.UninstallerEntry.IsProtected ascending,
                            // Calculate number of digits (Floor of Log10 + 1) and divide it by 4 to create buckets of sizes
                            Math.Round(Math.Floor(Math.Log10(item.UninstallerEntry.EstimatedSize.GetKbSize(true)) + 1) / 4) descending,
                            // Prioritize Msi uninstallers because they tend to take the longest
                            item.UninstallerEntry.UninstallerKind == UninstallerType.Msiexec descending,
                            // Final sorting to get things deterministic
                            item.UninstallerEntry.EstimatedSize.GetKbSize(true) descending
                        select x;
            return query;
        }

        private BulkUninstallEntry _preferred;

        public bool TrySkipQueued(BulkUninstallEntry entry)
        {
            return !Finished && !StopStarting && !Aborted && AllUninstallersList.Contains(entry)
                   && entry.TrySkipQueued();
        }

        public bool TryRunNext(BulkUninstallEntry entry)
        {
            if (Finished || StopStarting || Aborted || !AllUninstallersList.Contains(entry)
                || entry.CurrentStatus != UninstallStatus.Waiting || entry.IsRunning) return false;

            Interlocked.Exchange(ref _preferred, entry);
            return true;
        }

        public bool OneLoudLimit { get; set; } = true;

        public void Dispose()
        {
            OnStatusChanged = null;
            // The worker thread outlives this object unless it is told to stop starting entries
            StopStarting = true;
            _finished = true;
        }

        public event EventHandler OnStatusChanged;

        public static object DisplayNameAspectGetter(object rowObj)
        {
            var temp = rowObj as BulkUninstallEntry;
            return temp?.UninstallerEntry.DisplayName;
        }

        public static object IsSilentAspectGetter(object rowObj)
        {
            var temp = rowObj as BulkUninstallEntry;
            return temp?.IsSilentPossible.ToYesNo();
        }

        public static object StatusAspectGetter(object rowObj)
        {
            if (rowObj is not BulkUninstallEntry temp) return null;

            var name = temp.CurrentStatus.GetLocalisedName();
            if (temp.CurrentError != null)
                name = string.Concat(name, " - ", temp.CurrentError.Message);
            else if (!string.IsNullOrEmpty(temp.CompletionNote))
                name = string.Concat(name, " - ", temp.CompletionNote);
            return name;
        }

        public void Start()
        {
            lock (_operationLock)
            {
                if (_workerThread != null && _workerThread.IsAlive)
                {
                    if (!_workerThread.Join(TimeSpan.FromSeconds(10)) && !Finished)
                        return;
                    
                    //if (Finished)
                    //{
                    //    if (!_workerThread.Join(TimeSpan.FromSeconds(10)))
                    //        _workerThread.Abort();
                    //    else
                    //        return;
                    //}
                    //else
                    //    return;
                }

                Aborted = false;
                Finished = false;

                _workerThread = new Thread(UninstallWorkerThread) { Name = "RunBulkUninstall_Worker" };
                _workerThread.Start();
            }
        }

        /// <summary>
        ///     The daemon clicks through the windows of real quiet uninstallers. A simulation starts none, so it needs no daemon.
        /// </summary>
        internal static bool ShouldStartAutomationDaemon(BulkUninstallConfiguration configuration,
            IEnumerable<BulkUninstallEntry> targets) =>
            UninstallToolsGlobalConfig.UseQuietUninstallDaemon && configuration.PreferQuiet && !configuration.Simulate &&
            targets.Any(x => x.IsSilentPossible);

        /// <summary>True while the worker thread of the task runs. The thread can outlive <see cref="Finished" />.</summary>
        internal bool IsWorkerAlive
        {
            get
            {
                var worker = _workerThread;
                return worker != null && worker.IsAlive;
            }
        }

        /// <summary>
        ///     The body of the worker thread. No exception leaves it: an exception that is not handled on a thread
        ///     ends the whole process, and the uninstallers that run would be left without a result.
        /// </summary>
        private void UninstallWorkerThread()
        {
            try
            {
                var targetList = AllUninstallersList;
                var configuration = Configuration;
                if (targetList == null || configuration == null)
                    throw new ArgumentException("BulkUninstallTask is incomplete, this should not have happened.");

                // The container rule of the trust check needs to see all entries of the task
                var entries = targetList.Select(x => x.UninstallerEntry).ToList();
                Junk.InstallLocationTrustClassifier.Prepare(entries, entries);

                if (ShouldStartAutomationDaemon(configuration, targetList))
                    StartAutomationDaemon();

            StartOfLoop:
                while (AllUninstallersList.Any(x => x.CurrentStatus == UninstallStatus.Waiting || x.IsRunning))
                {
                    do
                    {
                        if (Aborted)
                        {
                            AllUninstallersList.ForEach(x => x.SkipWaiting(false));
                            break;
                        }
                        if (StopStarting)
                        {
                            // Only this thread starts uninstallers, so an entry that is not running now stays unstarted
                            foreach (var entry in AllUninstallersList.Where(x => !x.IsRunning && x.CurrentStatus == UninstallStatus.Waiting).ToList())
                                entry.SkipWaiting(false);
                        }
                        // A simulation without a delay does not need to wait for a launch slot
                        Thread.Sleep(configuration.Simulate && UninstallToolsGlobalConfig.SimulationDelay < 500 ? 5 : 500);
                    } while (AllUninstallersList.Count(x => x.IsRunning) >= ConcurrentUninstallerCount);

                    var running =
                        AllUninstallersList.Where(x => x.CurrentStatus == UninstallStatus.Uninstalling).ToList();
                    var runningTypes = running.Select(y => WingetFallback.GetCollisionKind(y.UninstallerEntry)).ToList();
                    bool IsLoud(BulkUninstallEntry item) => !configuration.PreferQuiet || !item.IsSilentPossible;
                    var loudBlocked = OneLoudLimit && running.Any(IsLoud);

                    bool Eligible(BulkUninstallEntry x)
                    {
                        if (StopStarting || x.CurrentStatus != UninstallStatus.Waiting || (loudBlocked && IsLoud(x)))
                            return false;

                        if (CheckForTypeCollisions(WingetFallback.GetCollisionKind(x.UninstallerEntry), runningTypes))
                            return false;

                        if (CheckForAdvancedCollisions(x.UninstallerEntry, running.Select(y => y.UninstallerEntry)))
                            return false;

                        return true;
                    }

                    var preferred = Volatile.Read(ref _preferred);
                    var result = preferred != null && Eligible(preferred)
                        ? preferred : AllUninstallersList.FirstOrDefault(Eligible);
                    if (result != null)
                    {
                        try
                        {
                            Interlocked.CompareExchange(ref _preferred, null, result);
                            result.RunUninstaller(
                                new BulkUninstallEntry.RunUninstallerOptions(configuration.AutoKillStuckQuiet,
                                    configuration.RetryFailedQuiet, configuration.PreferQuiet, configuration.Simulate, this)
                                {
                                    QuietOnly = configuration.QuietOnly
                                });
                        }
                        catch (Exception ex)
                        {
                            // The checks before the start failed. Only this entry fails, the others still run
                            Trace.WriteLine($"Failed to start the uninstall of {result.UninstallerEntry?.DisplayName}: {ex}");
                            result.FailIfNotStarted(ex);
                        }
                        // Fire the event now so the interface can be updated
                        OnStatusChanged?.Invoke(this, EventArgs.Empty);
                    }
                }

                if (AllUninstallersList.Any(x => x.CurrentStatus == UninstallStatus.Paused))
                {
                    if (Aborted || StopStarting)
                    {
                        // Nobody can resume the entries any more, so they would keep this loop alive for good
                        foreach (var entry in AllUninstallersList.Where(x => x.CurrentStatus == UninstallStatus.Paused).ToList())
                            entry.SkipWaiting(false);
                    }
                    else
                    {
                        Thread.Sleep(100);
                        goto StartOfLoop;
                    }
                }
            }
            catch (Exception ex)
            {
                Trace.WriteLine("The uninstall task stopped because of an error: " + ex);
                FailRemainingEntries(ex);
            }
            finally
            {
                try
                {
                    StopAutomationDaemon();
                }
                catch (Exception ex)
                {
                    Trace.WriteLine("Failed to stop the automatizer daemon: " + ex);
                }

                try
                {
                    Finished = true;
                }
                catch (Exception ex)
                {
                    // A subscriber of OnStatusChanged failed. The task is finished all the same
                    Trace.WriteLine("A status handler of the uninstall task failed: " + ex);
                }
            }
        }

        /// <summary>
        ///     The entries that did not start get the error as their result. The entries that run are left to
        ///     finish and report their own result, so that the task is not finished while an uninstaller runs.
        /// </summary>
        private void FailRemainingEntries(Exception error)
        {
            try
            {
                var entries = AllUninstallersList.Where(x => x != null).ToList();
                foreach (var entry in entries)
                    entry.FailIfNotStarted(error);

                while (!Aborted && entries.Any(x => x.IsRunning))
                    Thread.Sleep(100);

                // An entry whose run ended without a result asks for another run, which nothing starts any more
                foreach (var entry in entries)
                    entry.FailIfNotStarted(error);
            }
            catch (Exception ex)
            {
                Trace.WriteLine("Failed to mark the entries of the uninstall task as failed: " + ex);
            }
        }

        /// <summary>
        ///     Replace the daemon process. Tests use this to avoid starting the daemon.
        /// </summary>
        internal void AttachDaemonProcess(Process process)
        {
            lock (_daemonLock)
                _quietUninstallDaemonProcess = process;
        }

        internal void StopAutomationDaemon()
        {
            NamedPipeClientStream client;
            TextWriter writer;
            Process daemon;

            // Only take the fields under the lock. Waiting for the daemon must not block the senders.
            lock (_daemonLock)
            {
                client = _client;
                writer = _writer;
                daemon = _quietUninstallDaemonProcess;
                _client = null;
                _writer = null;
                _quietUninstallDaemonProcess = null;
            }

            try
            {
                using (client)
                using (writer)
                {
                    writer?.WriteLine(@"stop");
                }

                if (daemon != null && !daemon.HasExited)
                {
                    // Without a connection the daemon can not be told to stop, so waiting would only delay the end
                    if (writer == null)
                        daemon.Kill();
                    else
                        daemon.WaitForExit(7000);
                }
            }
            catch (SystemException ex)
            {
                Trace.WriteLine(@"Failed to peacefully close automatizer daemon: " + ex);

                try { daemon?.Kill(); }
                catch (SystemException) { }
            }
        }

        Process _quietUninstallDaemonProcess;

        private void StartAutomationDaemon()
        {
            if (!UninstallToolsGlobalConfig.UninstallerAutomatizerExists)
                UninstallToolsGlobalConfig.UseQuietUninstallDaemon = false;
            else
            {
                try
                {
                    _quietUninstallDaemonProcess = Process.Start(UninstallToolsGlobalConfig.UninstallerAutomatizerPath, "/d");

                    try
                    {
                        var client = new NamedPipeClientStream(".", "UninstallAutomatizerDaemon", PipeDirection.Out);
                        var writer = new StreamWriter(client);
                        lock (_daemonLock)
                        {
                            _client = client;
                            _writer = writer;
                        }

                        client.Connect(7000);
                        writer.AutoFlush = true;
                    }
                    catch (SystemException ex)
                    {
                        UninstallToolsGlobalConfig.UseQuietUninstallDaemon = false;

                        Trace.WriteLine(@"Failed to connect to automatization daemon: " + ex);

                        StopAutomationDaemon();
                    }
                }
                catch (SystemException ex)
                {
                    UninstallToolsGlobalConfig.UseQuietUninstallDaemon = false;

                    Trace.WriteLine(@"Failed to start automatization daemon:" + ex);
                }
            }
        }

        private readonly object _daemonLock = new();
        private NamedPipeClientStream _client;
        private TextWriter _writer;

        /// <summary>
        ///     Replace the connection to the daemon. Tests use this to avoid starting the daemon.
        /// </summary>
        internal void AttachDaemonWriter(TextWriter writer)
        {
            lock (_daemonLock)
                _writer = writer;
        }

        /// <summary>
        ///     Entries run on separate threads, so the writes are serialized. A failed write means the daemon is gone.
        ///     The uninstallers keep running without it, the failure must not reach the entry that sent the ids.
        /// </summary>
        internal void SendProcessesToWatchToDeamon(IEnumerable<int> processIdsToAutomate)
        {
            var pidList = processIdsToAutomate.ToList();

            lock (_daemonLock)
            {
                if (_writer == null || (_client != null && !_client.IsConnected)) return;

                try
                {
                    foreach (var pid in pidList)
                    {
                        Debug.WriteLine("Sending pid: " + pid + " to automatizer daemon");
                        _writer.WriteLine(pid.ToString(CultureInfo.InvariantCulture));
                    }
                }
                catch (Exception ex) when (ex is IOException or ObjectDisposedException or InvalidOperationException)
                {
                    Trace.WriteLine(@"Lost the connection to the automatizer daemon, continuing without it: " + ex);
                    DropDaemonConnection();
                }
            }
        }

        private void DropDaemonConnection()
        {
            // The connection is broken, so there is nothing to say goodbye to. Closing can fail for the same reason.
            var client = _client;
            var writer = _writer;
            _client = null;
            _writer = null;

            try { writer?.Dispose(); }
            catch (Exception ex) when (ex is IOException or ObjectDisposedException) { }

            try { client?.Dispose(); }
            catch (Exception ex) when (ex is IOException or ObjectDisposedException) { }
        }

        private static bool CheckForAdvancedCollisions(ApplicationUninstallerEntry target,
            IEnumerable<ApplicationUninstallerEntry> running)
        {
            var entries = running.ToList();

            if (entries.Any(x => x.PublisherTrimmed.Equals(
                target.PublisherTrimmed, StringComparison.InvariantCultureIgnoreCase)))
                return true;

            if (target.InstallLocation.IsNotEmpty() &&
                entries.Any(x => x.InstallLocation.IsNotEmpty() &&
                                 (x.InstallLocation.StartsWith(target.InstallLocation, StringComparison.InvariantCultureIgnoreCase) ||
                                  target.InstallLocation.StartsWith(x.InstallLocation, StringComparison.InvariantCultureIgnoreCase))))
                return true;

            if (target.UninstallerKind == UninstallerType.Msiexec)
            {
                var processes = Process.GetProcessesByName("msiexec");
                if (processes.Length > 1)
                    return true;
            }

            return false;
        }

        internal static bool CheckForTypeCollisions(UninstallerType target, IEnumerable<UninstallerType> running)
        {
            switch (target)
            {
                // Might cause collisions with Msiexec, don't run concurrently
                case UninstallerType.Msiexec:
                case UninstallerType.InstallShield:
                case UninstallerType.SdbInst:
                case UninstallerType.WindowsFeature:
                case UninstallerType.WindowsUpdate:
                case UninstallerType.Unknown:
                // Chocolatey can use app's original uninstaller, so it's essentially unknown
                case UninstallerType.Chocolatey:
                // Scripts can do many things that could interfere
                case UninstallerType.PowerShell:
                // Winget runs the package's own uninstaller or removes files, and two winget runs can block each other
                case UninstallerType.Winget:
                // Update.exe runs the uninstall code of the application, which can do anything
                case UninstallerType.Squirrel:
                    target = UninstallerType.Msiexec;
                    break;

                // Can be ran concurrently
                case UninstallerType.InnoSetup:
                case UninstallerType.Steam:
                case UninstallerType.Nsis:
                case UninstallerType.StoreApp:
                case UninstallerType.SimpleDelete:
                // OculusHelper deletes the files of one application. It also stops the Oculus client and restarts
                // the Oculus service, so two of them must not run together. The check below compares the kinds
                case UninstallerType.Oculus:
                // EpicHelper.exe rewrites the one list of installations of the Epic Games launcher. Two of them must
                // not run together. The check below compares the kinds
                case UninstallerType.EpicGames:
                    break;

                default:
                    Debug.Fail("Unhandled UninstallerType - " + target);
                    goto case UninstallerType.Unknown;
            }

            foreach (var item in running)
            {
                var x = item;
                if (x == UninstallerType.InstallShield || x == UninstallerType.WindowsFeature || x == UninstallerType.SdbInst || x == UninstallerType.Unknown || x == UninstallerType.Winget || x == UninstallerType.Squirrel)
                    x = UninstallerType.Msiexec;

                if (x == target)
                {
                    return true;
                }
            }

            return false;
        }
    }
}