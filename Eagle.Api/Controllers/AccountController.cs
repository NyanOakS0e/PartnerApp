using System.Net;
using System.Net.Http.Json;
using Eagle.Api.Models;
using Eagle.Api.ServiceInterfaces;
using Microsoft.AspNetCore.Mvc;

namespace Eagle.Api.Controllers;

[Route("api/v1/[controller]")]
[ApiController]
public sealed class AccountController(
    IAuthService authService,
    IHttpClientFactory httpClientFactory) : ControllerBase
{
    #region Login
    [HttpPost("login-sync")]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {

        Console.WriteLine($"Login request received for phone number: {request.PhoneNumber} in eagle api");

        if (!int.TryParse(request.PhoneNumber, out var msisdn) || msisdn <= 0 ||
            string.IsNullOrWhiteSpace(request.Mpin))
        {
            return Unauthorized();
        }

        try
        {
            var dmsClient = httpClientFactory.CreateClient("DMS");
            using var partnerResponse = await dmsClient.GetAsync(
                $"partners/by-msisdn-sync/{msisdn}", cancellationToken);

            if (partnerResponse.StatusCode == HttpStatusCode.NotFound)
            {
                return Unauthorized();
            }

            if (!partnerResponse.IsSuccessStatusCode)
            {
                return StatusCode(StatusCodes.Status502BadGateway);
            }

            var erefillClient = httpClientFactory.CreateClient("Erefill");
            using var mpinResponse = await erefillClient.PostAsJsonAsync(
                "partner-mpins/verify-sync",
                new MpinVerificationRequest(msisdn, request.Mpin),
                cancellationToken);

            if (mpinResponse.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.NotFound)
            {
                return Unauthorized();
            }

            if (!mpinResponse.IsSuccessStatusCode)
            {
                return StatusCode(StatusCodes.Status502BadGateway);
            }

            var verification = await mpinResponse.Content.ReadFromJsonAsync<MpinVerificationResponse>(cancellationToken);
            if (verification?.IsValid != true)
            {
                return Unauthorized();
            }

            var accessToken = authService.CreateAccessToken(
                msisdn.ToString(), request.PhoneNumber, new[] { "Partner" });
            return Ok(new { AccessToken = accessToken });
        }
        catch (HttpRequestException)
        {
            return StatusCode(StatusCodes.Status502BadGateway);
        }
    }
    #endregion

    public sealed record MpinVerificationRequest(int Msisdn, string Mpin);
    public sealed record MpinVerificationResponse(bool IsValid);
}
