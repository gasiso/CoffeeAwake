# ☕ CoffeeAwake

<div align="center">
  <img src="https://img.shields.io/badge/.NET-8.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt=".NET 8.0"/>
  <img src="https://img.shields.io/badge/C%23-WinForms-239120?style=for-the-badge&logo=csharp&logoColor=white" alt="C#"/>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6?style=for-the-badge&logo=windows&logoColor=white" alt="Windows 10/11"/>
  <img src="https://img.shields.io/badge/license-MIT-green?style=for-the-badge" alt="License MIT"/>
</div>

<p align="center">
  <b>🇺🇸 English</b> | <a href="README.pt-BR.md">🇧🇷 Português</a>
</p>

---

> **Ultra-lightweight native Windows tray utility** that keeps your PC awake cleanly via Win32 `SetThreadExecutionState` — no fake keystrokes, no power-plan overrides, no admin privileges required.

---

## 📸 Screenshots

### Native Dark System Tray Menu & Awake State Preview
<p align="center">
  <img src="assets/tray-showcase.png" alt="CoffeeAwake — System Tray Menu and Architecture Preview" width="900"/>
</p>

---

## ✨ Features

| Feature | Details |
| :--- | :--- |
| **Native Win32 API** | Calls `SetThreadExecutionState(ES_CONTINUOUS \| ES_SYSTEM_REQUIRED \| ES_DISPLAY_REQUIRED)` — zero simulated mouse/keyboard events |
| **Thread-Safe Timed Sessions** | Auto-deactivate after **1h / 2h / 4h** with `SynchronizationContext` marshaling back to the originating UI thread |
| **Bilingual Tray UI (EN / PT)** | Defaults to **English (EN-US)** with an instant in-menu toggle to **Portuguese (PT-BR)** |
| **Dark-Styled Tray Menu** | High-contrast dark `ModernColorTable` with legible light typography, bold primary action, and balloon notifications |
| **Double-Click Toggle** | Instant on/off toggle right from the notification area icon |
| **Start with Windows (No UAC)** | Optional `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` integration without elevation |
| **Single-Instance & Crash Guard** | Named Mutex enforcement + guaranteed awake-state cleanup on normal exit and unhandled exceptions |

---

## 🏗️ Architecture & Stack

- **C# / .NET 8 (WinForms `ApplicationContext`)** — Zero main window, minimal memory footprint
- **P/Invoke (`kernel32.dll`)** — Direct `SetThreadExecutionState` interop with per-thread safety
- **GDI+ Vector Icons (`IconFactory`)** — Programmatic active/inactive coffee icons with zero external asset files
- **Inno Setup (`setup.iss`)** — Optional standalone Windows installer script

```text
CoffeeAwake/
├── .gitignore
├── LICENSE
├── README.md
├── README.pt-BR.md
├── setup.iss
├── assets/
│   └── tray-showcase.png
└── src/CoffeeAwake/
    ├── CoffeeAwake.csproj
    ├── app.manifest                    # No UAC, per-monitor DPI aware
    ├── Program.cs                      # Single-instance mutex & global crash guard
    ├── TrayApplicationContext.cs       # Bilingual tray icon, dark menu & UI marshaling
    ├── Native/NativeMethods.cs         # P/Invoke wrapper for SetThreadExecutionState
    ├── Services/AwakeService.cs        # Thread-safe state machine & timed sessions
    ├── Services/StartupService.cs      # HKCU Windows startup registry helper
    └── UI/IconFactory.cs               # Programmatic GDI+ tray icon renderer
```

---

## 🚀 Installation & Usage

### Run in Development (Windows 10/11 + .NET 8 SDK)

```powershell
git clone https://github.com/gasiso/CoffeeAwake.git
cd CoffeeAwake/src/CoffeeAwake
dotnet run
```

### Publish Standalone Single-File EXE

```powershell
dotnet publish src/CoffeeAwake/CoffeeAwake.csproj `
    -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishReadyToRun=true `
    -o ./publish/win-x64
```

### Usage

1. Launch `CoffeeAwake.exe` — a coffee cup icon appears in the system tray.
2. **Double-click** the tray icon to toggle awake mode on or off.
3. **Right-click** to access timed sessions (`1h / 2h / 4h`), **Start with Windows**, and the **EN / PT** language toggle.

---

## 📄 License

This project is licensed under the **MIT License** — see the [LICENSE](LICENSE) file for details.
