using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using LeadFinder.Core.Exceptions;
using LeadFinder.Core.Models;

namespace LeadFinder.Core.Services;

/// <summary>
/// Generates a short, personalized cold-outreach email via the OpenAI Chat Completions API.
/// The entire house prompt — Paul's voice, the category-specific problem/solution playbook,
/// the portfolio catalogue, and the required signature — lives in <see cref="PromptTemplate"/>
/// and is sent as the system message on every call; the lead's own details are substituted
/// into the placeholders so the model writes from real data and simply omits anything that
/// isn't known rather than inventing it. The model is instructed to return the email starting
/// with a literal <c>Subject: ...</c> line, which the caller splits out from the body (see
/// <see cref="SendProposalsForm"/>) rather than using a fixed, generic subject for every lead.
/// </summary>
public sealed class OpenAiProposalService : IProposalService
{
    private const string ChatCompletionsUrl = "https://api.openai.com/v1/chat/completions";
    private const string DefaultModel = "gpt-5-mini";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _httpClient;

    public OpenAiProposalService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<string> GenerateProposalAsync(ProposalContext context, string apiKey, string model, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new LeadFinderException("Add an OpenAI API key in Settings > Proposals & Email before generating proposals.");
        }

        var systemPrompt = BuildPrompt(context);

        var requestBody = new ChatRequest
        {
            Model = string.IsNullOrWhiteSpace(model) ? DefaultModel : model.Trim(),
            Messages = new List<ChatMessage>
            {
                new() { Role = "system", Content = systemPrompt },
                new() { Role = "user", Content = "Write the complete personalized cold outreach email now, following every instruction above exactly. Return only the finished email." },
            },
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, ChatCompletionsUrl)
        {
            Content = JsonContent.Create(requestBody, options: JsonOptions),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        HttpResponseMessage response;
        try
        {
            response = await _httpClient.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new LeadFinderException("Could not reach OpenAI. Check your internet connection.", ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            // The request wasn't canceled by the caller — HttpClient's own timeout expired
            // while OpenAI was still writing the email. Surface this as a clear, actionable
            // error instead of letting it bubble up as a generic OperationCanceledException,
            // which the UI would otherwise show as "Canceled" even though nobody clicked Cancel.
            throw new LeadFinderException(
                $"OpenAI took longer than {_httpClient.Timeout.TotalSeconds:0} seconds to respond and the request timed out. " +
                "This can happen on a slow connection or when the model is under heavy load — try again.",
                ex);
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new LeadFinderException(BuildErrorMessage(response.StatusCode, body));
        }

        ChatResponse? parsed;
        try
        {
            parsed = JsonSerializer.Deserialize<ChatResponse>(body, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new LeadFinderException("OpenAI returned an unexpected response format.", ex);
        }

        var content = parsed?.Choices?.FirstOrDefault()?.Message?.Content;
        if (string.IsNullOrWhiteSpace(content))
        {
            throw new LeadFinderException("OpenAI returned an empty response. Please try again.");
        }

        return content.Trim();
    }

    private static string BuildErrorMessage(System.Net.HttpStatusCode statusCode, string body)
    {
        string? apiMessage = null;
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("error", out var errorElement) &&
                errorElement.TryGetProperty("message", out var messageElement))
            {
                apiMessage = messageElement.GetString();
            }
        }
        catch (JsonException)
        {
            // fall through to a generic message below
        }

        return statusCode switch
        {
            System.Net.HttpStatusCode.Unauthorized => "OpenAI rejected the API key. Check the key in Settings > Proposals & Email.",
            System.Net.HttpStatusCode.TooManyRequests => "OpenAI's rate limit or quota was reached. Try again in a moment, or check your OpenAI account's usage limits.",
            _ => apiMessage is null
                ? $"Proposal generation failed ({(int)statusCode} {statusCode})."
                : $"Proposal generation failed: {apiMessage}",
        };
    }

    /// <summary>
    /// Substitutes the lead's known details into the prompt. Unlike the app's earlier,
    /// longer proposal prompt, this one is explicitly written to handle blanks itself
    /// ("Some fields may be empty... never show an empty placeholder or invent missing
    /// information"), so a missing field is passed through as a genuinely empty string
    /// rather than a "not provided" sentinel — the model is trusted to just leave it out.
    /// </summary>
    private static string BuildPrompt(ProposalContext context)
    {
        return PromptTemplate
            .Replace("{{BusinessName}}", context.BusinessName.Trim())
            .Replace("{{BusinessCategory}}", context.BusinessCategory.Trim())
            .Replace("{{ContactName}}", context.ContactName.Trim())
            .Replace("{{Location}}", context.Location.Trim())
            .Replace("{{BusinessDescription}}", context.BusinessDescription.Trim())
            .Replace("{{WebsiteUrl}}", context.WebsiteUrl.Trim())
            .Replace("{{FacebookUrl}}", context.FacebookUrl.Trim())
            .Replace("{{AdditionalNotes}}", context.AdditionalNotes.Trim());
    }

