using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;
using ApexPost.Branch.Views;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Storage;
using Microsoft.Extensions.Logging;
using ZXing.Net.Maui.Controls;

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
			.UseBarcodeReader()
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

		services.AddSingleton<IPermissionService, PermissionService>();

		services.AddSingleton<ShipmentFinder>();
		services.AddSingleton<BagPacker>();
		services.AddSingleton<IntakeStore>();
		services.AddSingleton<PhotoService>();
		services.AddSingleton<LocationService>();
		services.AddSingleton<BranchCatalog>();
		services.AddSingleton<IFileSaver>(FileSaver.Default);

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
		services.AddTransient<LabelPage>();
		services.AddTransient<LabelViewModel>();
		services.AddTransient<ScannerPage>();
		services.AddTransient<ScannerViewModel>();
		services.AddTransient<IntakePage>();
		services.AddTransient<IntakeViewModel>();
		services.AddTransient<DispatchBagPage>();
		// The one exception: it holds the bag, which must outlive its page. Emptied at sign-out.
		services.AddSingleton<DispatchBagViewModel>();
		services.AddTransient<BagSummaryPage>();
		services.AddTransient<BagSummaryViewModel>();
		services.AddTransient<CsvImportPage>();
		services.AddTransient<CsvImportViewModel>();
		services.AddTransient<BranchFinderPage>();
		services.AddTransient<BranchFinderViewModel>();
		services.AddTransient<DayReportPage>();
		services.AddTransient<DayReportViewModel>();
		services.AddTransient<SettingsPage>();
		services.AddTransient<SettingsViewModel>();
	}
}
