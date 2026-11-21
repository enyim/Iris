using System.Collections.Concurrent;

using ChromeProtocol.Core;

namespace Enyim.Iris.Server.Sessions;

/// <inheritdoc cref="ICdpSessionHub"/>
public sealed class CdpSessionHub : ICdpSessionHub
{
	private readonly ConcurrentDictionary<CdpSession, byte> sessions = new();

	public int SessionCount => sessions.Count;

	public event Action<int>? SessionCountChanged;

	public void Register(CdpSession session)
	{
		if (sessions.TryAdd(session, 0))
			SessionCountChanged?.Invoke(sessions.Count);
	}

	public void Unregister(CdpSession session)
	{
		if (sessions.TryRemove(session, out _))
			SessionCountChanged?.Invoke(sessions.Count);
	}

	public ValueTask BroadcastAsync(IEvent evt, CancellationToken cancellationToken = default)
	{
		foreach (var (session, _) in sessions)
		{
			session.TryEmit(evt);
		}

		return ValueTask.CompletedTask;
	}
}
