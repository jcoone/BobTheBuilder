using System;
using System.Management;

namespace BobTheBuilder.Services;

public class WindowsUsbDetector : IUsbDetector
{
    private ManagementEventWatcher _insertWatcher;
    private ManagementEventWatcher _removeWatcher;

    public event Action<string>? UsbDeviceConnected;
    public event Action<string>? UsbDeviceDisconnected;

    public void Start()
    {
        if (!OperatingSystem.IsWindows())
        {
            Console.WriteLine("ManagementEventWatcher is only supported on Windows.");
            return;
        }

        // Watch for device insertion
        WqlEventQuery insertQuery = new WqlEventQuery("SELECT * FROM __InstanceCreationEvent WITHIN 2 WHERE TargetInstance ISA 'Win32_PnPEntity'");
        _insertWatcher = new ManagementEventWatcher(insertQuery);
        _insertWatcher.EventArrived += DeviceInsertedEvent;
        _insertWatcher.Start();

        // Watch for device removal
        WqlEventQuery removeQuery = new WqlEventQuery("SELECT * FROM __InstanceDeletionEvent WITHIN 2 WHERE TargetInstance ISA 'Win32_PnPEntity'");
        _removeWatcher = new ManagementEventWatcher(removeQuery);
        _removeWatcher.EventArrived += DeviceRemovedEvent;
        _removeWatcher.Start();
    }

    public void Stop()
    {
        if (_insertWatcher != null)
        {
            _insertWatcher.Stop();
            _insertWatcher.Dispose();
            _insertWatcher = null;
        }

        if (_removeWatcher != null)
        {
            _removeWatcher.Stop();
            _removeWatcher.Dispose();
            _removeWatcher = null;
        }
    }

    private void DeviceInsertedEvent(object sender, EventArrivedEventArgs e)
    {
        ManagementBaseObject instance = (ManagementBaseObject)e.NewEvent["TargetInstance"];
        string deviceId = (string)instance["DeviceID"];
        string description = (string)instance["Description"];

        if (deviceId != null && deviceId.Contains("USB"))
        {
            UsbDeviceConnected?.Invoke($"Connected: {description} ({deviceId})");
        }
    }

    private void DeviceRemovedEvent(object sender, EventArrivedEventArgs e)
    {
        ManagementBaseObject instance = (ManagementBaseObject)e.NewEvent["TargetInstance"];
        string deviceId = (string)instance["DeviceID"];
        string description = (string)instance["Description"];

        if (deviceId != null && deviceId.Contains("USB"))
        {
            UsbDeviceDisconnected?.Invoke($"Disconnected: {description} ({deviceId})");
        }
    }
}