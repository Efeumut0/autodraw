using System;
using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace Autodraw;

// The automatic update in the title bar.
public partial class MainWindow
{
    /// <summary>Seconds without the mouse or keyboard before the program restarts by itself.</summary>
    private const int UpdateIdleTime = 3;

    private readonly DispatcherTimer _updateTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly Stopwatch _sinceInput = Stopwatch.StartNew();
    private string? _updatedTo;
    private bool _restartConfirmed;

    /// <summary>True if the program has to start again after it closed.</summary>
    public static bool RestartWanted { get; private set; }

    /// <param name="updatedFrom">The version from before, if the program was just updated.</param>
    public void SetUpUpdates(string? updatedFrom)
    {
        if (updatedFrom is not null)
        {
            _updatedTo = Utils.Version;
            DispatcherTimer.RunOnce(() =>
            {
                _updatedTo = null;
                ShowUpdate();
            }, TimeSpan.FromSeconds(30));
        }

        void Used(object? sender, RoutedEventArgs e) => _sinceInput.Restart();
        AddHandler(PointerMovedEvent, Used, RoutingStrategies.Tunnel, true);
        AddHandler(PointerPressedEvent, Used, RoutingStrategies.Tunnel, true);
        AddHandler(PointerWheelChangedEvent, Used, RoutingStrategies.Tunnel, true);
        AddHandler(KeyDownEvent, Used, RoutingStrategies.Tunnel, true);

        UpdateButton.Click += UpdateButtonOnClick;
        _updateTimer.Tick += (_, _) =>
        {
            if (Updater.State == UpdateState.Ready && Updater.Enabled && CanRestart()) Restart();
        };
        Updater.Changed += ShowUpdate;
        Loc.Changed += ShowUpdate;
        Closed += (_, _) =>
        {
            _updateTimer.Stop();
            Updater.Changed -= ShowUpdate;
            Loc.Changed -= ShowUpdate;
        };
        ShowUpdate();
    }

    private bool HasWork => _rawBitmap is not null || Drawing.IsDrawing || _preview is not null || _openingPreview;

    /// <summary>
    ///     Only while nothing can be lost and nobody is surprised. The window is not active while a file is being chosen
    ///     or another program is used, for example the game.
    /// </summary>
    private bool CanRestart()
    {
        return !HasWork && IsActive && _sinceInput.Elapsed.TotalSeconds >= UpdateIdleTime && _settings is null &&
               _aiPrompt is null && _actionPrompt is null && _textPrompt is null && _devwindow is null && !AreaPicker.IsOpen;
    }

    private void ShowUpdate()
    {
        var ready = Updater.State == UpdateState.Ready;
        _updateTimer.IsEnabled = ready;
        if (!ready) _restartConfirmed = false;

        UpdateButton.IsVisible = ready || Updater.State == UpdateState.Downloading || _updatedTo is not null;
        UpdateButton.Content = Updater.State switch
        {
            UpdateState.Ready when _restartConfirmed => Loc.Get("UpdateConfirm"),
            UpdateState.Ready => Loc.Get("UpdateReady", Updater.NewVersion),
            UpdateState.Downloading => Loc.Get("UpdateDownloading", Updater.NewVersion, Updater.Percent),
            _ => Loc.Get("UpdateDone", _updatedTo ?? "")
        };
        ToolTip.SetTip(UpdateButton, Loc.Get(Updater.State switch
        {
            UpdateState.Ready => "Tip_UpdateReady",
            UpdateState.Downloading => "Tip_UpdateDownloading",
            _ => "Tip_UpdateDone"
        }));
    }

    private void UpdateButtonOnClick(object? sender, RoutedEventArgs e)
    {
        if (Updater.State == UpdateState.Ready)
        {
            // The image would be gone, so one click is not enough.
            if (HasWork && !_restartConfirmed)
            {
                _restartConfirmed = true;
                ShowUpdate();
                DispatcherTimer.RunOnce(() =>
                {
                    _restartConfirmed = false;
                    ShowUpdate();
                }, TimeSpan.FromSeconds(6));
                return;
            }

            Restart();
        }
        else if (Updater.State != UpdateState.Downloading && _updatedTo is not null)
        {
            Process.Start(new ProcessStartInfo(Updater.PageOf(_updatedTo)) { UseShellExecute = true });
        }
    }

    /// <summary>Closes the program. The new version is put in place and started after that.</summary>
    private void Restart()
    {
        _updateTimer.Stop();
        Updater.Accept();
        RestartWanted = true;
        Close();
    }
}
