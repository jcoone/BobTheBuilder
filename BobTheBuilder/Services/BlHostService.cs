using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace BobTheBuilder.Services;

public class BlHostService : IBlHostService
{
    // This is our execcutes to be done;
 
    public async Task<string> RunBlHostAsync(string fileName, string args, bool check = true)
    {
        // we need to pass this as a choice of two 
        
        
        
        string executablePath = GetBlHostPath(fileName);
        
        // Check if the executable exists
        if (!File.Exists(executablePath))
        {
            throw new FileNotFoundException($"Error: file {fileName} executable not found at {executablePath}");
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
        
        // taken from the py conversion 
        var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = executablePath, // Use the full path we found
                Arguments = args,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            }
        };

        try
        {
            process.Start();
            string output = await process.StandardOutput.ReadToEndAsync();
            string error = await process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();

            if (check && !string.IsNullOrEmpty(error))
            {
                throw new Exception($"Error: {error}\nOutput: {output}");
            }

            return output;
        }
        catch (Exception ex)
        {
            throw new Exception($"Error running {fileName}: {ex.Message}", ex);
        }
    }
    
    
    /// <summary>
    /// Gets the host of the file 
    /// </summary>
    /// <returns>String of file path</returns>
    private string GetBlHostPath(string fileName)
    {
        // Try AppContext.BaseDirectory first (standard .NET behavior)
        string baseDir = AppContext.BaseDirectory;
        string path = GetPathForOs(baseDir, fileName);
        if (File.Exists(path)) return path;

        // Fallback: Try relative to the executing assembly (useful for single-file or some dev scenarios)
        string assemblyLocation = System.Reflection.Assembly.GetExecutingAssembly().Location;
        if (!string.IsNullOrEmpty(assemblyLocation))
        {
            baseDir = Path.GetDirectoryName(assemblyLocation);
            path = GetPathForOs(baseDir, fileName);
            if (File.Exists(path)) return path;
        }

        // Fallback: Try current working directory
        baseDir = Directory.GetCurrentDirectory();
        path = GetPathForOs(baseDir, fileName);
        
        return path; // Return the last attempt even if it doesn't exist, so the error message shows where we looked
    }

    /// <summary>
    /// Get the base directory I need to add which program 
    /// </summary>
    /// <param name="baseDir"></param>
    /// <returns>Gets the full statement of the path</returns>
    /// <exception cref="PlatformNotSupportedException"></exception>
    private string GetPathForOs(string baseDir, string fileName)
    {
        string resourcesDir = Path.Combine(baseDir, "Resources");

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return Path.Combine(resourcesDir, "win-64", fileName + ".exe");
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            return Path.Combine(resourcesDir, "linux-64", fileName);
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
        {
            return Path.Combine(resourcesDir, "osx-64", fileName);
        }
        else
        {
            throw new PlatformNotSupportedException("Unsupported operating system.");
        }
    }
}