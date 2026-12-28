using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;
using ApexPost.Branch.Views;
using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;

namespace ApexPost.Branch;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		HandlerCustomizations.Apply();
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.UseMauiCommunityToolkit()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

		RegisterServices(builder.Services);

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}

	private static void RegisterServices(IServiceCollection services)
	{
		services.AddSingleton<IPlatformInfo, PlatformInfo>();

		// The one line that picks the back end. Swap for AddSingleton<IShipmentDataService, InMemoryShipmentDataService>()
		// to run on sample data: no page or ViewModel changes.
		services.AddSingleton<IShipmentDataService>(provider => new ApiShipmentDataService(provider.GetRequiredService<IPlatformInfo>().ApiBaseAddress));

		// Pages and ViewModels are transient: signing out discards them, and the next session starts clean.
		services.AddTransient<AppShell>();
		services.AddTransient<ShellViewModel>();
		services.AddTransient<SignInPage>();
		services.AddTransient<SignInViewModel>();
		services.AddTransient<DashboardPage>();
		services.AddTransient<DashboardViewModel>();
		services.AddTransient<ShipmentListPage>();
		services.AddTransient<ShipmentListViewModel>();
		services.AddTransient<ShipmentDetailsPage>();
		services.AddTransient<ShipmentDetailsViewModel>();
		services.AddTransient<ShipmentEditPage>();
		services.AddTransient<ShipmentEditViewModel>();
		services.AddTransient<SettingsPage>();
		services.AddTransient<SettingsViewModel>();
	}
}
