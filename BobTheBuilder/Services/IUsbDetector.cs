using System;

namespace BobTheBuilder.Services;

public interface IUsbDetector
{
    event Action<string>? UsbDeviceConnected;
    event Action<string>? UsbDeviceDisconnected;
    void Start();
    void Stop();
}