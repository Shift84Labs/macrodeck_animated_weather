using AnimatedWeather.Art;
using AnimatedWeather.Weather;
using MacroDeck.Sdk.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AnimatedWeather;

internal static class ServiceRegistration
{
	internal static IServiceCollection AddAnimatedWeather(this IServiceCollection services)
	{
		services.AddTransient<UserAgentHandler>();
		services.AddHttpClient(OpenMeteoClient.HttpClientName, client => client.Timeout = TimeSpan.FromSeconds(15))
			.AddHttpMessageHandler<UserAgentHandler>();
		services.TryAddSingleton(TimeProvider.System);
		services.AddSingleton<OpenMeteoClient>();
		services.AddSingleton<WeatherService>();
		services.AddSingleton<ArtLibrary>();
		return services;
	}
}

/// <summary>Sends Macro Deck's User-Agent, read per request as the SDK docs recommend.</summary>
internal sealed class UserAgentHandler(IHostHttp http) : DelegatingHandler
{
	protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
	{
		request.Headers.TryAddWithoutValidation("User-Agent", http.UserAgent);
		return base.SendAsync(request, cancellationToken);
	}
}
