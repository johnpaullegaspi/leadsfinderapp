# Lead Finder

A Windows desktop app for finding small and medium business leads (restaurants, coffee
shops, law firms, dental clinics, and more) near a location, with results in a sortable
table, one-click export to a formatted Excel workbook, optional saving to a local SQL
Server database, and sending each business a personalized proposal email.

Every search automatically looks up each business's email address and keeps only the
businesses one was found for — the app is built around collecting leads you can follow
up with directly with a personalized proposal email, so a business with no
discoverable email isn't useful output and is left out of the results.

## Project structure

```
LeadFinder.sln
sql/
  CreateDatabase.sql       Optional standalone script to create the database + Leads table
src/
  LeadFinder.Core/          Class library — no UI code
    Models/                 Lead, Industry, SearchCriteria, ProposalContext,
                              ProposalBatchOptions, SmtpConfig
    Services/                Geocoding, Places search (multi-industry), email discovery,
                              Excel export, settings, SQL Server lead repository,
                              OpenAI proposal writer, SMTP email sender
    Configuration/           AppSettings (incl. SQL Server, OpenAI, and SMTP settings)
    Exceptions/              LeadFinderException (user-facing error messages)
  LeadFinder.App/           WinForms UI
    Forms/                   MainForm (search + results), SettingsForm (API key, database,
                              proposals & email), SendProposalsForm (proposal batch sender)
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
- Optional: an [OpenAI API key](https://platform.openai.com/api-keys) and an email
  account with SMTP access (e.g. a Gmail account with an
  [App Password](https://myaccount.google.com/apppasswords)) if you want to use the
  **Send Proposal** feature. Not required for searching, Excel export, or Save to DB.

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
5. Pick a **Max results** cap (20, 40, 60, 80, 100, 150, or 200) — this is the number of
   businesses fetched from Google before the email lookup step, so if you leave "Only
   include businesses with an email address" checked (see below), the final result count
   will usually be lower.
6. **Only include businesses with an email address** is checked by default — every
   search still looks up each business's public website for a contact email either way,
   but with this checked, any business no email was found for is dropped from the
   results (since Lead Finder is built around following up by email). Uncheck it to keep
   every business found, whether or not an email was discovered for it — useful if
   you'd rather see the full list and decide case by case. Your choice is remembered for
   next time.
7. Click **Search**. Results appear in the table and the status bar reports how many
   were found and (depending on the checkbox) how many were kept vs. excluded, or how
   many have an email vs. don't. Click a website or email cell in the table to open it
   directly.
8. Click **Export to Excel** to save a formatted `.xlsx` workbook with a title banner,
   styled headers, banded rows, and clickable website/email links.

## Saving results to SQL Server

The **Save to DB** button (next to Export to Excel) inserts the current search results
into a local SQL Server database, skipping any email address that's already in the
table — so you can search the same area repeatedly without ever creating duplicate
rows. (Every result already has an email address by the time you search, since
businesses without one are excluded automatically — see above — but the "no email"
check stays in place as a safety net.)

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

## Sending proposal emails

The **Send Proposal** button generates a short, personalized cold-outreach email for each
checked business — tailored to its category (restaurant, clinic, sports facility, retail
store, and so on), with problems, recommended solution, and portfolio examples all adapted
to that business. Each email is written fresh per business by OpenAI using a detailed
house prompt (Paul Legaspi's voice, a category-specific playbook, and the required
signature), then converted to a formatted HTML email and sent over SMTP.

### One-time setup

1. In the app, click **Settings** and open the **Proposals & Email** tab.
2. Under **AI Proposal Writer**, paste your OpenAI API key and set a **Model** (defaults
   to `gpt-5-mini`; use whichever chat-completions-capable model your OpenAI account has
   access to).
3. Under **Email (SMTP)**, enter your SMTP host and port (Gmail: `smtp.gmail.com`, port
   `587`, **Use SSL/TLS** checked), your email address as the **Username**, and a
   **Password** — for Gmail this must be an
   [App Password](https://myaccount.google.com/apppasswords), not your regular login
   password. Set a **From name** (defaults to "Paul Legaspi - Toggle Mind AI").
4. Click **Send Test Email** to confirm the SMTP settings work, then **Save**.

### Sending a batch

Nothing is ever emailed automatically — proposals are generated first, you review and
optionally edit each one, and only businesses you explicitly confirm ever get sent.

1. After a search, check the box in the leftmost column of the results table for each
   business you want to propose to (or use **Select All** / **Clear Selection** above
   the table).
2. Click **Send Proposal**.
3. Optionally fill in **Additional notes** — this applies to every business when
   generating. Leave it blank and the writer simply won't mention anything extra.
4. Click **Generate Proposals**. Each business is written one at a time — its status
   updates live to *Generating...* then *Generated* (or *Generation failed: ...* with
   the reason) — with a running count at the bottom. Nothing is sent during this step.
   You can cancel mid-generation; clicking **Generate Proposals** again later only
   fills in whatever hasn't succeeded yet, so it's safe to resume or retry failures.
5. Click any business's row in the table to open a preview dialog styled like an actual
   letter — a white page with wide margins, a bold subject line, and a proportional
   font, instead of a cramped monospace box. The subject and body are both fully
   editable right there; whatever's in the boxes when you close the dialog is what gets
   kept for that business.
6. When you're happy with a proposal, either:
   - Click **Send This Email** inside the preview dialog to send just that one business
     (you'll get a one-line confirmation prompt first), or
   - Close the dialog and click **Send All Remaining** on the main form to send
     everything that's been generated and not yet sent in one go (also with a
     confirmation prompt showing the count). Each one's status updates live to
     *Sending...* then *Sent* (or *Failed: ...*). You can cancel mid-send; anything not
     yet sent stays generated and ready to send later.

If you checked businesses with no discoverable email (possible when "Only include
businesses with an email address" is unchecked during search), **Send Proposal** warns
you and skips them, since there's nowhere to send those a proposal.
