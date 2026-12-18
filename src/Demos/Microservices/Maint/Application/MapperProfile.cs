using Adnc.Demo.Maint.Application.Contracts.Dtos.Log;
using Mapster;

namespace Adnc.Demo.Maint.Application;

public class MaintProfile : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<OperationLog, OperationLogDto>();
        config.NewConfig<LoginLog, LoginLogDto>();
    }
}
