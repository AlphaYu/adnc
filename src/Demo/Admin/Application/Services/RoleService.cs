using Adnc.Demo.Admin.Application.Contracts.Dtos.Role;

namespace Adnc.Demo.Admin.Application.Services;

/// <inheritdoc cref="IRoleService"/>
public class RoleService(IEfRepository<Role> roleRepo, IEfRepository<RoleUserRelation> roleUserRelationRepo, IEfRepository<RoleMenuRelation> roleMenuRelationRepo, CacheService cacheService)
    : AbstractAppService, IRoleService
{
    /// <inheritdoc />
    public async Task<ServiceResult<IdDto>> CreateAsync(RoleCreationDto input)
    {
        input.TrimStringFields();
        var existsCode = await roleRepo.AnyAsync(x => x.Code == input.Code);
        if (existsCode)
        {
            return Problem(HttpStatusCode.BadRequest, "This role code already exists");
        }

        var existsName = await roleRepo.AnyAsync(x => x.Name == input.Name);
        if (existsName)
        {
            return Problem(HttpStatusCode.BadRequest, "This role name already exists");
        }

        var role = Mapper.Map<Role>(input, IdGenerater.GetNextId());
        await roleRepo.InsertAsync(role);

        return new IdDto(role.Id);
    }

    /// <inheritdoc />
    public async Task<ServiceResult> UpdateAsync(long id, RoleUpdationDto input)
    {
        input.TrimStringFields();

        var role = await roleRepo.FetchAsync(x => x.Id == id, noTracking: false);
        if (role is null)
        {
            return Problem(HttpStatusCode.BadRequest, "This role ID does not exist");
        }

        var existsCode = await roleRepo.AnyAsync(x => x.Code == input.Code && x.Id != id);
        if (existsCode)
        {
            return Problem(HttpStatusCode.BadRequest, "This role code already exists");
        }

        var existsName = await roleRepo.AnyAsync(x => x.Code == input.Code && x.Id != id);
        if (existsName)
        {
            return Problem(HttpStatusCode.BadRequest, "This role name already exists");
        }

        Mapper.Map(input, role);
        await roleRepo.UpdateAsync(role);
        return ServiceResult();
    }

    /// <inheritdoc />
    public async Task<ServiceResult> DeleteAsync(long[] ids)
    {
        if (ids.Contains(1600000000010))
        {
            return Problem(HttpStatusCode.Forbidden, "Deleting the initial role is forbidden");
        }

        await roleRepo.ExecuteDeleteAsync(x => ids.Contains(x.Id));
        await roleUserRelationRepo.ExecuteDeleteAsync(x => ids.Contains(x.RoleId));
        await cacheService.SetAllRoleMenuCodesToCacheAsync();

        return ServiceResult();
    }

    /// <inheritdoc />
    public async Task<RoleDto?> GetAsync(long id)
    {
        var role = await roleRepo.FetchAsync(x => x.Id == id);
        return role is null ? null : Mapper.Map<RoleDto>(role);
    }

    /// <inheritdoc />
    public async Task<PageModelDto<RoleDto>> GetPagedAsync(SearchPagedDto input)
    {
        input.TrimStringFields();
        var whereExpression = ExpressionCreator
                                              .New<Role>()
                                              .AndIf(input.Keywords.IsNotNullOrWhiteSpace(), x => EF.Functions.Like(x.Name, $"{input.Keywords}%"));

        var total = await roleRepo.CountAsync(whereExpression);
        if (total == 0)
        {
            return new PageModelDto<RoleDto>(input);
        }

        var entities = await roleRepo
                            .GetQueryable()
                            .Where(whereExpression)
                            .OrderByDescending(x => x.Id)
                            .Skip(input.SkipRows())
                            .Take(input.PageSize)
                            .ToListAsync();
        var dtos = Mapper.Map<List<RoleDto>>(entities);

        return new PageModelDto<RoleDto>(input, dtos, total);
    }

    /// <inheritdoc />
    public async Task<ServiceResult> SetPermissonsAsync(RoleSetPermissonsDto input)
    {
        if (input.RoleId == 1600000000010)
        {
            return Problem(HttpStatusCode.Forbidden, "Setting permissions for the initial role is forbidden");
        }

        await roleMenuRelationRepo.ExecuteDeleteAsync(x => x.RoleId == input.RoleId);

        if (input.Permissions.IsNotNullOrEmpty())
        {
            var relations = input.Permissions.Select(x => new RoleMenuRelation { Id = IdGenerater.GetNextId(), RoleId = input.RoleId, MenuId = x });
            await roleMenuRelationRepo.InsertRangeAsync(relations);
        }
        await cacheService.SetAllRoleMenuCodesToCacheAsync();

        return ServiceResult();
    }

    /// <inheritdoc />
    public async Task<long[]> GetMenuIdsAsync(long id)
    {
        var menuIds = await roleMenuRelationRepo.GetQueryable().Where(x => x.RoleId == id).Select(x => x.MenuId).ToArrayAsync();
        return menuIds ?? [];
    }

    /// <inheritdoc />
    public async Task<List<OptionTreeDto>> GetOptionsAsync(bool? status = null)
    {
        var whereExpr = ExpressionCreator
                                      .New<Role>()
                                      .AndIf(status is not null, x => x.Status);
        var options = await roleRepo.GetQueryable().Where(whereExpr).Select(x => new OptionTreeDto { Label = x.Name, Value = x.Id }).ToListAsync();

        return options ?? [];
    }
}