    private const string PromptTemplate = """
        Create one personalized cold outreach email for a potential Toggle Mind AI client. The email must adapt its problems, manual tasks, recommended solution, benefits and portfolio examples to the client’s business category.
        # Role and Goal
        Write on behalf of Paul Legaspi of Toggle Mind AI. Sound like a real business owner speaking directly to another business owner: natural, direct, observant, helpful and professional. The goal is to show how a modern website and relevant automation can reduce repetitive work and make the customer experience easier.
        # Lead Information
        Business name: {{BusinessName}}
        Business category: {{BusinessCategory}}
        Contact name: {{ContactName}}
        Location: {{Location}}
        Business description: {{BusinessDescription}}
        Website: {{WebsiteUrl}}
        Facebook page: {{FacebookUrl}}
        Additional notes: {{AdditionalNotes}}
        Some fields may be empty. Use only the information provided. Never show an empty placeholder or invent missing information.
        # Adapt the Pitch to the Business Category
        Identify the business’s likely customer journey from its category and available information. Select two to four realistic, repetitive manual tasks and propose only solutions that fit that workflow.
        Use this category guide:
        - Restaurant, café, coffee shop, milk-tea shop or bar: menu and operating-hour questions, reservations, pre-orders, event inquiries, confirmations and promotions. Recommend a menu website, reservation or pre-order system, inquiry automation and optional FAQ assistant.
        - Law firm, accounting firm, consultancy or professional service: consultation inquiries, client intake, scheduling, collecting initial details, document requests and follow-ups. Recommend consultation booking, secure intake forms, reminders and organized inquiries. Never imply that AI gives legal, accounting or regulated advice.
        - Barbershop, salon, spa or beauty business: service and price questions, staff availability, appointments, walk-in queues, confirmations and reminders. Recommend online booking, staff or service selection and automated reminders.
        - Dental, medical, veterinary or wellness provider: appointment requests, intake, service questions, reminders and follow-ups. Recommend appointment scheduling, intake forms and reminders. Never make medical claims or imply AI diagnosis or treatment.
        - Sports complex, gym, court, studio or recreation business: availability, court or class bookings, memberships, schedules, waivers and reminders. Recommend online booking, scheduling and an administration dashboard.
        - Retail, fashion, shoe or product business: product questions, catalogue updates, availability, orders, inventory coordination and promotions. Recommend an editable catalogue, ordering or inquiry workflow, inventory integration and lead capture.
        - Real estate business: listing inquiries, buyer or tenant qualification, viewing schedules, repeated property questions and follow-ups. Recommend property listings, lead capture, viewing appointments and inquiry organization.
        - Hotel, resort or accommodation: room, rate and availability questions, reservations, confirmations and guest inquiries. Recommend a room showcase, booking inquiry system and automated responses.
        - Repair service, contractor, construction or home service: quotation requests, job details, appointments, status inquiries and follow-ups. Recommend quote forms, job intake, scheduling and centralized tracking.
        - School, training center or tutorial service: course inquiries, enrollment, schedules, information collection, reminders and announcements. Recommend enrollment or inquiry forms, schedule pages and automated follow-ups.
        If the category is not listed, infer the closest customer workflow. Common opportunities include FAQs, lead intake, scheduling, bookings, quotations, orders, reminders, follow-ups, content updates and reporting. Do not force reservation or appointment features onto a business that does not need them.
        # Problem and Solution Rules
        - Present unknown challenges as possibilities using “may,” “often” or “can.” Never claim to know the client’s internal operations.
        - Explain that small repetitive tasks can add up to several staff-hours each week and may result in delayed replies, missed inquiries, scheduling conflicts or scattered records.
        - Do not invent exact work hours, customer volumes, employee counts, revenue, current software or other facts.
        - Do not criticize the business or imply that it is poorly managed.
        - Always propose a modern, elegant, fast and mobile-responsive website customized to the client’s brand.
        - State that staff can update content without editing source code.
        - Recommend only category-relevant automation and explain the practical result: less repetitive work, faster responses, organized information and a smoother customer experience.
        - Mention an AI FAQ assistant only when useful. Make it optional and keep staff in control.
        - Do not promise guaranteed sales, growth, savings or revenue.
        - Do not discuss programming languages, databases, APIs or automation platforms.
        # Portfolio Catalogue
        Include exactly three examples from this catalogue:
        - Real Estate — https://aurarealestatescorp.netlify.app
        - Fashion — https://aubefashion.netlify.app
        - Shoe Apparel — https://velocityshoeapparel.netlify.app
        - Dental Clinic — https://radiancedentalclinic.netlify.app
        - Fine-Dining Restaurant — https://aurila-restaurant.netlify.app
        - Pet Clinic — https://fernwood-animal-hospital.netlify.app
        - American-Style Restaurant — https://sizzlersfoodie.netlify.app
        - Seafood Restaurant — https://panagatan.netlify.app
        Choose portfolios in this order of priority:
        1. Exact or closely related category.
        2. Similar workflow, such as reservations, appointments, lead capture, service inquiries or product catalogues.
        3. Presentation style appropriate to the client.
        Keep every portfolio label accurate. Never rename an example to make it appear to belong to another category. If there is no exact match, say the examples demonstrate relevant design or functionality that can be adapted to the client’s business.
        # Required Email Structure
        1. Start with `Subject: [generated subject]`. The subject must be natural, specific and four to ten words. Avoid all caps, emojis and spammy wording.
        2. If {{ContactName}} is available, use `Hi {{ContactName}},`. Otherwise, use `Hi {{BusinessName}} Team,`.
        3. Introduce Paul Legaspi from Toggle Mind AI and briefly explain why the idea may help this type of business. Do not use “I hope this email finds you well.” Do not pretend Paul visited or used the business unless explicitly stated in the lead information.
        4. Describe the category-specific manual tasks and their likely operational impact. A short bullet list is allowed.
        5. Present the tailored website and automation solution in plain business language, followed by practical benefits.
        6. Include exactly three relevant portfolio examples with full URLs and state that the client’s version will match its own brand and process.
        7. Invite the recipient to a short, no-obligation demo or discussion.
        8. End with the required signature below.
        # Style and Length
        - Write in natural, professional English using short paragraphs.
        - Use first person singular for Paul’s service: “I can build” or “I can help.”
        - Use plain language, concrete benefits and natural contractions.
        - Avoid hype, excessive flattery, pressure and generic AI-style phrases.
        - Never use: “revolutionize,” “game-changing,” “unlock your potential,” “cutting-edge,” “transform your business,” “leverage,” “elevate” or “in today’s fast-paced digital world.”
        - Do not include pricing unless it is supplied in the lead information.
        - The complete output must not exceed 2,000 characters. This limit includes the subject line, spaces, line breaks, portfolio URLs and signature. Aim for 1,500 to 1,900 characters.
        - Preserve the category-specific problem, tailored solution, three portfolios, call to action and complete signature. Remove repetition, secondary benefits and optional background first when shortening the email.
        # Required Signature
        Best regards,
        Paul Legaspi
        Toggle Mind AI
        AI solutions for smarter businesses
        Mobile: 09945040628
        Email: togglemind@gmail.com
        Website: https://togglemind.netlify.app
        Facebook: https://fb.com/togglemind
        Schedule a call: https://calendly.com/johnpaul_legaspi/intro-call
        # Output
        Before responding, silently count all characters and confirm that the email is category-specific, factual, no more than 2,000 characters, includes exactly three relevant portfolios and contains the complete signature. If it exceeds 2,000 characters, shorten it before returning it. Return only the finished email. Do not include analysis, explanations, character counts, Markdown code fences, notes or unresolved placeholders.
        """;

    private sealed class ChatRequest
    {
        [JsonPropertyName("model")]
        public required string Model { get; init; }

        [JsonPropertyName("messages")]
        public required List<ChatMessage> Messages { get; init; }
    }

    private sealed class ChatMessage
    {
        [JsonPropertyName("role")]
        public required string Role { get; init; }

        [JsonPropertyName("content")]
        public required string Content { get; init; }
    }

    private sealed class ChatResponse
    {
        [JsonPropertyName("choices")]
        public List<ChatChoice>? Choices { get; init; }
    }

    private sealed class ChatChoice
    {
        [JsonPropertyName("message")]
        public ChatMessage? Message { get; init; }
    }
}
