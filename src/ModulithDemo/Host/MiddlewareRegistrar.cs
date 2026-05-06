namespace Adnc.Modulith.Host;

public sealed class MiddlewareRegistrar(WebApplication app) : AbstractMiddlewareRegistrar(app)
{
    public override void UseAdnc()
        => UseWebApiDefault();
}
