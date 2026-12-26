using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using SharpHook;
using MouseButton = SharpHook.Native.MouseButton;

namespace Autodraw;

/// <summary>Creates or edits an action. The caller reads <see cref="Result" /> and <see cref="Deleted" /> once it is closed.</summary>
public partial class ActionPrompt : Window
{
    private object? _data;
    private bool _tracking;
    private DateTime _trackingSince;

    public InputAction? Result { get; private set; }
    public bool Deleted { get; private set; }

    public ActionPrompt() : this(null)
    {
    }

    public ActionPrompt(InputAction? existing)
    {
        InitializeComponent();

        var titleKey = existing is null ? "ActionWindowAdd" : "ActionWindowEdit";
        Title = Loc.Get(titleKey);
        WindowTitle.Content = Loc.Get(titleKey);
        DeleteButton.IsVisible = existing is not null;

        // Same order as InputAction.ActionType.
        ActionType.SelectedIndex = (int)(existing?.Action ?? InputAction.ActionType.LeftClick);
        SpeedInput.Text = (existing?.Speed ?? 0).ToString();
        DelayInput.Text = (existing?.Delay ?? InputAction.DefaultDelay).ToString();
        _data = existing?.Position as object ?? existing?.Data;
        if (Selected == InputAction.ActionType.WriteString) InputBox.Text = existing?.Data;
        UpdateInputs();
        NumberWheel.Attach(SpeedInput, 0, 100_000, 50);
        NumberWheel.Attach(DelayInput, 0, 600_000, 50, InputAction.DefaultDelay);

        CloseAppButton.Click += (_, _) => Close();
        CancelButton.Click += (_, _) => Close();
        ConfirmButton.Click += (_, _) => Confirm();
        TrackAction.Click += (_, _) => StartTracking();
        DeleteButton.Click += (_, _) =>
        {
            Deleted = true;
            Close();
        };
        ActionType.SelectionChanged += (_, _) =>
        {
            StopTracking();
            // A position stays useful when switching between the mouse actions, everything else does not.
            if (!(NeedsPosition && _data is Vector2)) _data = null;
            UpdateInputs();
        };
        Closed += (_, _) => StopTracking();
    }

    private InputAction.ActionType Selected => (InputAction.ActionType)Math.Max(0, ActionType.SelectedIndex);

    private bool NeedsPosition => Selected is InputAction.ActionType.LeftClick or InputAction.ActionType.RightClick
        or InputAction.ActionType.MoveTo;

    private void UpdateInputs()
    {
        var isText = Selected == InputAction.ActionType.WriteString;
        InputBox.IsVisible = isText;
        TrackAction.IsVisible = !isText;
        SpeedInput.IsEnabled = NeedsPosition;
        ActionOut.Text = _data switch
        {
            Vector2 position => $"X: {position.X}, Y: {position.Y}",
            string key when !isText => Config.KeyName(key),
            _ => ""
        };
    }

    private void StartTracking()
    {
        if (_tracking) return;
        _tracking = true;
        _trackingSince = DateTime.UtcNow;
        if (NeedsPosition)
        {
            Input.taskHook.MouseClicked += OnGlobalMouseClick;
            ActionOut.Text = Loc.Get("ActionAwaitClick");
        }
        else
        {
            Input.taskHook.KeyPressed += OnGlobalKeyPress;
            ActionOut.Text = Loc.Get("ActionAwaitKey");
        }
    }

    private void StopTracking()
    {
        _tracking = false;
        Input.taskHook.MouseClicked -= OnGlobalMouseClick;
        Input.taskHook.KeyPressed -= OnGlobalKeyPress;
    }

    // These run on the thread of the global hook.
    private void OnGlobalMouseClick(object? sender, MouseHookEventArgs e)
    {
        if (e.Data.Button is not (MouseButton.Button1 or MouseButton.Button2)) return;
        // Ignore the click on the Pick button itself.
        if (DateTime.UtcNow - _trackingSince < TimeSpan.FromMilliseconds(150)) return;
        FinishTracking(new Vector2(e.Data.X, e.Data.Y));
    }

    private void OnGlobalKeyPress(object? sender, KeyboardHookEventArgs e)
    {
        FinishTracking(e.Data.KeyCode.ToString());
    }

    private void FinishTracking(object data)
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (!_tracking) return;
            StopTracking();
            _data = data;
            UpdateInputs();
        });
    }

    private void Confirm()
    {
        if (Selected == InputAction.ActionType.WriteString) _data = InputBox.Text;
        if (_data is null or "")
        {
            ActionOut.Text = Loc.Get(Selected == InputAction.ActionType.WriteString ? "ActionNeedsText"
                : NeedsPosition ? "ActionNeedsPosition" : "ActionNeedsKey");
            return;
        }

        Result = new InputAction(Selected, _data)
        {
            Speed = Utils.ParseNumber(SpeedInput.Text, 0, 100_000, 0),
            Delay = Utils.ParseNumber(DelayInput.Text, 0, 600_000, InputAction.DefaultDelay)
        };
        Close();
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) return;
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && e.GetPosition(this).Y <= 20)
            BeginMoveDrag(e);
    }
}
