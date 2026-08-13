using LeadFinder.App.Forms;
using LeadFinder.Core.Services;

namespace LeadFinder.App;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        using var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("LeadFinder-DesktopApp/1.0");

        ISettingsService settingsService = new SettingsService();
        IGeocodingService geocodingService = new GoogleGeocodingService(httpClient);
        IPlacesService placesService = new GooglePlacesService(httpClient);
        IEmailDiscoveryService emailDiscoveryService = new EmailDiscoveryService(httpClient);
        IExcelExportService excelExportService = new ExcelExportService();
        ILeadRepository leadRepository = new SqlServerLeadRepository();

        using var mainForm = new MainForm(geocodingService, placesService, emailDiscoveryService, excelExportService, settingsService, leadRepository);
        Application.Run(mainForm);
    }
}
