namespace CodePulse.API.Services
{
    public interface INotificationService
    {
        Task SendWelcomeEmailAsync(string email, string name);
        Task SendWelcomeSmsAsync(string phoneNumber, string name);
        Task SendPostApprovedEmailAsync(string email, string postTitle, string postUrl);
        Task SendPostRejectedEmailAsync(string email, string postTitle, string rejectionReason);
    }
}
