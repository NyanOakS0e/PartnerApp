using Erefill.Context;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erefill.Controllers;

[ApiController]
[Route("api/v1/partner-mpins")]
public sealed class PartnerMpinsController(AppDbContext dbContext) : ControllerBase
{
    #region Verify
    [HttpPost("verify-sync")]
    [ProducesResponseType<VerifyMpinResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VerifyMpinResponse>> Verify(
        [FromBody] VerifyMpinRequest request,
        CancellationToken cancellationToken)
    {
        var mpin = await dbContext.PartnerMpins
            .AsNoTracking()
            .Where(partner => partner.PartnerMsisdn == request.Msisdn
                && partner.IsActive == true
                && partner.DeletedDate == null)
            .OrderByDescending(partner => partner.UpdatedDate)
            .ThenByDescending(partner => partner.Id)
            .Select(partner => partner.Mpin)
            .FirstOrDefaultAsync(cancellationToken);

        if (mpin is null)
        {
            return NotFound();
        }

        return Ok(new VerifyMpinResponse(string.Equals(mpin, request.Mpin, StringComparison.Ordinal)));
    }
    #endregion

    public sealed record VerifyMpinRequest(int Msisdn, string Mpin);
    public sealed record VerifyMpinResponse(bool IsValid);
}
