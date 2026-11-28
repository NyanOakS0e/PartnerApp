using DMS.Models;

namespace DMS.Features.Partners;

public interface IPartnerService
{
    Task<Partner?> CreateAsync(CreatePartnerRequest request, CancellationToken cancellationToken);
    Task<Partner?> GetByMsisdnAsync(int msisdn, CancellationToken cancellationToken);
}
