using DMS.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace DMS.Features.Partners;

[ApiController]
[Route("api/v1/partners")]
public sealed class PartnersController(IPartnerService partnerService) : ControllerBase
{

    #region Create
    [HttpPost("create-sync")]
    [ProducesResponseType(typeof(PartnerResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PartnerResponse>> Create(
        [FromBody] CreatePartnerRequest request,
        CancellationToken cancellationToken)
    {
        var partner = await partnerService.CreateAsync(request, cancellationToken);
        if (partner is null)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Partner already exists",
                detail: "An active partner is already registered with this MSISDN.");

        }

        var response = ToResponse(partner);


        return CreatedAtAction(nameof(GetByMsisdn), new { msisdn = partner.PartnerMsisdn }, response);
    }

    #endregion

    #region GetByMsisdn

    [HttpGet("by-msisdn-sync/{msisdn:int}")]
    [ProducesResponseType(typeof(PartnerResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PartnerResponse>> GetByMsisdn(
        int msisdn,
        CancellationToken cancellationToken)
    {

        Console.WriteLine("inside DMS Get By MSISDN");


        if (msisdn <= 0)
        {
            var modelState = new ModelStateDictionary();
            modelState.AddModelError(nameof(msisdn), "MSISDN must be a positive integer.");
            return ValidationProblem(modelState);
        }

        var partner = await partnerService.GetByMsisdnAsync(msisdn, cancellationToken);


        if (partner is null)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Partner not found",
                detail: "No active partner was found for this MSISDN.");
        }

        Console.WriteLine(partner.PartnerMsisdn);

        return Ok(ToResponse(partner));

        
    }
    #endregion

    private static PartnerResponse ToResponse(Partner partner) => new(
        partner.Id,
        partner.Guid,
        partner.PartnerType,
        partner.PartnerCode,
        partner.PartnerMsisdn,
        partner.CreatedDate,
        partner.CreatedBy,
        partner.IsActive);
}
