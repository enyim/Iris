using Enyim.Iris.Server.Targets;

namespace Enyim.Iris.Server.Hosting;

/// <summary>
/// Embedded debug server lifecycle and service access. Obtain via <see cref="DebugServer.Create"/>.
/// </summary>
public interface IDebugServer : IAsyncDisposable
{
	/// <summary>The actual loopback port Kestrel bound to (resolved after <see cref="StartAsync"/>).</summary>
	int Port { get; }

	/// <summary>The HTTP base URL for the CDP discovery endpoint (<c>/json/list</c>).</summary>
	Uri InspectUrl { get; }

	/// <summary>Direct <c>devtools://</c> URL for attaching Chrome/Edge DevTools to a page target without <c>chrome://inspect</c>.</summary>
	string GetDevToolsUrl(string targetId = "main");

	/// <summary>DI service container for the embedded server. Use to resolve registered services.</summary>
	IServiceProvider Services { get; }

	/// <summary>Live target registry. Add or remove targets at any time after <see cref="DebugServer.Create"/>.</summary>
	ICdpTargetRegistry Targets { get; }

	Task StartAsync(CancellationToken ct = default);
	Task StopAsync(CancellationToken ct = default);
}
