using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace GTA6LauncherSetup
{
    public partial class MainWindow : Window
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        private struct DISPLAY_DEVICE
        {
            public int cb;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string DeviceName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string DeviceString;
            public int StateFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string DeviceID;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string DeviceKey;
        }

        [DllImport("user32.dll", CharSet = CharSet.Ansi)]
        private static extern bool EnumDisplayDevices(string? lpDevice, uint iDevNum, ref DISPLAY_DEVICE lpDisplayDevice, uint dwFlags);

        private string _detectedGpuVendor = "AMD";
        private string _detectedGpuName = "";
        private string _detectedVramText = "";
        private string _gameExecutablePath = "";

        public MainWindow()
        {
            InitializeComponent();
            DetectHardware();
            AutoDetectGamePath();
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }

        private void BtnMinimize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void DetectHardware()
        {
            try
            {
                string gpuName = "";
                string vendor = "";
                string vramText = "";

                // Método 1: EnumDisplayDevices do Windows (Direto do driver gráfico em user32.dll, 100% nativo)
                try
                {
                    var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    var device = new DISPLAY_DEVICE();
                    device.cb = Marshal.SizeOf(device);

                    for (uint id = 0; EnumDisplayDevices(null, id, ref device, 0); id++)
                    {
                        string name = device.DeviceString?.Trim() ?? "";
                        if (!string.IsNullOrWhiteSpace(name) &&
                            !name.Contains("Basic", StringComparison.OrdinalIgnoreCase) &&
                            !name.Contains("RdpIdd", StringComparison.OrdinalIgnoreCase) &&
                            !name.Contains("Citrix", StringComparison.OrdinalIgnoreCase) &&
                            !name.Contains("Virtual", StringComparison.OrdinalIgnoreCase) &&
                            seen.Add(name))
                        {
                            if (name.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase) ||
                                name.Contains("GeForce", StringComparison.OrdinalIgnoreCase))
                            {
                                gpuName = name;
                                vendor = "NVIDIA";
                                break;
                            }
                            if (name.Contains("AMD", StringComparison.OrdinalIgnoreCase) ||
                                name.Contains("Radeon", StringComparison.OrdinalIgnoreCase))
                            {
                                gpuName = name;
                                vendor = "AMD";
                                break;
                            }
                            if (string.IsNullOrEmpty(gpuName))
                            {
                                gpuName = name;
                            }
                        }
                        device.cb = Marshal.SizeOf(device);
                    }
                }
                catch { }

                // Método 2: Registro do Windows (HKLM Class\{4d36e968-e325-11ce-bfc1-08002be10318})
                if (string.IsNullOrEmpty(vendor))
                {
                    try
                    {
                        using var baseKey = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}");
                        if (baseKey != null)
                        {
                            foreach (string subName in baseKey.GetSubKeyNames())
                            {
                                if (!subName.StartsWith("00")) continue;
                                try
                                {
                                    using var sub = baseKey.OpenSubKey(subName);
                                    if (sub == null) continue;
                                    string desc = sub.GetValue("DriverDesc")?.ToString() ?? "";
                                    if (string.IsNullOrWhiteSpace(desc)) continue;

                                    if (desc.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase) ||
                                        desc.Contains("GeForce", StringComparison.OrdinalIgnoreCase))
                                    {
                                        gpuName = desc;
                                        vendor = "NVIDIA";
                                        break;
                                    }
                                    if (desc.Contains("AMD", StringComparison.OrdinalIgnoreCase) ||
                                        desc.Contains("Radeon", StringComparison.OrdinalIgnoreCase))
                                    {
                                        gpuName = desc;
                                        vendor = "AMD";
                                        break;
                                    }
                                    if (string.IsNullOrEmpty(gpuName) && !desc.Contains("Basic", StringComparison.OrdinalIgnoreCase))
                                    {
                                        gpuName = desc;
                                    }
                                }
                                catch { }
                            }
                        }
                    }
                    catch { }
                }

                // Método 3: Fallback WMI (caso métodos nativos não tenham identificado o fabricante)
                if (string.IsNullOrEmpty(vendor))
                {
                    try
                    {
                        using var searcher = new ManagementObjectSearcher("SELECT Name, AdapterRAM FROM Win32_VideoController");
                        foreach (ManagementObject mo in searcher.Get())
                        {
                            string name = mo["Name"]?.ToString() ?? "";
                            if (string.IsNullOrWhiteSpace(name)) continue;

                            if (name.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase) ||
                                name.Contains("GeForce", StringComparison.OrdinalIgnoreCase))
                            {
                                gpuName = name;
                                vendor = "NVIDIA";
                                break;
                            }
                            if (name.Contains("AMD", StringComparison.OrdinalIgnoreCase) ||
                                name.Contains("Radeon", StringComparison.OrdinalIgnoreCase))
                            {
                                gpuName = name;
                                vendor = "AMD";
                                break;
                            }
                            if (string.IsNullOrEmpty(gpuName))
                            {
                                gpuName = name;
                            }
                        }
                    }
                    catch { }
                }

                // Obter VRAM se disponível via Registro
                try
                {
                    using var baseKey = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}");
                    if (baseKey != null)
                    {
                        foreach (string subName in baseKey.GetSubKeyNames())
                        {
                            if (!subName.StartsWith("00")) continue;
                            try
                            {
                                using var sub = baseKey.OpenSubKey(subName);
                                if (sub == null) continue;
                                string desc = sub.GetValue("DriverDesc")?.ToString() ?? "";
                                if (!string.IsNullOrEmpty(gpuName) && desc.Equals(gpuName, StringComparison.OrdinalIgnoreCase))
                                {
                                    object? qw = sub.GetValue("HardwareInformation.qwMemorySize");
                                    if (qw != null && ulong.TryParse(qw.ToString(), out ulong vramBytes) && vramBytes > 0)
                                    {
                                        vramText = $"{vramBytes / (1024 * 1024 * 1024)} GB VRAM";
                                        break;
                                    }
                                }
                            }
                            catch { }
                        }
                    }
                }
                catch { }

                if (string.IsNullOrWhiteSpace(gpuName))
                {
                    gpuName = "Placa de Vídeo Detectada";
                }
                if (string.IsNullOrWhiteSpace(vramText))
                {
                    vramText = "VRAM Dedicada";
                }

                _detectedGpuName = gpuName;
                _detectedVramText = vramText;
                _detectedGpuVendor = string.IsNullOrEmpty(vendor) ? "AMD" : vendor;

                TxtGpuName.Text = _detectedGpuName;
                TxtGpuDetails.Text = $"Memória de Vídeo: {_detectedVramText} | Arquitetura Gráfica D3D12 Pronta";

                if (_detectedGpuVendor == "NVIDIA")
                {
                    RbNvidia.IsChecked = true;
                    TxtGpuStatusBadge.Text = "[ NVIDIA DETECTADA: VERSÃO RTX RECOMENDADA ]";
                    TxtGpuStatusBadge.Foreground = new SolidColorBrush(Color.FromRgb(16, 185, 129));
                }
                else
                {
                    RbAmd.IsChecked = true;
                    TxtGpuStatusBadge.Text = "[ AMD DETECTADA: VERSÃO TOMMY RECOMENDADA ]";
                    TxtGpuStatusBadge.Foreground = new SolidColorBrush(Color.FromRgb(244, 63, 94));
                }
            }
            catch
            {
                _detectedGpuName = "Placa de Vídeo";
                _detectedVramText = "VRAM Dedicada";
                TxtGpuName.Text = "Placa de Vídeo Detectada";
                TxtGpuDetails.Text = "VRAM Dedicada | Selecione o perfil desejado abaixo";
                RbAmd.IsChecked = true;
                TxtGpuStatusBadge.Text = "[ SELEÇÃO DE PERFIL ]";
                TxtGpuStatusBadge.Foreground = new SolidColorBrush(Color.FromRgb(56, 189, 248));
            }
        }

        private void AutoDetectGamePath()
        {
            string defaultPath = @"C:\Games\GTA6.Xbox.v1.0.2.1-CYBERLEEK";
            if (Directory.Exists(defaultPath))
            {
                TxtGamePath.Text = defaultPath;
            }
            else
            {
                TxtGamePath.Text = @"C:\Games";
            }
            ValidateGameExe();
        }

        private void ValidateGameExe()
        {
            string folder = TxtGamePath.Text?.Trim() ?? "";
            string exe = Path.Combine(folder, "game_scarlett_master.exe");

            if (File.Exists(exe))
            {
                _gameExecutablePath = exe;
                TxtGameExeStatus.Text = "[ EXECUTÁVEL ENCONTRADO: game_scarlett_master.exe ]";
                TxtGameExeStatus.Foreground = new SolidColorBrush(Color.FromRgb(16, 185, 129));
                TxtStatusLog.Text = "Pasta verificada com sucesso! Clique em 'INSTALAR' para configurar os arquivos e o atalho.";
                TxtStatusLog.Foreground = new SolidColorBrush(Color.FromRgb(56, 189, 248));
                BtnPlayNow.IsEnabled = File.Exists(Path.Combine(folder, "victory.exe"));
            }
            else
            {
                _gameExecutablePath = "";
                TxtGameExeStatus.Text = "[ NÃO ENCONTRADO: game_scarlett_master.exe ]";
                TxtGameExeStatus.Foreground = new SolidColorBrush(Color.FromRgb(239, 68, 68));
                TxtStatusLog.Text = "Atenção: 'game_scarlett_master.exe' não foi localizado na pasta indicada. Clique em 'Procurar Pasta...' e selecione o diretório raiz do jogo.";
                TxtStatusLog.Foreground = new SolidColorBrush(Color.FromRgb(251, 191, 36));
                BtnPlayNow.IsEnabled = false;
            }
        }

        private void TxtGamePath_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            ValidateGameExe();
        }

        private void BtnBrowseFolder_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFolderDialog
            {
                Title = "Selecione a Pasta Raiz do GTA VI",
                InitialDirectory = Directory.Exists(TxtGamePath.Text) ? TxtGamePath.Text : @"C:\Games"
            };

            if (dialog.ShowDialog() == true)
            {
                TxtGamePath.Text = dialog.FolderName;
                ValidateGameExe();
            }
        }

        private void RbProfile_Checked(object sender, RoutedEventArgs e)
        {
            if (TxtGpuName == null || TxtGpuDetails == null || TxtGpuStatusBadge == null) return;

            if (RbAmd.IsChecked == true)
            {
                if (!string.IsNullOrEmpty(_detectedGpuName) &&
                    (_detectedGpuName.Contains("AMD", StringComparison.OrdinalIgnoreCase) ||
                     _detectedGpuName.Contains("Radeon", StringComparison.OrdinalIgnoreCase)))
                {
                    TxtGpuName.Text = _detectedGpuName;
                    TxtGpuDetails.Text = $"Memória: {_detectedVramText} | Otimização Belobug-AMD";
                    TxtGpuStatusBadge.Text = "[ AMD DETECTADA: VERSÃO TOMMY RECOMENDADA ]";
                }
                else
                {
                    TxtGpuName.Text = string.IsNullOrEmpty(_detectedGpuName)
                        ? "Placa de Vídeo AMD"
                        : $"{_detectedGpuName} [Perfil AMD]";
                    TxtGpuDetails.Text = "Otimização Belobug-AMD | Constant Buffers & Descarte de RAM Ativo";
                    TxtGpuStatusBadge.Text = "[ MODO AMD TOMMY ATIVO ]";
                }
                TxtGpuStatusBadge.Foreground = new SolidColorBrush(Color.FromRgb(244, 63, 94));

                TxtFeaturesSummary.Text = "• Belobug Renderer Port: Leitura direta de Constant Buffers e descritores (Redução drástica de CPU)\n• Proteção de Memória 16GB RAM: Pool dinâmico de prelúdios e teto de 256MB para streaming\n• Desbloqueio de Controles: Teclado e Mouse nativo estilo GTA V\n• Criação de atalho com ícone oficial do GTA VI na sua Área de Trabalho";
            }
            else
            {
                if (!string.IsNullOrEmpty(_detectedGpuName) &&
                    (_detectedGpuName.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase) ||
                     _detectedGpuName.Contains("GeForce", StringComparison.OrdinalIgnoreCase)))
                {
                    TxtGpuName.Text = _detectedGpuName;
                    TxtGpuDetails.Text = $"Memória: {_detectedVramText} | Otimização DexNom-NVIDIA";
                    TxtGpuStatusBadge.Text = "[ NVIDIA DETECTADA: VERSÃO RTX RECOMENDADA ]";
                }
                else
                {
                    TxtGpuName.Text = string.IsNullOrEmpty(_detectedGpuName)
                        ? "Placa de Vídeo NVIDIA"
                        : $"{_detectedGpuName} [Perfil NVIDIA]";
                    TxtGpuDetails.Text = "Otimização DexNom-NVIDIA | Pipelines RTX & Throughput Ada/Ampere";
                    TxtGpuStatusBadge.Text = "[ MODO NVIDIA RTX ATIVO ]";
                }
                TxtGpuStatusBadge.Foreground = new SolidColorBrush(Color.FromRgb(16, 185, 129));

                TxtFeaturesSummary.Text = "• NVIDIA Optimized Core: Bypass de pipelines proprietárias para GeForce RTX\n• Otimização de Throughput: Redução de sincronização host-device para arquiteturas Ada/Ampere\n• Desbloqueio de Controles: Teclado e Mouse nativo estilo GTA V\n• Criação de atalho com ícone oficial do GTA VI na sua Área de Trabalho";
            }
        }

        private async void BtnInstall_Click(object sender, RoutedEventArgs e)
        {
            string gameFolder = TxtGamePath.Text?.Trim() ?? "";
            if (string.IsNullOrEmpty(_gameExecutablePath) || !Directory.Exists(gameFolder))
            {
                MessageBox.Show("Por favor, selecione uma pasta que contenha o arquivo 'game_scarlett_master.exe'.",
                                "Executável Não Encontrado", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            BtnInstall.IsEnabled = false;
            ProgressBarInstall.Visibility = Visibility.Visible;
            ProgressBarInstall.IsIndeterminate = true;
            TxtStatusLog.Text = "Iniciando instalação dos arquivos otimizados...";

            bool isAmd = RbAmd.IsChecked == true;
            string profileName = isAmd ? "AMD Tommy (Belobug)" : "NVIDIA (RTX)";

            await Task.Run(() =>
            {
                try
                {
                    // 1. Extract victory.exe
                    string resourceName = isAmd ? "GTA6LauncherSetup.Resources.victory_amd.exe" : "GTA6LauncherSetup.Resources.victory_nvidia.exe";
                    string targetVictoryExe = Path.Combine(gameFolder, "victory.exe");

                    ExtractEmbeddedFile(resourceName, targetVictoryExe);

                    // 2. Extract gta6.ico
                    string targetIcon = Path.Combine(gameFolder, "gta6.ico");
                    ExtractEmbeddedFile("GTA6LauncherSetup.Resources.gta6.ico", targetIcon);

                    // 3. Create JOGAR_GTA_VI.bat
                    string batPath = Path.Combine(gameFolder, "JOGAR_GTA_VI.bat");
                    string batContent;

                    if (isAmd)
                    {
                        batContent = @"@echo off
title GTA VI - VIctory Tommy (AMD Otimizado)
cd /d ""%~dp0""
set VICTORY_PORT_CONSTANTS=1
set VICTORY_PORT_DESCRIPTORS=1
set VICTORY_PORT_CBV=1
set VICTORY_PORT_GUARD=1
set VICTORY_PORT_JOURNAL=1
set VICTORY_PRELUDE_POOL=1
set VICTORY_SPARE_MB=128
set VICTORY_WINDOW_KB=512
set VICTORY_WINDOW_TAILS=1
set VICTORY_WINDOW_BUDGET_MB=256
set VICTORY_TEXTURE_SWEEP=whole
set VICTORY_THIN=1
set VICTORY_THIN_THREADS=6
set VICTORY_LAND_THREADS=4
set VICTORY_UNDER_THREADS=4
set VICTORY_AMBIENT=0.8
set VICTORY_KBM_GTA=1
set VICTORY_FRAME_INTERVAL_MS=16.667
set VICTORY_OUTPUT=1920x1080
.\victory.exe play .\game_scarlett_master.exe --preload
pause
";
                    }
                    else
                    {
                        batContent = @"@echo off
title GTA VI - VIctory (NVIDIA Otimizado)
cd /d ""%~dp0""
set VICTORY_PORT_CONSTANTS=1
set VICTORY_PORT_DESCRIPTORS=1
set VICTORY_PORT_CBV=1
set VICTORY_PRELUDE_POOL=1
set VICTORY_SPARE_MB=128
set VICTORY_WINDOW_KB=512
set VICTORY_WINDOW_TAILS=1
set VICTORY_WINDOW_BUDGET_MB=256
set VICTORY_TEXTURE_SWEEP=whole
set VICTORY_THIN=1
set VICTORY_AMBIENT=0.8
set VICTORY_KBM_GTA=1
set VICTORY_OUTPUT=1920x1080
.\victory.exe run .\game_scarlett_master.exe --execute
pause
";
                    }
                    File.WriteAllText(batPath, batContent);

                    // 4. Create Desktop Shortcut
                    string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                    string shortcutPath = Path.Combine(desktopPath, "GTA VI.lnk");

                    CreateShortcut(shortcutPath, batPath, gameFolder, targetIcon, "GTA VI - VIctory Launcher Otimizado");
                }
                catch (Exception ex)
                {
                    Dispatcher.Invoke(() =>
                    {
                        MessageBox.Show($"Ocorreu um erro durante a instalação: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                    });
                }
            });

            ProgressBarInstall.IsIndeterminate = false;
            ProgressBarInstall.Value = 100;
            BtnInstall.IsEnabled = true;
            BtnPlayNow.IsEnabled = true;

            TxtStatusLog.Text = $"✅ Instalação concluída com sucesso com o perfil {profileName}!\nO atalho com o ícone oficial foi criado na sua Área de Trabalho.";
            TxtStatusLog.Foreground = new SolidColorBrush(Color.FromRgb(16, 185, 129));

            MessageBox.Show($"GTA VI configurado com sucesso para {profileName}!\n\nUm atalho com o ícone oficial foi criado na sua Área de Trabalho.",
                            "Instalação Concluída", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void BtnPlayNow_Click(object sender, RoutedEventArgs e)
        {
            string gameFolder = TxtGamePath.Text?.Trim() ?? "";
            string batPath = Path.Combine(gameFolder, "JOGAR_GTA_VI.bat");

            if (File.Exists(batPath))
            {
                var psi = new ProcessStartInfo
                {
                    FileName = batPath,
                    WorkingDirectory = gameFolder,
                    UseShellExecute = true
                };
                Process.Start(psi);
                TxtStatusLog.Text = "🚀 GTA VI iniciado com sucesso!";
            }
            else
            {
                MessageBox.Show("Arquivo de inicialização não encontrado. Por favor, clique em 'Instalar' primeiro.",
                                "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private static void ExtractEmbeddedFile(string resourceName, string outputPath)
        {
            var assembly = Assembly.GetExecutingAssembly();
            using var stream = assembly.GetManifestResourceStream(resourceName);
            if (stream == null)
            {
                // Fallback: copy from known local path if not in assembly resources during dev
                if (resourceName.Contains("amd") && File.Exists(@"C:\Users\Ismael Reichert\Desktop\VIctory-Tommy\VIctory-Belobug-AMD-main\target\release\victory.exe"))
                {
                    File.Copy(@"C:\Users\Ismael Reichert\Desktop\VIctory-Tommy\VIctory-Belobug-AMD-main\target\release\victory.exe", outputPath, true);
                    return;
                }
                if (resourceName.Contains("nvidia") && File.Exists(@"C:\Users\Ismael Reichert\AppData\Local\DexNom Runtime\victory.exe"))
                {
                    File.Copy(@"C:\Users\Ismael Reichert\AppData\Local\DexNom Runtime\victory.exe", outputPath, true);
                    return;
                }
                if (resourceName.Contains("ico") && File.Exists(@"C:\Users\Ismael Reichert\Desktop\gta6.ico"))
                {
                    File.Copy(@"C:\Users\Ismael Reichert\Desktop\gta6.ico", outputPath, true);
                    return;
                }
                throw new FileNotFoundException($"Recurso incorporado não encontrado: {resourceName}");
            }

            using var fileStream = new FileStream(outputPath, FileMode.Create, FileAccess.Write);
            stream.CopyTo(fileStream);
        }

        private static void CreateShortcut(string shortcutPath, string targetPath, string workingDir, string iconLocation, string description)
        {
            try
            {
                Type? shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType != null)
                {
                    dynamic? shell = Activator.CreateInstance(shellType);
                    if (shell != null)
                    {
                        dynamic shortcut = shell.CreateShortcut(shortcutPath);
                        shortcut.TargetPath = targetPath;
                        shortcut.WorkingDirectory = workingDir;
                        shortcut.IconLocation = iconLocation;
                        shortcut.Description = description;
                        shortcut.Save();
                    }
                }
            }
            catch { }
        }
    }
}
