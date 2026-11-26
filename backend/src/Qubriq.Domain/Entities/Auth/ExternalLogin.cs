using Qubriq.Domain.Common;

namespace Qubriq.Domain.Entities.Auth;

public class ExternalLogin : BaseEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public string Provider { get; set; } = string.Empty;
    public string ProviderSubjectId { get; set; } = string.Empty;
}
