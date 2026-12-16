using Adnc.Demo.Admin.Application.Contracts.Dtos.Dict;
using Adnc.Demo.Admin.Application.Contracts.Dtos.Menu;
using Adnc.Demo.Admin.Application.Contracts.Dtos.Organization;
using Adnc.Demo.Admin.Application.Contracts.Dtos.Role;
using Adnc.Demo.Admin.Application.Contracts.Dtos.SysConfig;
using Adnc.Demo.Admin.Application.Contracts.Dtos.User;
using Mapster;

namespace Adnc.Demo.Admin.Application;

public sealed class MapperProfile : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<MenuCreationDto, Menu>()
            .Map(destination => destination.Params, source => SerializeParams(source.Params));
        config.NewConfig<MenuUpdationDto, Menu>()
            .Map(destination => destination.Params, source => SerializeParams(source.Params));
        config.NewConfig<Menu, MenuDto>()
            .Map(destination => destination.Params, source => DeserializeParams(source.Params));
        config.NewConfig<MenuDto, MenuTreeDto>();
        config.NewConfig<RoleCreationDto, Role>();
        config.NewConfig<RoleUpdationDto, Role>();
        config.NewConfig<Role, RoleDto>();
        config.NewConfig<RoleDto, Role>();
        config.NewConfig<RoleMenuRelation, RoleMenuRelationDto>();
        config.NewConfig<User, UserProfileDto>();
        config.NewConfig<UserCreationDto, User>();
        config.NewConfig<UserUpdationDto, User>();
        config.NewConfig<User, UserDto>();
        config.NewConfig<OrganizationCreationDto, Organization>();
        config.NewConfig<OrganizationUpdationDto, Organization>();
        config.NewConfig<Organization, OrganizationDto>();
        config.NewConfig<OrganizationDto, OrganizationTreeDto>();
        config.NewConfig<OrganizationTreeDto, OptionTreeDto>()
            .Map(destination => destination.Label, source => source.Name)
            .Map(destination => destination.Value, source => source.Id);
        config.NewConfig<DictCreationDto, Dict>();
        config.NewConfig<DictUpdationDto, Dict>();
        config.NewConfig<Dict, DictDto>();
        config.NewConfig<DictDataCreationDto, DictData>();
        config.NewConfig<DictDataUpdationDto, DictData>();
        config.NewConfig<DictData, DictDataDto>();
        config.NewConfig<SysConfigCreationDto, SysConfig>();
        config.NewConfig<SysConfigUpdationDto, SysConfig>();
        config.NewConfig<SysConfig, SysConfigDto>();
        config.NewConfig<SysConfigSimpleDto, SysConfigSimpleReply>();
        config.NewConfig<DictOptionDto, DictOptionReply>();
    }

    private static string SerializeParams(List<KeyValuePair<string, string>> parameters)
    {
        return parameters.Select(x => $"{x.Key}={x.Value}").ToString("&");
    }

    private static List<KeyValuePair<string, string>> DeserializeParams(string parameters)
    {
        if (parameters.IsNullOrEmpty())
        {
            return [];
        }

        var keyValues = new List<KeyValuePair<string, string>>();
        foreach (var item in parameters.Split("&"))
        {
            var array = item.Split("=");
            keyValues.Add(new KeyValuePair<string, string>(array[0], array[1]));
        }
        return keyValues;
    }
}
