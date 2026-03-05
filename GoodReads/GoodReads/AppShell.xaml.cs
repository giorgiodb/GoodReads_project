namespace GoodReads;
using GoodReads.Views;

public partial class AppShell : Shell
{
	public AppShell()
	{
		InitializeComponent();

		Routing.RegisterRoute(nameof(RegisterPage), typeof(RegisterPage));
		Routing.RegisterRoute(nameof(LibraryPage), typeof(LibraryPage));
		Routing.RegisterRoute(nameof(ReviewsPage), typeof(ReviewsPage));
		Routing.RegisterRoute(nameof(PerfectBookPage), typeof(PerfectBookPage));
		Routing.RegisterRoute(nameof(StatsPage), typeof(StatsPage));
	}
}
