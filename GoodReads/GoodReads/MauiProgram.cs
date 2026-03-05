using Microsoft.Extensions.Logging;

namespace GoodReads;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
				fonts.AddFont("Poppins-Regular.ttf", "PoppinsRegular");
				fonts.AddFont("Poppins-Thin.ttf", "PoppinsThin");
				fonts.AddFont("Poppins-Bold.ttf", "PoppinsBold");
				fonts.AddFont("Font Awesome 7 Free-Solid-900.otf", "FontAwesome");
			});

        builder.Services.AddSingleton<Services.SessionService>();
        builder.Services.AddSingleton<Services.AuthService>();
		builder.Services.AddSingleton<Services.BookService>();
		builder.Services.AddSingleton<Services.ReviewService>();
		builder.Services.AddSingleton<Services.StatsService>();

		builder.Services.AddTransient<Views.RegisterPage>();
        builder.Services.AddTransient<Views.LoginPage>();
        builder.Services.AddTransient<Views.HomePage>();
		builder.Services.AddTransient<Views.LibraryPage>();
		builder.Services.AddTransient<Views.ReviewsPage>();
		builder.Services.AddTransient<Views.PerfectBookPage>();
		builder.Services.AddTransient<Views.StatsPage>();
		
		Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("NoBorder", (handler, view) =>
		{
			#if MACCATALYST || IOS
					handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;
					handler.PlatformView.BackgroundColor = UIKit.UIColor.Clear; 
			#endif
			#if ANDROID
					handler.PlatformView.BackgroundTintList = Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
			#endif
		});

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
