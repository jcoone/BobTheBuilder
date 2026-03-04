using System;
using System.Management;

namespace BobTheBuilder.Services;

public class UsbDetector : IUsbDetector
{
    public event Action<string>? UsbDeviceConnected;
    public event Action<string>? UsbDeviceDisconnected;

    public void Start()
    {
        throw new NotImplementedException();
    }

    public void Stop()
    {
        throw new NotImplementedException();
    }

    public string CheckConnectedDevices()
    {
        // Query for all USB Hubs/Devices
        var searcher = new ManagementObjectSearcher(@"Select * From Win32_PnPEntity Where DeviceID Like 'USB%'");

        foreach (var device in searcher.Get())
        {
            var name = device["Name"]?.ToString() ?? "Unknown Device";
            return name;
        }

        return "No USB Devices Found";
    }
}