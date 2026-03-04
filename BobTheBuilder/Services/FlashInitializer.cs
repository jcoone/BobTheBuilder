using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace BobTheBuilder.Services;

class FlashInitializer
{
    // Configuration Constants
    private static readonly string ScriptPath = AppDomain.CurrentDomain.BaseDirectory;
    private static readonly string FirmwareImageFile = Path.Combine(ScriptPath, "onyScanBase_B0103R_03032025.tlimg");
    private const long FirmwareImageBaseAddr = 0x60000000;

    // Tools Paths
    private static readonly string SdpHostPath = Path.Combine(ScriptPath, "sdphost.exe");
    private static readonly string BlHostPath = Path.Combine(ScriptPath, "blhost.exe");
    private static readonly string FlashloaderBinFile = Path.Combine(ScriptPath, "ivt_flashloader.bin");

    // eFuse Configuration: (Addr, Data)
    private static readonly List<(int Addr, uint Data)> EfuseList = new()
    {
        (0x06, 0x10) // BT_FUSE_SEL = 1
    };

    static void Flash(string[] args)
    {
        try
        {
            InitFlash();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\n[CRITICAL ERROR] {ex.Message}");
        }

        Console.WriteLine("\nSequence Complete. Press E to exit.");
        while (Console.ReadKey().Key != ConsoleKey.E) { }
    }

    private static void InitFlash()
    {
        // 1. Validation Checks
        ValidateFile(SdpHostPath, "SDPHost Tool");
        ValidateFile(BlHostPath, "BLHost Tool");
        ValidateFile(FlashloaderBinFile, "Flashloader Binary");
        ValidateFile(FirmwareImageFile, "Firmware Image");

        // 2. Load and Run Flashloader Stub via SDP
        PrintBanner("Load and run FlashLoader firmware stub.");
        
        Execute(SdpHostPath, $"-u 0x1fc9,0x0145 -- write-file 0x20205800 \"{FlashloaderBinFile}\"");
        Execute(SdpHostPath, "-u 0x1fc9,0x0145 -- jump-address 0x20205800");

        // 3. Wait for Flashloader (HID Detection)
        PrintBanner("Wait until FlashLoader firmware stub is running.");
        WaitForFlashloader();

        // 4. Configure RAM Struct (serial_nor_config_option_t)
        PrintBanner("Write configuration struct to RAM.");
        Execute(BlHostPath, "-t 5242000 -u 0x15A2,0x0073 -j -- fill-memory 538976256 4 3221226503 word");
        Execute(BlHostPath, "-t 5242000 -u 0x15A2,0x0073 -j -- fill-memory 538976260 4 0 word");

        // 5. FlexSPI Configuration & Erase
        PrintBanner("Configure FlexSPI and Erase Flash.");
        Execute(BlHostPath, "-t 50000 -u 0x15A2,0x0073 -j -- configure-memory 9 538976256");
        Execute(BlHostPath, "-u 0x15A2,0x0073 -t 2048000 -- flash-erase-all 9");

        // 6. Program Firmware Image
        PrintBanner("Programming Firmware Image.");
        Execute(BlHostPath, $"-u 0x15A2,0x0073 -t 2048000 -- write-memory 0x{FirmwareImageBaseAddr:X} \"{FirmwareImageFile}\"");

        // 7. Configure eFuses
        PrintBanner("Configure eFuses.");
        foreach (var (addr, data) in EfuseList)
        {
            Console.WriteLine($"Programming eFuse: 0x{addr:X2} = 0x{data:X8}");
            Execute(BlHostPath, $"-t 50000 -u 0x15A2,0x0073 -- efuse-program-once 0x{addr:X} {data:X8}");
        }

        // 8. Final Reset
        PrintBanner("Resetting Device.");
        Execute(BlHostPath, "-t 50000 -u 0x15A2,0x0073 -- reset");

        PrintBanner("DONE.");
    }

    private static void Execute(string fileName, string args, bool check = true)
    {
        Console.WriteLine($"Execute: {Path.GetFileName(fileName)} {args}");

        ProcessStartInfo startInfo = new()
        {
            FileName = fileName,
            Arguments = args,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        using Process process = Process.Start(startInfo) ?? throw new Exception("Failed to start process.");
        process.WaitForExit();

        if (check && process.ExitCode != 0)
        {
            string error = process.StandardError.ReadToEnd();
            throw new Exception($"Process failed with exit code {process.ExitCode}. {error}");
        }
    }

    private static void WaitForFlashloader()
    {
        DateTime startTime = DateTime.Now;
        int attempt = 1;

        while ((DateTime.Now - startTime).TotalSeconds < 30)
        {
            Console.WriteLine($"Check if firmware stub is running (try={attempt++})...");
            
            try 
            {
                // Logic: if 'get-property 1' succeeds, the stub is active
                Execute(BlHostPath, "-u 0x15A2,0x0073 -- get-property 1", true);
                Console.WriteLine("FlashLoader stub detected.");
                return;
            }
            catch 
            {
                Thread.Sleep(500);
            }
        }
        throw new TimeoutException("Timed out waiting for FlashLoader firmware stub.");
    }

    private static void ValidateFile(string path, string label)
    {
        if (!File.Exists(path)) throw new FileNotFoundException($"{label} not found at: {path}");
        if (new FileInfo(path).Length == 0) throw new Exception($"{label} is empty.");
    }

    private static void PrintBanner(string text, char c = '*')
    {
        string border = new string(c, text.Length + 4);
        Console.WriteLine($"\n{border}\n  {text}\n{border}\n");
    }
}