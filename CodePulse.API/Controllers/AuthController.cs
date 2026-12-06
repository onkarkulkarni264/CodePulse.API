using CodePulse.API.Models;
using CodePulse.API.Models.DTO;
using CodePulse.API.Repositories.Interface;
using CodePulse.API.Services;
using Google.Apis.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CodePulse.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly ITokenRepository _tokenRepository;
        private readonly GoogleAuthSettings _googleAuthSettings;
        private readonly INotificationService _notificationService;
        private readonly IServiceScopeFactory _serviceScopeFactory;
        private readonly ILogger<AuthController> _logger;

        public AuthController(
            UserManager<IdentityUser> userManager,
            ITokenRepository tokenRepository,
            GoogleAuthSettings googleAuthSettings,
            INotificationService notificationService,
            IServiceScopeFactory serviceScopeFactory,
            ILogger<AuthController> logger)
        {
            _userManager = userManager;
            _tokenRepository = tokenRepository;
            _googleAuthSettings = googleAuthSettings;
            _notificationService = notificationService;
            _serviceScopeFactory = serviceScopeFactory;
            _logger = logger;
        }

        [HttpGet]
        [Route("google-client-id")]
        public IActionResult GetGoogleClientId()
        {
            if (string.IsNullOrWhiteSpace(_googleAuthSettings.ClientId))
            {
                return NotFound(new { message = "Google sign-in is not configured." });
            }

            return Ok(new { clientId = _googleAuthSettings.ClientId });
        }

        [HttpPost]
        [Route("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequestDTO request)
        {
            var user = new IdentityUser
            {
                UserName = request.Email,
                Email = request.Email
            };

            var identityResult = await _userManager.CreateAsync(user, request.Password);
            if (identityResult.Succeeded)
            {
                identityResult = await _userManager.AddToRoleAsync(user, "Reader");
                if (identityResult.Succeeded)
                {
                    // Fire-and-forget notifications — don't block registration response
                    var name = request.Name ?? request.Email;
                    _ = Task.Run(async () =>
                    {
                        using (var scope = _serviceScopeFactory.CreateScope())
                        {
                            var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();
                            var logger = scope.ServiceProvider.GetRequiredService<ILogger<AuthController>>();
                            logger.LogInformation("[Email] Background task started for welcome email to {Email}", request.Email);
                            try
                            {
                                await notificationService.SendWelcomeEmailAsync(request.Email, name);
                                logger.LogInformation("[Email] Welcome email background task completed successfully for {Email}", request.Email);
                            }
                            catch (Exception ex)
                            {
                                logger.LogError(ex, "[Email] Failed to send welcome email in background to {Email}", request.Email);
                            }
                        }
                    });

                    if (!string.IsNullOrWhiteSpace(request.PhoneNumber))
                    {
                        var phone = request.PhoneNumber;
                        _ = Task.Run(async () =>
                        {
                            using (var scope = _serviceScopeFactory.CreateScope())
                            {
                                var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();
                                var logger = scope.ServiceProvider.GetRequiredService<ILogger<AuthController>>();
                                logger.LogInformation("[SMS] Background task started for welcome SMS to {PhoneNumber}", phone);
                                try
                                {
                                    await notificationService.SendWelcomeSmsAsync(phone, name);
                                    logger.LogInformation("[SMS] Welcome SMS background task completed successfully for {PhoneNumber}", phone);
                                }
                                catch (Exception ex)
                                {
                                    logger.LogError(ex, "[SMS] Failed to send welcome SMS in background to {PhoneNumber}", phone);
                                }
                            }
                        });
                    }

                    return Ok();
                }

                foreach (var error in identityResult.Errors)
                {
                    ModelState.AddModelError(error.Code, error.Description);
                }
            }
            else
            {
                foreach (var error in identityResult.Errors)
                {
                    ModelState.AddModelError(error.Code, error.Description);
                }
            }

            return ValidationProblem(ModelState);
        }

        [HttpPost]
        [Route("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequestDTO request)
        {
            var identityUser = await _userManager.FindByEmailAsync(request.Email);
            if (identityUser is not null)
            {
                var checkPasswordResult = await _userManager.CheckPasswordAsync(identityUser, request.Password);
                if (checkPasswordResult)
                {
                    var roles = await _userManager.GetRolesAsync(identityUser);
                    var token = _tokenRepository.CreateToken(identityUser, roles.ToList());
                    var response = new LoginResponseDTO
                    {
                        Token = token,
                        Email = request.Email,
                        Roles = roles.ToList()
                    };
                    return Ok(response);
                }
            }

            ModelState.AddModelError("InvalidCredentials", "The Email or Password is incorrect.");
            return ValidationProblem(ModelState);
        }

        [HttpPost]
        [Route("google")]
        public async Task<IActionResult> GoogleLogin([FromBody] GoogleAuthRequestDTO request)
        {
            if (string.IsNullOrWhiteSpace(_googleAuthSettings.ClientId))
            {
                ModelState.AddModelError("GoogleNotConfigured", "Google sign-in is not configured.");
                return ValidationProblem(ModelState);
            }

            if (string.IsNullOrWhiteSpace(request.IdToken))
            {
                ModelState.AddModelError("InvalidToken", "Google token is required.");
                return ValidationProblem(ModelState);
            }

            GoogleJsonWebSignature.Payload payload;
            try
            {
                payload = await GoogleJsonWebSignature.ValidateAsync(
                    request.IdToken,
                    new GoogleJsonWebSignature.ValidationSettings
                    {
                        Audience = new[] { _googleAuthSettings.ClientId }
                    });
            }
            catch (InvalidJwtException)
            {
                ModelState.AddModelError("InvalidToken", "Invalid Google token.");
                return ValidationProblem(ModelState);
            }

            if (string.IsNullOrWhiteSpace(payload.Email))
            {
                ModelState.AddModelError("InvalidToken", "Google account email is unavailable.");
                return ValidationProblem(ModelState);
            }

            var isNewUser = false;
            var user = await _userManager.FindByEmailAsync(payload.Email);
            if (user is null)
            {
                isNewUser = true;
                user = new IdentityUser
                {
                    UserName = payload.Email,
                    Email = payload.Email,
                    EmailConfirmed = true
                };

                var createResult = await _userManager.CreateAsync(user);
                if (!createResult.Succeeded)
                {
                    foreach (var error in createResult.Errors)
                    {
                        ModelState.AddModelError(error.Code, error.Description);
                    }
                    return ValidationProblem(ModelState);
                }

                await _userManager.AddLoginAsync(user, new UserLoginInfo("Google", payload.Subject, "Google"));
                await _userManager.AddToRoleAsync(user, "Reader");
            }
            else
            {
                var logins = await _userManager.GetLoginsAsync(user);
                if (!logins.Any(login => login.LoginProvider == "Google" && login.ProviderKey == payload.Subject))
                {
                    await _userManager.AddLoginAsync(user, new UserLoginInfo("Google", payload.Subject, "Google"));
                }

                if (!await _userManager.IsInRoleAsync(user, "Reader"))
                {
                    await _userManager.AddToRoleAsync(user, "Reader");
                }
            }

            // Send welcome email for new Google sign-ups (Google provides name but not phone)
            if (isNewUser)
            {
                var name = payload.Name ?? payload.Email;
                _ = Task.Run(async () =>
                {
                    using (var scope = _serviceScopeFactory.CreateScope())
                    {
                        var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();
                        var logger = scope.ServiceProvider.GetRequiredService<ILogger<AuthController>>();
                        logger.LogInformation("[Email] Background task started for Google welcome email to {Email}", payload.Email);
                        try
                        {
                            await notificationService.SendWelcomeEmailAsync(payload.Email, name);
                            logger.LogInformation("[Email] Google welcome email background task completed successfully for {Email}", payload.Email);
                        }
                        catch (Exception ex)
                        {
                            logger.LogError(ex, "[Email] Failed to send Google welcome email in background to {Email}", payload.Email);
                        }
                    }
                });
            }

            var roles = await _userManager.GetRolesAsync(user);
            var token = _tokenRepository.CreateToken(user, roles.ToList());
            return Ok(new LoginResponseDTO
            {
                Token = token,
                Email = payload.Email,
                Roles = roles.ToList()
            });
        }
    }
}
