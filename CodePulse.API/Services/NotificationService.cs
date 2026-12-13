using System.Text;
using Microsoft.Extensions.Logging;

namespace CodePulse.API.Services
{
    public class NotificationService : INotificationService
    {
        private readonly IConfiguration _configuration;
        private readonly IWebHostEnvironment _env;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<NotificationService> _logger;

        public NotificationService(
            IConfiguration configuration,
            IWebHostEnvironment env,
            IHttpClientFactory httpClientFactory,
            ILogger<NotificationService> logger)
        {
            _configuration = configuration;
            _env = env;
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        public async Task SendWelcomeEmailAsync(string email, string name)
        {
            _logger.LogInformation("Attempting to send welcome email to {Email} for {Name}...", email, name);

            var resendApiKey = _configuration["Resend:ApiKey"];
            var fromEmail = _configuration["Resend:FromEmail"] ?? "CodePulse <onboarding@resend.dev>";

            if (string.IsNullOrWhiteSpace(resendApiKey))
            {
                _logger.LogError("Resend API key is not configured. Set Resend:ApiKey in configuration.");
                throw new InvalidOperationException("Resend API key is not configured.");
            }

            var templatePath = Path.Combine(_env.ContentRootPath, "HTMLTemplate", "EmailTemplate.html");
            _logger.LogInformation("Loading email template from path: {TemplatePath}", templatePath);

            if (!File.Exists(templatePath))
            {
                _logger.LogError("Email template file does not exist at {TemplatePath}", templatePath);
                throw new FileNotFoundException("Email template file not found.", templatePath);
            }

            var htmlBody = await File.ReadAllTextAsync(templatePath);
            htmlBody = htmlBody.Replace("#Name#", name);

            try
            {
                _logger.LogInformation("Sending welcome email via Resend API to {Email}...", email);

                using var client = _httpClientFactory.CreateClient("Resend");
                client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", $"Bearer {resendApiKey}");

                var payload = new
                {
                    from = fromEmail,
                    to = new[] { email },
                    subject = "Welcome to CodePulse! 🚀",
                    html = htmlBody
                };

                var json = System.Text.Json.JsonSerializer.Serialize(payload);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await client.PostAsync("https://api.resend.com/emails", content);
                var responseBody = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError("Resend API returned {StatusCode}: {ResponseBody}", response.StatusCode, responseBody);
                    throw new HttpRequestException($"Resend API error: {response.StatusCode} - {responseBody}");
                }

                _logger.LogInformation("Welcome email sent successfully to {Email} via Resend! Response: {ResponseBody}", email, responseBody);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send welcome email to {Email}", email);
                throw;
            }
        }

        public async Task SendWelcomeSmsAsync(string phoneNumber, string name)
        {
            if (string.IsNullOrWhiteSpace(phoneNumber))
                return;

            var templatePath = Path.Combine(_env.ContentRootPath, "SMSTemplate", "Welcome SMS.txt");
            var smsText = await File.ReadAllTextAsync(templatePath);
            smsText = smsText.Replace("#Name#", name);

            var apiKey = _configuration["Sms:Fast2SmsApiKey"];
            if (!string.IsNullOrWhiteSpace(apiKey))
            {
                await SendViaFast2SmsAsync(phoneNumber, smsText, apiKey);
                return;
            }

            // Fallback: try Twilio if configured
            var twilioAccountSid = _configuration["Twilio:AccountSid"];
            var twilioAuthToken = _configuration["Twilio:AuthToken"];
            var twilioFromNumber = _configuration["Twilio:FromNumber"];
            if (!string.IsNullOrWhiteSpace(twilioAccountSid) &&
                !string.IsNullOrWhiteSpace(twilioAuthToken) &&
                !string.IsNullOrWhiteSpace(twilioFromNumber))
            {
                await SendViaTwilioAsync(phoneNumber, smsText,
                    twilioAccountSid, twilioAuthToken, twilioFromNumber);
                return;
            }

            // Log a warning so the developer knows SMS is not configured
            Console.WriteLine($"[SMS] No SMS provider configured. Would send to {phoneNumber}: {smsText}");
        }

        private async Task SendViaFast2SmsAsync(string phoneNumber, string message, string apiKey)
        {
            using var client = _httpClientFactory.CreateClient("Fast2Sms");
            client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", apiKey);

            var payload = new
            {
                sender_id = "TXTIND",
                message = message,
                language = "english",
                route = "q",
                numbers = phoneNumber
            };

            var json = System.Text.Json.JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await client.PostAsync("https://www.fast2sms.com/dev/bulkV2", content);
            response.EnsureSuccessStatusCode();
        }

