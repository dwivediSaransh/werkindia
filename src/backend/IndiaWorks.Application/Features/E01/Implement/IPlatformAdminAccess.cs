namespace IndiaWorks.Application.Features.E01.Implement;
/// <summary>Trusted runtime policy. Tenant membership cannot provision platform administrators.</summary>
public interface IPlatformAdminAccess
{
    bool IsProvisioned(Guid userId);
    bool IsActive(Guid userId);
}
