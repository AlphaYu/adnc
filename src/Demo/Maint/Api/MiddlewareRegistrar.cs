using Adnc.Shared.WebApi.Registrar;

namespace Adnc.Demo.Maint.Api;

public sealed class MiddlewareRegistrar(WebApplication app) : AbstractMiddlewareRegistrar(app)
{
    public override void UseAdnc()
    {
        UseWebApiDefault();
    }
}