        private async Task SendViaTwilioAsync(string phoneNumber, string message,
            string accountSid, string authToken, string fromNumber)
        {
            // Twilio requires the Twilio NuGet package.
            // This method uses the REST API directly via HttpClient to avoid an extra dependency.
            using var client = _httpClientFactory.CreateClient("Twilio");
            var credentials = Convert.ToBase64String(
                Encoding.ASCII.GetBytes($"{accountSid}:{authToken}"));
            client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", $"Basic {credentials}");

            var formData = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string, string>("To", phoneNumber),
                new KeyValuePair<string, string>("From", fromNumber),
                new KeyValuePair<string, string>("Body", message)
            });

            var response = await client.PostAsync(
                $"https://api.twilio.com/2010-04-01/Accounts/{accountSid}/Messages.json",
                formData);
            response.EnsureSuccessStatusCode();
        }

        public async Task SendPostApprovedEmailAsync(string email, string postTitle, string postUrl)
        {
            _logger.LogInformation("Attempting to send post approved email to {Email} for post {PostTitle}...", email, postTitle);

            var resendApiKey = _configuration["Resend:ApiKey"];
            var fromEmail = _configuration["Resend:FromEmail"] ?? "CodePulse <onboarding@resend.dev>";

            if (string.IsNullOrWhiteSpace(resendApiKey))
            {
                _logger.LogError("Resend API key is not configured.");
                return;
            }

            var subject = $"Your post '{postTitle}' has been approved!";
            var htmlBody = $@"
                <h1>Post Approved ✅</h1>
                <p>Great news! Your blog post <strong>{postTitle}</strong> has been approved and published.</p>
                <p><a href='{postUrl}' style='background-color: #007bff; color: white; padding: 10px 20px; text-decoration: none; border-radius: 5px;'>View Post</a></p>
                <p>Thank you for contributing to CodePulse!</p>
                <p>Happy blogging,<br/>The CodePulse Team</p>
            ";

            try
            {
                var client = _httpClientFactory.CreateClient();
                client.DefaultRequestHeaders.Add("Authorization", $"Bearer {resendApiKey}");

                var payload = new
                {
                    from = fromEmail,
                    to = email,
                    subject = subject,
                    html = htmlBody
                };

                var json = System.Text.Json.JsonSerializer.Serialize(payload);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await client.PostAsync("https://api.resend.com/emails", content);
                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Post approved email sent successfully to {Email}", email);
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    _logger.LogError("Failed to send post approved email to {Email}: {StatusCode} {Error}", email, response.StatusCode, errorContent);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError("Exception occurred while sending post approved email: {Exception}", ex.Message);
            }
        }

        public async Task SendPostRejectedEmailAsync(string email, string postTitle, string rejectionReason)
        {
            _logger.LogInformation("Attempting to send post rejected email to {Email} for post {PostTitle}...", email, postTitle);

            var resendApiKey = _configuration["Resend:ApiKey"];
            var fromEmail = _configuration["Resend:FromEmail"] ?? "CodePulse <onboarding@resend.dev>";

            if (string.IsNullOrWhiteSpace(resendApiKey))
            {
                _logger.LogError("Resend API key is not configured.");
                return;
            }

            var subject = $"Your post '{postTitle}' needs revision";
            var htmlBody = $@"
                <h1>Post Rejected ⚠️</h1>
                <p>Unfortunately, your blog post <strong>{postTitle}</strong> was not approved for publishing.</p>
                <h3>Reason:</h3>
                <p>{rejectionReason}</p>
                <p>Please review the feedback and feel free to revise and resubmit your post. Our team is here to help!</p>
                <p>Questions? Contact our support team.</p>
                <p>Best regards,<br/>The CodePulse Team</p>
            ";

            try
            {
                var client = _httpClientFactory.CreateClient();
                client.DefaultRequestHeaders.Add("Authorization", $"Bearer {resendApiKey}");

                var payload = new
                {
                    from = fromEmail,
                    to = email,
                    subject = subject,
                    html = htmlBody
                };

                var json = System.Text.Json.JsonSerializer.Serialize(payload);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await client.PostAsync("https://api.resend.com/emails", content);
                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Post rejected email sent successfully to {Email}", email);
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    _logger.LogError("Failed to send post rejected email to {Email}: {StatusCode} {Error}", email, response.StatusCode, errorContent);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError("Exception occurred while sending post rejected email: {Exception}", ex.Message);
            }
        }
    }
}
