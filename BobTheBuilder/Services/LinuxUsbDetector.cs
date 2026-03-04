using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace BobTheBuilder.Services;

public class LinuxUsbDetector : IUsbDetector
{
    private CancellationTokenSource? _cts;
    private HashSet<string>? _connectedDevices = new HashSet<string>();

    public event Action<string>? UsbDeviceConnected;
    public event Action<string>? UsbDeviceDisconnected;

    public void Start()
    {
        if (!OperatingSystem.IsLinux())
        {
            Console.WriteLine("LinuxUsbDetector is only supported on Linux.");
            return;
        }

        _cts = new CancellationTokenSource();
        Task.Run(() => MonitorUsbDevices(_cts.Token));
    }

    public void Stop()
    {
        _cts?.Cancel();
    }

    private async Task MonitorUsbDevices(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                var currentDevices = GetUsbDevices();

                if (_connectedDevices != null)
                {
                    // Check for new devices
                    foreach (var device in currentDevices)
                    {
                        if (!_connectedDevices.Contains(device))
                        {
                            _connectedDevices.Add(device);
                            UsbDeviceConnected?.Invoke(device);
                        }
                    }

                    // Check for removed devices
                    var removedDevices = _connectedDevices.Except(currentDevices).ToList();
                    foreach (var device in removedDevices)
                    {
                        _connectedDevices.Remove(device);
                        UsbDeviceDisconnected?.Invoke(device);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error monitoring USB devices: {ex.Message}");
            }

            await Task.Delay(1000, token); // Poll every second
        }
    }

    private HashSet<string> GetUsbDevices()
    {
        var devices = new HashSet<string>();
        try
        {
            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "lsusb",
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };

            process.Start();
            while (!process.StandardOutput.EndOfStream)
            {
                string? line = process.StandardOutput.ReadLine();
                if (!string.IsNullOrWhiteSpace(line))
                {
                    devices.Add(line);
                }
            }
            process.WaitForExit();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error running lsusb: {ex.Message}");
        }
        return devices;
    }

    public string CheckConnectedDevices()
    {
        if (_connectedDevices == null || _connectedDevices.Count == 0)
        {
            return "No devices connected.";
        }
        return string.Join(Environment.NewLine, _connectedDevices);
    }
}