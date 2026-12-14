
namespace Adnc.Shared.WebApi.Authentication.Processors;

public class ValidationInfo
{
    public long Id { get; set; }
    public string? ValidationVersion { get; set; }
    public bool Status { get; set; }
    public long[] RoleIds { get; set; } = [];
}
