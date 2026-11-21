using System.Collections.Concurrent;

namespace Enyim.Iris.Server.Targets;

/// <summary>Thread-safe in-memory <see cref="ICdpTargetRegistry"/>.</summary>
public sealed class CdpTargetRegistry(string? browserId = null) : ICdpTargetRegistry
{
	private readonly ConcurrentDictionary<string, CdpTarget> targets = new(StringComparer.Ordinal);

	// Deterministic id by default so DevTools / browser clients can reconnect across app restarts.
	public string BrowserId { get; } = String.IsNullOrEmpty(browserId) ? "browser" : browserId;

	public IReadOnlyCollection<CdpTarget> GetTargets() => targets.Values.ToArray();

	public bool TryGet(string id, out CdpTarget target) => targets.TryGetValue(id, out target!);

	public CdpTarget Add(CdpTarget target)
	{
		targets[target.Id] = target;
		return target;
	}

	public bool Remove(string id) => targets.TryRemove(id, out _);

	public CdpTarget CreatePage(string url) =>
		Add(new CdpTarget
		{
			Id = Guid.NewGuid().ToString("N").ToUpperInvariant(),
			Type = "page",
			Title = String.IsNullOrEmpty(url) ? "New Tab" : url,
			Url = String.IsNullOrEmpty(url) ? "about:blank" : url,
		});
}
