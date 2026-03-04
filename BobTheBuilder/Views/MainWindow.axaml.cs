using System;
using System.CodeDom;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using System.Threading.Tasks;
using BobTheBuilder.Services;
using Avalonia.Layout;
using Avalonia.Threading;
using System.Collections.Generic;
using Avalonia.Platform.Storage;
using System.IO;
using Tmds.DBus.Protocol;

namespace BobTheBuilder.Views;

public partial class MainWindow : Window
{
    private readonly IMockService _mockService;
    private readonly IUsbDetector _usbDetector;
    private readonly IBlHostService _blHostService;
    private readonly IRpibootService _rpibootService;
    private bool _isRunning = false;
    private string _selectedImagePath;

    // we will make this these in config but I do not expect them to change.
    private const string Rpiboot = "rpiboot";
    private const string Sdphost = "sdphost";
    private const string Blhost = "Blhost";
    
    private const string FlashloaderBinFile = "onyScanBase_B0103R_03032025.tlimg";
    private const string FirmwareImageBaseAddr = "0x60000000";
    private const string FirmwareImageFile = "";
    // I need to find the firmware image file for now lets just get it running. 
    
    public MainWindow(IMockService mockService, IUsbDetector usbDetector, IBlHostService blHostService, IRpibootService rpibootService)
    {
        _mockService = mockService;
        _usbDetector = usbDetector;
        _blHostService = blHostService;
        _rpibootService = rpibootService;
        InitializeComponent();
        StartUsbMonitoring();
    }

    public MainWindow()
    {
        InitializeComponent();
    }

    private void StartUsbMonitoring()
    {
        if (_usbDetector == null) return;

        _usbDetector.UsbDeviceConnected += OnUsbDeviceConnected;
        _usbDetector.UsbDeviceDisconnected += OnUsbDeviceDisconnected;
        _usbDetector.Start();
    }

    /// <summary>
    /// On connecting the usb device shows in the screen.
    /// </summary>
    /// <param name="deviceName"></param>
    private void OnUsbDeviceConnected(string deviceName)
    {
        Dispatcher.UIThread.Post(() =>
        {
            TblUsbStatus.Text = "Connected";
            TblUsbStatus.Foreground = Brushes.Green;
            TbxBuildOutput.Text += $"\n{deviceName}\n";
        });
    }

