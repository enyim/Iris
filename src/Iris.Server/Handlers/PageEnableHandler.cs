using Enyim.Iris.Protocol;

using Enyim.Iris.Server.Dispatch;

namespace Enyim.Iris.Server.Handlers;

internal sealed class PageEnableHandler : ICdpCommandHandler<Page.EnableRequest, Page.EnableRequestResult>
{
	public ValueTask<Page.EnableRequestResult> HandleAsync(Page.EnableRequest parameters, CdpCommandContext context) =>
		new(new Page.EnableRequestResult());
}
