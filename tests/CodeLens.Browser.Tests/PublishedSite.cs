using System.Diagnostics;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging;
using Microsoft.Playwright;

namespace CodeLens.Browser.Tests;

/// <summary>
/// Publishes the web application, serves the published files on this computer only, and starts
/// the installed Microsoft Edge without a window. Shared by all browser tests.
/// </summary>
public sealed class PublishedSite : IAsyncLifetime
{
    private readonly DirectoryInfo? _folder =
        BrowserFactAttribute.Enabled ? Directory.CreateTempSubdirectory("codelens-site-") : null;

    private WebApplication? _server;
    private IPlaywright? _playwright;

    public IBrowser Browser { get; private set; } = default!;

    public string Address { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        if (_folder is null)
        {
            return;
        }

        await PublishAsync(_folder.FullName);
        _server = await ServeAsync(Path.Combine(_folder.FullName, "wwwroot"));
        Address = _server.Urls.Single();

        _playwright = await Playwright.CreateAsync();
        // The channel uses the Edge already installed; Playwright downloads no browser.
        Browser = await _playwright.Chromium.LaunchAsync(new() { Channel = "msedge" });
    }

    public async Task DisposeAsync()
    {
        if (Browser is not null)
        {
            await Browser.DisposeAsync();
        }

        _playwright?.Dispose();

        if (_server is not null)
        {
            await _server.DisposeAsync();
        }

        _folder?.Delete(recursive: true);
    }

    private static async Task PublishAsync(string output)
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "CodeLens.slnx")))
        {
            root = root.Parent;
        }

        var start = new ProcessStartInfo("dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        foreach (var argument in new[]
                 {
                     "publish", Path.Combine(root!.FullName, "src", "CodeLens.Web"), "-c", "Release", "-o", output
                 })
        {
            start.ArgumentList.Add(argument);
        }

        using var publish = Process.Start(start)!;
        var text = publish.StandardOutput.ReadToEndAsync();
        var errors = publish.StandardError.ReadToEndAsync();
        await publish.WaitForExitAsync();

        Assert.True(publish.ExitCode == 0, $"Publishing failed:\n{await text}\n{await errors}");
    }

    private static async Task<WebApplication> ServeAsync(string files)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0"); // Port 0: any free one.

        var app = builder.Build();
        var provider = new PhysicalFileProvider(files);
        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = provider,
            ContentTypeProvider = new FileExtensionContentTypeProvider(),
            ServeUnknownFileTypes = true,
            DefaultContentType = "application/octet-stream"
        });

        // As a real static host must: an address such as /guide is answered with the one page.
        app.MapFallback(context =>
        {
            context.Response.ContentType = "text/html; charset=utf-8";
            return context.Response.SendFileAsync(provider.GetFileInfo("index.html"));
        });

        await app.StartAsync();
        return app;
    }
}