    /// <summary>
    /// On disconnecting the divice shows in the screen.
    /// </summary>
    /// <param name="deviceName"></param>
    private void OnUsbDeviceDisconnected(string deviceName)
    {
        Dispatcher.UIThread.Post(() =>
        {
            TblUsbStatus.Text = "Disconnected";
            TblUsbStatus.Foreground = Brushes.Red;
            TbxBuildOutput.Text += $"\n{deviceName}\n";
        });
    }

  
    private async void BtnSelectFile_Click(object sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Select Image File",
            AllowMultiple = false
        });

        if (files.Count >= 1)
        {
            _selectedImagePath = files[0].Path.LocalPath;
            TbxFilePath.Text = _selectedImagePath;
        }
    }

    private void EnsureFileExists(string filePath)
    {
        if (string.IsNullOrEmpty(filePath))
        {
            throw new FileNotFoundException("No file was selected.");
        }
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"The selected file could not be found at the path: {filePath}");
        }
    }

    /// <summary>
    /// This is the button which starts the build process.
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private async void BtnBuild_Click(object sender, RoutedEventArgs e)
    {
        if (_isRunning) return;

        try
        {
            _isRunning = true;
            
            // Update Button State
            BtnBuild.IsEnabled = false;
            BtnBuild.Background = Brushes.Red;
            BtnBuild.Content = "Running...";

            // Update Status Text
            TbxStatus.Text = "Running";
            TbxStatus.Foreground = Brushes.Orange;

            // Update Build Output
            TbxBuildOutput.Foreground = Brushes.Green;
            TbxBuildOutput.Text = "Running.......\n";

            // Validate the selected file path all of them  as static list 
           // EnsureFileExists(_selectedImagePath);

           // Stage 1 in here.
            var resut = await runBuild();
            if (!resut.Contains("Error"))
            {
                // we cna move on 
                var result = await _rpibootService.RunRpibootAsync(new List<string> { _selectedImagePath });
            }

            TbxBuildOutput.Text += "\nFinished";
            TbxStatus.Text = "Finished";
            TbxStatus.Foreground = Brushes.Green;
        }
        catch (Exception exception)
        {
            TbxBuildOutput.Foreground = Brushes.Red;
            TbxBuildOutput.Text += $"\nFailed: {exception.Message}\n";
            TbxStatus.Text = "Failed";
            TbxStatus.Foreground = Brushes.Red;
        }
        finally
        {
            _isRunning = false;
            BtnBuild.IsEnabled = true;
            BtnBuild.Background = Brush.Parse("#10B981"); // Restore original green color
            
            // Restore original button content structure
            var stackPanel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            stackPanel.Children.Add(new TextBlock { Text = "▶", VerticalAlignment = VerticalAlignment.Center, FontSize = 12 });
            stackPanel.Children.Add(new TextBlock { Text = "Build", VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeight.Bold });
            BtnBuild.Content = stackPanel;
        }
    }
    
    private async Task<string> runBuild()
    {
        // This is terrible I need to clean this all up later 
        try
        {
            TbxBuildOutput.Text += "\n 1. Check Load Flashloader Stub via SDP";
         var result = await   _blHostService.RunBlHostAsync(Sdphost,
                $"-u 0x1fc9,0x0145 -- write-file 0x20205800 \"{FlashloaderBinFile}", true);
        if (result.Contains("Error")) { TbxBuildOutput.Text = result;
            return result;
        }
         
         TbxBuildOutput.Text +=  "\n 2. Run Flashloader Stub via SDPExecute";
         result=  await _blHostService.RunBlHostAsync(Sdphost, "-u 0x1fc9,0x0145 -- jump-address 0x20205800", true);
         if (result.Contains("Error")) { TbxBuildOutput.Text = result;
             return result;
         }
         TbxBuildOutput.Text +=  "\n Configure RAM Struct (serial_nor_config_option_t)";
         result=  await   _blHostService.RunBlHostAsync(Blhost,
             "-t 5242000 -u 0x15A2,0x0073 -j -- fill-memory 538976256 4 3221226503 word");
         if (result.Contains("Error")) { TbxBuildOutput.Text = result;
             return result;
         }
         result=  await   _blHostService.RunBlHostAsync(Blhost, "-t 5242000 -u 0x15A2,0x0073 -j -- fill-memory 538976260 4 0 word");
         if (result.Contains("Error")) { TbxBuildOutput.Text = result;
             return result;
         }
            TbxBuildOutput.Text += "\n  5. FlexSPI Configuration & Eras";
            result=  await   _blHostService.RunBlHostAsync(Blhost, "-t 50000 -u 0x15A2,0x0073 -j -- configure-memory 9 538976256");
            if (result.Contains("Error")) { TbxBuildOutput.Text = result;
                return result;
            }
            result=  await   _blHostService.RunBlHostAsync(Blhost, "-u 0x15A2,0x0073 -t 2048000 -- flash-erase-all 9");
            if (result.Contains("Error")) { TbxBuildOutput.Text = result;
                return result;
            }
            TbxBuildOutput.Text +=  "\n  6. Program Firmware Image";
            // PrintBanner("Programming Firmware Image.");
           result = await   _blHostService.RunBlHostAsync(Blhost, $"-u 0x15A2,0x0073 -t 2048000 -- write-memory 0x{FirmwareImageBaseAddr:X} \"{FirmwareImageFile}\"");
           if (result.Contains("Error")) { TbxBuildOutput.Text = result;
               return result;
           }
            TbxBuildOutput.Text +=  "\n  7. Configure eFuses this blows apparently"; 
            // foreach (var (addr, data) in EfuseList)
            {
                //  Console.WriteLine($"Programming eFuse: 0x{addr:X2} = 0x{data:X8}");
                //   Execute(BlHostPath, $"-t 50000 -u 0x15A2,0x0073 -- efuse-program-once 0x{addr:X} {data:X8}");
            }
            TbxBuildOutput.Text += "\n  8. Final Reset";
            result= await   _blHostService.RunBlHostAsync(Blhost, "-t 50000 -u 0x15A2,0x0073 -- reset");
            if (result.Contains("Error")) { TbxBuildOutput.Text = result;
                return result;
            }
        }
        catch (ProtocolException ex)
        {
            TbxBuildOutput.Text += $"Run Exception error:{ex.ToString()}";
        } catch (ArgumentException e)
        {
            Console.WriteLine($"Processing failed: {e.Message}");
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine("Processing is cancelled.");
        }

        return ("Build 1 finished");
    }
}