using Enyim.Iris.Server.AspNetCore;
using Enyim.Iris.Server.Targets;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Enyim.Iris.Server.Hosting;

/// <summary>
/// Factory and implementation for an embedded debug server. The server owns an internal Kestrel
/// listener on a loopback port. Use <see cref="Create"/> to configure it, then call
/// <see cref="StartAsync"/> to begin listening.
/// </summary>
public sealed class DebugServer : IDebugServer
{
	private readonly WebApplication app;
	private readonly string pageWebSocketPath;
	private bool stopped;

	private DebugServer(WebApplication app, DebugServerOptions options)
	{
		this.app = app;
		pageWebSocketPath = options.PageWebSocketPath;
		Port = options.Port;
		InspectUrl = new Uri($"http://127.0.0.1:{Port}/json/list");
	}

	/// <inheritdoc/>
	public int Port { get; private set; }

	/// <inheritdoc/>
	public Uri InspectUrl { get; private set; }

	/// <inheritdoc/>
	public string GetDevToolsUrl(string targetId = "main") =>
		$"devtools://devtools/bundled/inspector.html?ws=127.0.0.1:{Port}{pageWebSocketPath}/{targetId}";

	/// <inheritdoc/>
	public IServiceProvider Services => app.Services;

	/// <inheritdoc/>
	public ICdpTargetRegistry Targets => app.Services.GetRequiredService<ICdpTargetRegistry>();

	/// <summary>Creates and configures an embedded debug server. Call <see cref="StartAsync"/> to begin listening.</summary>
	/// <param name="configure">Options for the server (port, target info, browser identity).</param>
	/// <param name="configureCdp">Optional callback to register CDP command handlers on the builder.</param>
	/// <param name="environment">Optional ASP.NET Core environment name.</param>
	/// <param name="configureEndpoints">Optional callback to map additional HTTP endpoints (e.g., a built-in web inspector UI).</param>
	public static IDebugServer Create(
		Action<DebugServerOptions> configure,
		Action<ICdpServerBuilder>? configureCdp = null,
		string? environment = null,
		Action<IEndpointRouteBuilder>? configureEndpoints = null)
	{
		var options = new DebugServerOptions();
		configure(options);

		var hostBuilder = WebApplication.CreateSlimBuilder(new WebApplicationOptions
		{
			EnvironmentName = environment ?? Environments.Production,
		});

		hostBuilder.Logging.ClearProviders().AddDebug();

		hostBuilder.WebHost.ConfigureKestrel(kestrel =>
		{
			if (options.Port == 0)
				kestrel.Listen(System.Net.IPAddress.Loopback, 0);
			else
				kestrel.ListenLocalhost(options.Port);
		});

		var cdpBuilder = hostBuilder.Services.AddCdpServer(o =>
		{
			o.BrowserName = options.BrowserName;
			o.ProtocolVersion = options.ProtocolVersion;
			o.UserAgent = options.UserAgent;
			o.V8Version = options.V8Version;
			o.WebKitVersion = options.WebKitVersion;
			o.PageWebSocketPath = options.PageWebSocketPath;
			o.BrowserWebSocketPath = options.BrowserWebSocketPath;
			o.DevToolsFrontendUrlFormat = options.DevToolsFrontendUrlFormat;
		});

		hostBuilder.Services.AddSingleton(new InspectionTargetOptions
		{
			Title = options.TargetTitle,
			Url = options.TargetUrl,
		});

		configureCdp?.Invoke(cdpBuilder);

		var app = hostBuilder.Build();

		var registry = app.Services.GetRequiredService<ICdpTargetRegistry>();
		foreach (var target in app.Services.GetServices<CdpTarget>())
			registry.Add(target);

		app.UseWebSockets();
		app.MapCdpServer();
		configureEndpoints?.Invoke(app);

		return new DebugServer(app, options);
	}

	/// <inheritdoc/>
	public async Task StartAsync(CancellationToken ct = default)
	{
		await app.StartAsync(ct).ConfigureAwait(false);

		var addresses = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()?.Addresses;
		if (addresses is not null)
		{
			foreach (var address in addresses)
			{
				if (Uri.TryCreate(address, UriKind.Absolute, out var uri) && uri.Port > 0)
				{
					Port = uri.Port;
					InspectUrl = new Uri($"http://127.0.0.1:{Port}/json/list");
					break;
				}
			}
		}
	}

	/// <inheritdoc/>
	public async Task StopAsync(CancellationToken ct = default)
	{
		if (stopped) return;
		stopped = true;
		await app.StopAsync(ct).ConfigureAwait(false);
	}

	/// <inheritdoc/>
	public async ValueTask DisposeAsync()
	{
		if (!stopped)
		{
			using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
			try { await StopAsync(cts.Token).ConfigureAwait(false); }
			catch { }
		}

		await app.DisposeAsync().ConfigureAwait(false);
	}
}
