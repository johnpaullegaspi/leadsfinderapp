namespace LeadFinder.Core.Models;

/// <summary>
/// A preset industry/business category used to build the Places search query.
/// </summary>
public sealed class Industry
{
    public string DisplayName { get; }
    public string SearchKeyword { get; }

    public Industry(string displayName, string searchKeyword)
    {
        DisplayName = displayName;
        SearchKeyword = searchKeyword;
    }

    public override string ToString() => DisplayName;

    /// <summary>Sentinel used to let the user type a custom keyword instead of picking a preset.</summary>
    public static readonly Industry Custom = new("Custom keyword...", string.Empty);

    public static readonly IReadOnlyList<Industry> Presets = new List<Industry>
    {
        new("Restaurant", "restaurants"),
        new("Coffee Shop", "coffee shops"),
        new("Bakery", "bakeries"),
        new("Bar / Pub", "bars"),
        new("Law Firm", "law firms"),
        new("Dental Clinic", "dental clinics"),
        new("Medical Clinic", "medical clinics"),
        new("Chiropractor", "chiropractors"),
        new("Veterinary Clinic", "veterinary clinics"),
        new("Optometrist", "optometrists"),
        new("Physical Therapy Clinic", "physical therapy clinics"),
        new("Gym / Fitness Center", "gyms"),
        new("Hair Salon / Barbershop", "hair salons"),
        new("Spa & Wellness Center", "spas"),
        new("Real Estate Agency", "real estate agencies"),
        new("Insurance Agency", "insurance agencies"),
        new("Accounting Firm", "accounting firms"),
        new("Marketing Agency", "marketing agencies"),
        new("IT Services Company", "IT services companies"),
        new("Auto Repair Shop", "auto repair shops"),
        new("Auto Dealership", "car dealerships"),
        new("Plumber", "plumbers"),
        new("Electrician", "electricians"),
        new("Landscaping Service", "landscaping services"),
        new("Cleaning Service", "cleaning services"),
        new("Photography Studio", "photography studios"),
        new("Print Shop", "print shops"),
        new("Florist", "florists"),
        new("Pet Grooming", "pet groomers"),
        new("Daycare / Childcare", "daycare centers"),
        new("Hotel / Motel", "hotels"),
        Custom,
    };
}
