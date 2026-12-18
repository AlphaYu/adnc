namespace Adnc.Shared.WebApi.Authorization.Handlers;

public class PermissionInfo
{
    public long RoleId { get; set; }
    public string[] Perms { get; set; } = [];
}

public sealed class PermissionCacheHandler(ICacheProvider cacheProvider) : AbstractPermissionHandler
{
    protected override async Task<bool> CheckUserPermissions(long userId, IEnumerable<string> requestPermissions, string userBelongsRoleIds)
    {
        var requestedPermissionArray = requestPermissions?.ToArray();
        if (requestedPermissionArray is null || requestedPermissionArray.Length == 0)
        {
            return await Task.FromResult(true);
        }

        var permStr = string.Join("", requestedPermissionArray);
        if (permStr.IsNullOrWhiteSpace())
        {
            return await Task.FromResult(true);
        }

        if (userBelongsRoleIds.IsNullOrWhiteSpace())
        {
            return await Task.FromResult(false);
        }

        var roleIds = userBelongsRoleIds.Split(",", StringSplitOptions.RemoveEmptyEntries)
            .Select(x => long.Parse(x.Trim()))
            .ToHashSet();

        var cache = await cacheProvider.GetAsync<List<PermissionInfo>>(GeneralConsts.RoleMenuCodesCacheKey);

        if (cache == null || cache.Value is null)
        {
            return await Task.FromResult(false);
        }

        var upperCodes = cache.Value
            .Where(x => roleIds.Contains(x.RoleId))
            .SelectMany(x => x.Perms)
            .Select(x => x.ToUpper())
            .ToHashSet();
        if (upperCodes.Count == 0)
        {
            return await Task.FromResult(false);
        }

        var requestedPermissionSet = requestedPermissionArray
            .Select(x => x.ToUpper())
            .ToHashSet();

        return await Task.FromResult(upperCodes.Overlaps(requestedPermissionSet));
    }
}
