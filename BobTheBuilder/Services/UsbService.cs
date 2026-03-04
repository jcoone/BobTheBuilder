using System;
using System.Threading.Tasks;

namespace BobTheBuilder.Services;

public class UsbService : IUsbService
{
    private readonly Random _random = new Random();

    public async Task<bool> IsDeviceConnectedAsync()
    {
        // Simulate a check for a USB device
        // In a real scenario, you might check for a specific VID/PID using a library like LibUsbDotNet or System.IO.Ports
        await Task.Delay(500); // Simulate some I/O delay
        
        // For demonstration, randomly return true or false
        // You can change this logic to always return true for testing
        return _random.Next(0, 2) == 1; 
    }
}