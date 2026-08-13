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

        // A full multi-section proposal can take well over 20 seconds for OpenAI to write —
        // give it its own client with a much longer timeout so it isn't cut off mid-response
        // by the short timeout that's appropriate for the fast Google Places/Geocoding calls.
        using var openAiHttpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(180) };
        openAiHttpClient.DefaultRequestHeaders.UserAgent.ParseAdd("LeadFinder-DesktopApp/1.0");

        ISettingsService settingsService = new SettingsService();
        IGeocodingService geocodingService = new GoogleGeocodingService(httpClient);
        IPlacesService placesService = new GooglePlacesService(httpClient);
        IEmailDiscoveryService emailDiscoveryService = new EmailDiscoveryService(httpClient);
        IExcelExportService excelExportService = new ExcelExportService();
        ILeadRepository leadRepository = new SqlServerLeadRepository();
        IProposalService proposalService = new OpenAiProposalService(openAiHttpClient);
        IEmailSenderService emailSenderService = new MailKitEmailSenderService();

        using var mainForm = new MainForm(
            geocodingService,
            placesService,
            emailDiscoveryService,
            excelExportService,
            settingsService,
            leadRepository,
            proposalService,
            emailSenderService);
        Application.Run(mainForm);
    }
}
