namespace Adnc.Demo.Cust.Api;

public sealed class MiddlewareRegistrar(WebApplication app) : AbstractMiddlewareRegistrar(app)
{
    public override void UseAdnc()
    {
        UseWebApiDefault();
    }
}

