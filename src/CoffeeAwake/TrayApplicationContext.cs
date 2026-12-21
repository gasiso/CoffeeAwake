// =============================================================================
// CoffeeAwake — TrayApplicationContext.cs
// Manages the system tray icon, dark-styled context menu, bilingual UI (EN/PT),
// and wires AwakeService to WinForms on the UI thread.
// =============================================================================

using System.Globalization;
using CoffeeAwake.Native;
using CoffeeAwake.Services;
using CoffeeAwake.UI;

namespace CoffeeAwake;

internal sealed class TrayApplicationContext : ApplicationContext
{
    private readonly AwakeService _awakeService;
    private readonly NotifyIcon _trayIcon;
    private readonly ContextMenuStrip _contextMenu;
    private readonly Font _menuFont;
    private readonly Font _boldMenuFont;

    private readonly System.Windows.Forms.Timer _uiTimer;
    private volatile bool _pendingIsAwake;
    private volatile bool _hasPendingUpdate;

    private bool _isPortuguese;

    private readonly ToolStripMenuItem _toggleItem;
    private readonly ToolStripMenuItem _timedMenu;
    private readonly ToolStripMenuItem _timed1h;
    private readonly ToolStripMenuItem _timed2h;
    private readonly ToolStripMenuItem _timed4h;
    private readonly ToolStripMenuItem _startupItem;
    private readonly ToolStripMenuItem _langItem;
    private readonly ToolStripMenuItem _exitItem;

    private readonly Icon _iconActive;
    private readonly Icon _iconInactive;

    public TrayApplicationContext()
    {
        // Default EN-US (with instant switch to PT-BR in the tray menu)
        _isPortuguese = false;

        _awakeService = new AwakeService(SynchronizationContext.Current);

        _iconActive = IconFactory.Create(isActive: true);
        _iconInactive = IconFactory.Create(isActive: false);

        _menuFont = new Font("Segoe UI", 9f);
        _boldMenuFont = new Font("Segoe UI", 9f, FontStyle.Bold);

        _contextMenu = BuildContextMenu(
            out _toggleItem,
            out _timedMenu,
            out _timed1h,
            out _timed2h,
            out _timed4h,
            out _startupItem,
            out _langItem,
            out _exitItem);

        _trayIcon = new NotifyIcon
        {
            Icon = _iconInactive,
            Text = TooltipText(false),
            ContextMenuStrip = _contextMenu,
            Visible = true,
        };

        _trayIcon.DoubleClick += (_, _) => _awakeService.Toggle();

        _uiTimer = new System.Windows.Forms.Timer { Interval = 200 };
        _uiTimer.Tick += OnUiTimerTick;
        _uiTimer.Start();

        _awakeService.StateChanged += OnAwakeStateChanged;
        ApplyLocalization();
    }

    private ContextMenuStrip BuildContextMenu(
        out ToolStripMenuItem toggleItem,
        out ToolStripMenuItem timedMenu,
        out ToolStripMenuItem timed1h,
        out ToolStripMenuItem timed2h,
        out ToolStripMenuItem timed4h,
        out ToolStripMenuItem startupItem,
        out ToolStripMenuItem langItem,
        out ToolStripMenuItem exitItem)
    {
        var fg = Color.FromArgb(240, 240, 240);
        var menu = new ContextMenuStrip
        {
            Renderer = new ToolStripProfessionalRenderer(new ModernColorTable()),
            Font = _menuFont,
            ForeColor = fg,
        };

        toggleItem = new ToolStripMenuItem { Font = _boldMenuFont, ForeColor = fg };
        toggleItem.Click += (_, _) => _awakeService.Toggle();

        timed1h = new ToolStripMenuItem { ForeColor = fg };
        timed1h.Click += (_, _) => _awakeService.ActivateFor(TimeSpan.FromHours(1));

        timed2h = new ToolStripMenuItem { ForeColor = fg };
        timed2h.Click += (_, _) => _awakeService.ActivateFor(TimeSpan.FromHours(2));

        timed4h = new ToolStripMenuItem { ForeColor = fg };
        timed4h.Click += (_, _) => _awakeService.ActivateFor(TimeSpan.FromHours(4));

        timedMenu = new ToolStripMenuItem { ForeColor = fg };
        timedMenu.DropDown.ForeColor = fg;
        timedMenu.DropDownItems.AddRange([timed1h, timed2h, timed4h]);

        startupItem = new ToolStripMenuItem
        {
            CheckOnClick = true,
            Checked = StartupService.IsEnabled,
            ForeColor = fg,
        };
        startupItem.CheckedChanged += OnStartupCheckedChanged;

        langItem = new ToolStripMenuItem { ForeColor = fg };
        langItem.Click += (_, _) =>
        {
            _isPortuguese = !_isPortuguese;
            ApplyLocalization();
        };

        exitItem = new ToolStripMenuItem { ForeColor = fg };
        exitItem.Click += (_, _) => ExitApplication();

        menu.Items.AddRange([
            toggleItem,
            new ToolStripSeparator(),
            timedMenu,
            new ToolStripSeparator(),
            startupItem,
            langItem,
            new ToolStripSeparator(),
            exitItem,
        ]);

        return menu;
    }

