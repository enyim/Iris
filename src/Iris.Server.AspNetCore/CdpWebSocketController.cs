using System.Net.WebSockets;

using Enyim.Iris.Server.Sessions;
using Enyim.Iris.Server.Targets;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Enyim.Iris.Server.AspNetCore;

[ApiController]
public sealed class CdpWebSocketController(ICdpTargetRegistry registry, CdpSessionFactory sessionFactory, Func<WebSocket, WebSocketCdpConnection> connectionFactory) : ControllerBase
{
	[HttpGet("/devtools/page/{id}")]
	public async Task PageWebSocket(string id)
	{
		if (!registry.TryGet(id, out _))
		{
			HttpContext.Response.StatusCode = StatusCodes.Status404NotFound;
			return;
		}

		await AcceptSessionAsync($"page:{id}");
	}

	[HttpGet("/devtools/browser/{id}")]
	public async Task BrowserWebSocket(string id)
	{
		if (!String.Equals(id, registry.BrowserId, StringComparison.Ordinal))
		{
			HttpContext.Response.StatusCode = StatusCodes.Status404NotFound;
			return;
		}

		await AcceptSessionAsync($"browser:{id}");
	}

	private async Task AcceptSessionAsync(string connectionId)
	{
		if (!HttpContext.WebSockets.IsWebSocketRequest)
		{
			HttpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
			return;
		}

		using var socket = await HttpContext.WebSockets.AcceptWebSocketAsync();

		var connection = connectionFactory(socket);

		await using var session = sessionFactory.Create(connection, connectionId);
		await session.RunAsync(HttpContext.RequestAborted);
	}
}
