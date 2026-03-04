using System;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Core;
using Avalonia.Data.Core.Plugins;
using System.Linq;
using Avalonia.Markup.Xaml;
using BobTheBuilder.ViewModels;
using BobTheBuilder.Views;
using Microsoft.Extensions.DependencyInjection;
using BobTheBuilder.Services;
using System.Runtime.InteropServices;

namespace BobTheBuilder;

public partial class App : Application
{
    public static IServiceProvider? Services { get; private set; }

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        // Configure services
        var services = new ServiceCollection();
        services.AddSingleton<IMockService, MockService>();
        services.AddSingleton<IBlHostService, BlHostService>();
        services.AddSingleton<IRpibootService, RpibootService>(); // Register RpibootService
        
        // Register the appropriate IUsbDetector based on the OS
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            services.AddSingleton<IUsbDetector, WindowsUsbDetector>();
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            services.AddSingleton<IUsbDetector, LinuxUsbDetector>();
        }
        else
        {
            // Optional: Register a dummy/mock detector for other platforms
            // services.AddSingleton<IUsbDetector, MockUsbDetector>();
        }

        services.AddSingleton<MainWindowViewModel>();
        services.AddTransient<MainWindow>(); // Register MainWindow
        Services = services.BuildServiceProvider();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            DisableAvaloniaDataAnnotationValidation();
            // Resolve MainWindow from the service provider
            var mainWindow = Services.GetRequiredService<MainWindow>();
            mainWindow.DataContext = Services.GetRequiredService<MainWindowViewModel>();
            desktop.MainWindow = mainWindow;
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void DisableAvaloniaDataAnnotationValidation()
    {
        var dataValidationPluginsToRemove =
            BindingPlugins.DataValidators.OfType<DataAnnotationsValidationPlugin>().ToArray();

        foreach (var plugin in dataValidationPluginsToRemove)
        {
            BindingPlugins.DataValidators.Remove(plugin);
        }
    }
}