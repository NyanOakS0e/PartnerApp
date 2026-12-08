using Eagle.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System.Diagnostics;
using System.Net.Http.Json;

namespace Eagle.Web.Controllers;

public class HomeController : Controller
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ApiSettings _apiSettings;

    public HomeController(IHttpClientFactory httpClientFactory, IOptions<ApiSettings> apiSettings)
    {
        _httpClientFactory = httpClientFactory;
        _apiSettings = apiSettings.Value;
    }

    #region Index
    public IActionResult Index()
    {
        return View();
    }
    #endregion

    #region TestMessageProducer
    [HttpPost]
    public async Task<IActionResult> TestMessageProducer(CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient();
        var apiUrl = $"{_apiSettings.BaseUrl.TrimEnd('/')}/order/test-publish-sync";

        try
        {
            using var publishResponse = await client.PostAsync(apiUrl, content: null, cancellationToken);
            if (!publishResponse.IsSuccessStatusCode)
            {
                return StatusCode(StatusCodes.Status502BadGateway, new
                {
                    success = false,
                    message = "The message could not be published. Check the Eagle.Api and RabbitMQ logs."
                });
            }

            var responseBody = await publishResponse.Content.ReadAsStringAsync(cancellationToken);
            return Content(responseBody, "application/json");
        }
        catch (HttpRequestException)
        {
            return StatusCode(StatusCodes.Status502BadGateway, new
            {
                success = false,
                message = "The message producer service is unavailable."
            });
        }
    }
    #endregion

    #region Login
    [HttpPost]
    public async Task<IActionResult> Login(string phoneNumber, string mpin, CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient();
        var apiUrl = $"{_apiSettings.BaseUrl.TrimEnd('/')}/account/login-sync";

        try
        {
            using var loginResponse = await client.PostAsJsonAsync(
                apiUrl,
                new { phoneNumber, mpin },
                cancellationToken);

            if (!loginResponse.IsSuccessStatusCode)
            {
                return StatusCode((int)loginResponse.StatusCode, new { success = false, message = "Login failed." });
            }

            var result = await loginResponse.Content.ReadFromJsonAsync<LoginApiResponse>(cancellationToken);
            return Json(new { success = true, accessToken = result?.AccessToken });
        }
        catch (HttpRequestException) 
        {
            return StatusCode(StatusCodes.Status502BadGateway,
                new { success = false, message = "The authentication service is unavailable." });
        }
    }
    #endregion
}
