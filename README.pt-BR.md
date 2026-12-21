# ☕ CoffeeAwake

<div align="center">
  <img src="https://img.shields.io/badge/.NET-8.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt=".NET 8.0"/>
  <img src="https://img.shields.io/badge/C%23-WinForms-239120?style=for-the-badge&logo=csharp&logoColor=white" alt="C#"/>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6?style=for-the-badge&logo=windows&logoColor=white" alt="Windows 10/11"/>
  <img src="https://img.shields.io/badge/license-MIT-green?style=for-the-badge" alt="License MIT"/>
</div>

<p align="center">
  <a href="README.md">🇺🇸 English</a> | <b>🇧🇷 Português</b>
</p>

---

> **Utilitário ultraleve nativo na bandeja do Windows** que mantém o PC acordado de forma limpa usando a API Win32 `SetThreadExecutionState` — sem simular teclas/mouse, sem alterar planos de energia e sem privilégios de administrador.

---

## 📸 Capturas de Tela

### Menu Nativo na Bandeja & Prévia do Modo Ativo
<p align="center">
  <img src="assets/tray-showcase.png" alt="CoffeeAwake — Menu na Bandeja do Sistema" width="900"/>
</p>

---

## ✨ Funcionalidades

| Funcionalidade | Detalhes |
| :--- | :--- |
| **API Win32 Nativa** | Chama `SetThreadExecutionState(ES_CONTINUOUS \| ES_SYSTEM_REQUIRED \| ES_DISPLAY_REQUIRED)` — zero simulação de input |
| **Sessões Temporizadas Thread-Safe** | Desativação automática após **1h / 2h / 4h** com marshaling via `SynchronizationContext` para a thread da UI |
| **Interface Bilíngue (EN / PT)** | Padrão em **Inglês (EN-US)** com alternância instantânea para **Português (PT-BR)** direto no menu |
| **Menu Escuro de Alto Contraste** | `ModernColorTable` escuro com tipografia clara legível, ação principal em negrito e notificações |
| **Duplo-Clique Rápido** | Liga/desliga o modo acordado instantaneamente clicando duas vezes no ícone da bandeja |
| **Iniciar com o Windows (Sem UAC)** | Entrada opcional em `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` sem elevação |
| **Instância Única & Proteção contra Crash** | Mutex nomeado + liberação garantida do estado acordado na saída ou em exceções não tratadas |

---

## 🏗️ Arquitetura & Stack

- **C# / .NET 8 (WinForms `ApplicationContext`)** — Sem janela principal e consumo mínimo de RAM
- **P/Invoke (`kernel32.dll`)** — Chamada direta à `SetThreadExecutionState` com garantia per-thread
- **Ícones GDI+ (`IconFactory`)** — Geração vetorial programática sem depender de arquivos externos
- **Inno Setup (`setup.iss`)** — Script opcional de instalador para Windows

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
    ├── app.manifest                    # Sem UAC, DPI-aware por monitor
    ├── Program.cs                      # Mutex de instância única e proteção global
    ├── TrayApplicationContext.cs       # Bandeja bilíngue, menu escuro e marshaling UI
    ├── Native/NativeMethods.cs         # P/Invoke para SetThreadExecutionState
    ├── Services/AwakeService.cs        # Máquina de estados thread-safe e timers
    ├── Services/StartupService.cs      # Registro HKCU de inicialização
    └── UI/IconFactory.cs               # Renderizador GDI+ dos ícones da bandeja
```

---

## 🚀 Instalação & Uso

### Desenvolvimento (Windows 10/11 + .NET 8 SDK)

```powershell
git clone https://github.com/gasiso/CoffeeAwake.git
cd CoffeeAwake/src/CoffeeAwake
dotnet run
```

### Publicar Executável Único (Self-Contained)

```powershell
dotnet publish src/CoffeeAwake/CoffeeAwake.csproj `
    -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishReadyToRun=true `
    -o ./publish/win-x64
```

### Como Usar

1. Execute `CoffeeAwake.exe` — um ícone de xícara aparece na bandeja do sistema.
2. **Duplo-clique** no ícone para ativar/desativar imediatamente.
3. **Clique direito** para sessões temporizadas (`1h / 2h / 4h`), **Iniciar com o Windows** e alternância **EN / PT**.

---

## 📄 Licença

Este projeto está sob a **Licença MIT** — consulte o arquivo [LICENSE](LICENSE) para detalhes.
