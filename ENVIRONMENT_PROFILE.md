# Технический профиль окружения — «Автозапуск»

## Система и платформа
- ОС: Windows 11 Pro 24H2 (10.0.26100.4652), x64, локаль ru-RU.
- PowerShell: Windows PowerShell 5.1.26100.4652 и PowerShell 7.7.1 (`pwsh`).
- .NET Framework: 4.8.1 (4.8.09032, Release 533320), компонент Windows.
- .NET: SDK 10.0.405; рантаймы Microsoft.NETCore.App и Microsoft.WindowsDesktop.App 8.0.34 / 10.0.16 (x64).

## Компиляторы, SDK и сборщики
- C#: компилятор из .NET SDK 10.0.405, поддержка C# 14.
- Сборка проекта: `pwsh -NoProfile -File .\build.ps1` или `powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1`.
- `build.ps1` вызывает `dotnet publish StartupManager.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true` и копирует `StartupManager.exe` в корень проекта.
- Отсутствуют: Visual Studio / Build Tools, Windows SDK 10, Reference Assemblies, MSVC, GCC, Clang, Java, Go, Rust.

## Прикладные инструменты
- Python 3.14.11 + pip 26.3: %LOCALAPPDATA%\Programs\Python\Python314\python.exe; launcher py.
- Node.js v26.12.1 + npm 11.20.0: C:\Program Files\nodejs\node.exe.
- Git 2.56.1.windows.1: C:\Program Files\Git\cmd\git.exe.

## Стек приложения «Автозапуск»
- WinForms под .NET 10 (`net10.0-windows`), C# 14, без NuGet и сторонних библиотек.
- Проект: `StartupManager.csproj` (SDK-style); управляемые зависимости входят в Windows Desktop / общий рантайм: WinForms, System.Drawing.Common, Microsoft.Win32.Registry, System.Security.Principal.Windows, Microsoft.CSharp (`dynamic` COM).
- WinAPI/COM: реестр, файловая система, dynamic COM Schedule.Service (Task Scheduler), WScript.Shell (ярлыки), srclient.dll (SRSetRestorePointW), kernel32.dll (AttachConsole), user32.dll (SendMessage).
- Manifest: requireAdministrator, Common Controls 6.0, supportedOS; DPI-режим SystemAware задаётся через `Application.SetHighDpiMode`; версия 2.0.0.0.
- Метаданные сборки и версия 2.0 заданы в `StartupManager.csproj`.
- Иконка: `assets\app.ico` (`ApplicationIcon`), пересоздаётся `tools\make-icon.ps1` (System.Drawing) из `assets\app-icon.png`; исходники: `src\*.cs` (17 файлов).
- Публикация по умолчанию framework-dependent single-file; для машин без .NET 10 Desktop Runtime предусмотрен ключ `-SelfContained`.
