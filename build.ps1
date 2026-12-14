$ErrorActionPreference = "Stop"

$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$wpfDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$outExe = Join-Path $root "CalmNote.exe"

$sources = @(
    (Join-Path $root "src\Program.cs"),
    (Join-Path $root "src\Models\AppModels.cs"),
    (Join-Path $root "src\Services\NativeInterop.cs"),
    (Join-Path $root "src\Services\StorageService.cs"),
    (Join-Path $root "src\Services\WaveRecorderService.cs"),
    (Join-Path $root "src\Services\ReminderService.cs"),
    (Join-Path $root "src\UI\ThemeManager.cs"),
    (Join-Path $root "src\UI\SaveNameDialog.cs"),
    (Join-Path $root "src\UI\ReminderAlertWindow.cs"),
    (Join-Path $root "src\UI\NotesHomeView.cs"),
    (Join-Path $root "src\UI\TextNotesView.cs"),
    (Join-Path $root "src\UI\VoiceNotesView.cs"),
    (Join-Path $root "src\UI\RemindersView.cs"),
    (Join-Path $root "src\UI\MainWindow.cs")
)

$manifest = Join-Path $root "src\app.manifest"
$presCore = Join-Path $wpfDir "PresentationCore.dll"
$presFw = Join-Path $wpfDir "PresentationFramework.dll"
$winBase = Join-Path $wpfDir "WindowsBase.dll"

$cscArgs = @(
    "/nologo",
    "/target:winexe",
    "/platform:anycpu",
    "/optimize+",
    "/win32manifest:$manifest",
    "/out:$outExe",
    "/r:System.dll",
    "/r:System.Core.dll",
    "/r:System.Drawing.dll",
    "/r:System.Windows.Forms.dll",
    "/r:System.Runtime.Serialization.dll",
    "/r:System.Xml.dll",
    "/r:System.Xaml.dll",
    "/r:$presCore",
    "/r:$presFw",
    "/r:$winBase"
) + $sources

Write-Host "Compiling CalmNote.exe..."
& $csc @cscArgs

if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

$info = Get-Item $outExe
Write-Host ("Build succeeded: {0} ({1:N0} bytes)" -f $info.FullName, $info.Length)
