using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace BobTheBuilder.Services;

public class RpibootService : IRpibootService
{
    public async Task<string> RunRpibootAsync(List<string> arguments)
    {
        string executablePath = GetRpibootPath();

        if (!File.Exists(executablePath))
        {
            return $"Error: rpiboot executable not found at {executablePath}";
        }

        // Ensure executable permission on Linux/macOS
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            try
            {
                File.SetUnixFileMode(executablePath, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute | UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Warning: Could not set execute permissions on {executablePath}: {ex.Message}");
            }
        }

        var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = executablePath,
                Arguments = string.Join(" ", arguments),
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            }
        };

        try
        {
            process.Start();
            string output = await process.StandardOutput.ReadToEndAsync();
            string error = await process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();

            if (!string.IsNullOrEmpty(error))
            {
                return $"Error: {error}\nOutput: {output}";
            }

            return output;
        }
        catch (Exception ex)
        {
            return $"Error running rpiboot: {ex.Message}";
        }
    }

    private string GetRpibootPath()
    {
        // Try AppContext.BaseDirectory first (standard .NET behavior)
        string baseDir = AppContext.BaseDirectory;
        string path = GetPathForOs(baseDir);
        if (File.Exists(path)) return path;

        // Fallback: Try relative to the executing assembly (useful for single-file or some dev scenarios)
        string assemblyLocation = System.Reflection.Assembly.GetExecutingAssembly().Location;
        if (!string.IsNullOrEmpty(assemblyLocation))
        {
            baseDir = Path.GetDirectoryName(assemblyLocation);
            path = GetPathForOs(baseDir);
            if (File.Exists(path)) return path;
        }

        // Fallback: Try current working directory
        baseDir = Directory.GetCurrentDirectory();
        path = GetPathForOs(baseDir);
        
        return path; // Return the last attempt even if it doesn't exist, so the error message shows where we looked
    }

    private string GetPathForOs(string baseDir)
    {
        string resourcesDir = Path.Combine(baseDir, "Resources");

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return Path.Combine(resourcesDir, "win-64", "rpiboot.exe");
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            return Path.Combine(resourcesDir, "linux-64", "rpiboot");
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
        {
            return Path.Combine(resourcesDir, "osx-64", "rpiboot");
        }
        else
        {
            throw new PlatformNotSupportedException("Unsupported operating system.");
        }
    }
}