    private void ApplyLocalization()
    {
        bool awake = _awakeService.IsAwake;
        _trayIcon.Text = TooltipText(awake);

        if (_isPortuguese)
        {
            _toggleItem.Text = awake ? "☕  Desativar" : "☕  Ativar";
            _timedMenu.Text = "⏱  Manter acordado por...";
            _timed1h.Text = "1 hora";
            _timed2h.Text = "2 horas";
            _timed4h.Text = "4 horas";
            _startupItem.Text = "🚀  Iniciar com o Windows";
            _langItem.Text = "🌐  Idioma: Português (PT-BR)";
            _exitItem.Text = "✖  Sair";
        }
        else
        {
            _toggleItem.Text = awake ? "☕  Deactivate" : "☕  Activate";
            _timedMenu.Text = "⏱  Keep awake for...";
            _timed1h.Text = "1 hour";
            _timed2h.Text = "2 hours";
            _timed4h.Text = "4 hours";
            _startupItem.Text = "🚀  Start with Windows";
            _langItem.Text = "🌐  Language: English (EN-US)";
            _exitItem.Text = "✖  Exit";
        }
    }

    private void OnAwakeStateChanged(object? sender, AwakeStateChangedEventArgs e)
    {
        _pendingIsAwake = e.IsAwake;
        _hasPendingUpdate = true;
    }

    private void OnUiTimerTick(object? sender, EventArgs e)
    {
        if (!_hasPendingUpdate) return;
        _hasPendingUpdate = false;
        ApplyState(_pendingIsAwake);
    }

    private void ApplyState(bool isAwake)
    {
        // Defense-in-depth: guarantee ReleaseAwake executes on the UI thread too.
        if (!isAwake) NativeMethods.ReleaseAwake();

        _trayIcon.Icon = isAwake ? _iconActive : _iconInactive;
        ApplyLocalization();

        _trayIcon.BalloonTipTitle = "CoffeeAwake";
        _trayIcon.BalloonTipText = _isPortuguese
            ? (isAwake ? "Modo ativo — o PC não vai dormir." : "Modo inativo — o PC pode dormir normalmente.")
            : (isAwake ? "Awake mode active — sleep prevented." : "Inactive — normal power management restored.");
        _trayIcon.ShowBalloonTip(2000);
    }

    private void OnStartupCheckedChanged(object? sender, EventArgs e)
    {
        var success = StartupService.SetEnabled(_startupItem.Checked);
        if (!success)
        {
            _startupItem.CheckedChanged -= OnStartupCheckedChanged;
            _startupItem.Checked = !_startupItem.Checked;
            _startupItem.CheckedChanged += OnStartupCheckedChanged;

            MessageBox.Show(
                _isPortuguese
                    ? "Não foi possível modificar as configurações de inicialização."
                    : "Unable to modify Windows startup settings.",
                "CoffeeAwake",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }

    private void ExitApplication()
    {
        _trayIcon.Visible = false;
        _awakeService.Deactivate();
        Application.Exit();
    }

    private string TooltipText(bool isAwake) => _isPortuguese
        ? (isAwake ? "CoffeeAwake: Ativo ☕" : "CoffeeAwake: Inativo")
        : (isAwake ? "CoffeeAwake: Active ☕" : "CoffeeAwake: Inactive");

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _uiTimer.Stop();
            _uiTimer.Dispose();

            _awakeService.StateChanged -= OnAwakeStateChanged;
            _awakeService.Dispose();

            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            _contextMenu.Dispose();

            _menuFont.Dispose();
            _boldMenuFont.Dispose();
            _iconActive.Dispose();
            _iconInactive.Dispose();
        }

        base.Dispose(disposing);
    }
}

internal sealed class ModernColorTable : ProfessionalColorTable
{
    private static readonly Color Background = Color.FromArgb(30, 30, 30);
    private static readonly Color Highlight = Color.FromArgb(60, 60, 60);
    private static readonly Color Border = Color.FromArgb(70, 70, 70);
    private static readonly Color CheckBg = Color.FromArgb(80, 80, 80);

    public override Color MenuItemSelected => Highlight;
    public override Color MenuItemBorder => Color.Transparent;
    public override Color MenuItemSelectedGradientBegin => Highlight;
    public override Color MenuItemSelectedGradientEnd => Highlight;
    public override Color ToolStripDropDownBackground => Background;
    public override Color ImageMarginGradientBegin => Background;
    public override Color ImageMarginGradientMiddle => Background;
    public override Color ImageMarginGradientEnd => Background;
    public override Color MenuBorder => Border;
    public override Color CheckBackground => CheckBg;
    public override Color CheckSelectedBackground => Highlight;
    public override Color SeparatorDark => Border;
    public override Color SeparatorLight => Border;
}
