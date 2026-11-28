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

    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }


    #region Login
    [HttpPost]
    public async Task<IActionResult> Login(string username, string password, CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient();
        var apiUrl = $"{_apiSettings.BaseUrl.TrimEnd('/')}/account/login";

        try
        {
            using var loginResponse = await client.PostAsJsonAsync(
                apiUrl,
                new { username, password },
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
