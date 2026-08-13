# Lead Finder

A Windows desktop app for finding small and medium business leads (restaurants, coffee
shops, law firms, dental clinics, and more) near a location, with results in a sortable
table, one-click export to a formatted Excel workbook, and optional saving to a local
SQL Server database.

## Project structure

```
LeadFinder.sln
sql/
  CreateDatabase.sql       Optional standalone script to create the database + Leads table
src/
  LeadFinder.Core/          Class library — no UI code
    Models/                 Lead, Industry, SearchCriteria
    Services/                Geocoding, Places search (multi-industry), email discovery,
                              Excel export, settings, SQL Server lead repository
    Configuration/           AppSettings (incl. SQL Server connection details)
    Exceptions/              LeadFinderException (user-facing error messages)
  LeadFinder.App/           WinForms UI
    Forms/                   MainForm (search + results), SettingsForm (API key + database)
    Controls/                IndustryMultiSelectBox (checkbox dropdown for industries)
    Theming/                 Central color palette, fonts, and control styling
```

`LeadFinder.App` references `LeadFinder.Core`; all business logic and API calls live in
Core so it stays independent of the UI.

## Requirements

- Visual Studio 2022 (17.8+) with the **.NET desktop development** workload, or the
  [.NET 8 SDK](https://dotnet.microsoft.com/download) for the command line.
- A Google Cloud project with:
  - **Places API (New)** enabled
  - **Geocoding API** enabled
  - Billing enabled (Google provides a monthly free credit that comfortably covers
    casual use)
  - An API key (Google Cloud Console → APIs & Services → Credentials)
- Optional: a local SQL Server instance (Express, Developer, or full edition) if you
  want to use the **Save to DB** feature. Not required for searching or Excel export.

## Opening in Visual Studio

Double-click `LeadFinder.sln`, or open it from Visual Studio's File → Open → Project/Solution.
Set `LeadFinder.App` as the startup project (it already is) and press F5 to run.

## Running from the command line

```bash
dotnet build LeadFinder.sln
dotnet run --project src/LeadFinder.App
```

## First run

1. Launch the app and click **Settings** in the top-right corner.
2. On the **Google API** tab, paste your Google API key and click **Save**. It's
   encrypted with Windows DPAPI and stored under `%AppData%\LeadFinder\` — never in
   plain text.
3. Enter a location (city, address, or zip) and a radius.
4. Open the **Industry** dropdown and check one or more industries — searching multiple
   industries at once combines the results and removes duplicates automatically. Check
   *Custom keyword...* to also search for something not in the preset list.
5. Pick a **Max results** cap (20, 40, 60, 80, 100, 150, or 200).
6. Optionally check **Look up email addresses** — this scrapes each business's public
   website for a contact email and takes longer.
7. Click **Search**. Results appear in the table; click a website or email cell to open
   it directly.
8. Click **Export to Excel** to save a formatted `.xlsx` workbook with a title banner,
   styled headers, banded rows, and clickable website/email links.

## Saving results to SQL Server

The **Save to DB** button (next to Export to Excel) inserts the current search results
into a local SQL Server database, skipping any business that has no email address and
any email address that's already in the table — so you can search the same area
repeatedly without ever creating duplicate rows.

1. (Optional) Run `sql/CreateDatabase.sql` once against your SQL Server instance using
   SQL Server Management Studio, Azure Data Studio, or `sqlcmd`. This creates the
   `LeadFinderDb` database and `dbo.Leads` table. You can skip this — the app creates
   the table itself automatically the first time you click **Save to DB**.
2. In the app, click **Settings** and open the **Database** tab.
3. Enter your **Server** (e.g. `localhost`, `.\SQLEXPRESS`, or `(local)`) and
   **Database** name (`LeadFinderDb` by default).
4. Leave **Use Windows Authentication** checked if your SQL Server login matches your
   Windows account (the common case for a local instance). Otherwise uncheck it and
   enter a SQL Server **Username** and **Password** — the password is encrypted with
   Windows DPAPI, same as the Google API key.
5. Click **Test Connection** to confirm it can reach the server, then **Save**.
6. After running a search, click **Save to DB**. You'll see a summary of how many leads
   were inserted, how many were skipped as duplicate emails, and how many had no email
   and were skipped.

### Leads table columns

`Id`, `CreatedDate` (set automatically), `BusinessName`, `Category`, `Address`, `Phone`,
`Website`, `Email` (unique), `GooglePlaceId`, `Rating`, `ReviewCount`, `BusinessStatus`.
