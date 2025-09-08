using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PickMeUp.Backend.Services.Interfaces;
using PickMeUp.Shared.DTO;

namespace PickMeUp.Backend.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public sealed class AuthController : ControllerBase
    {
        private readonly IAuthService _auth;
        private readonly IAccountService _account;

        public AuthController(IAuthService auth, IAccountService account)
        { _auth = auth; _account = account; }

        //Register's the user in the db
        [AllowAnonymous]
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterDto dto)
        {
            var (token, userId) = await _auth.RegisterAsync(dto); // return both to avoid re-query
            return Ok(new { token, userId });
        }

        //Logs the user in
        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            var result = await _auth.LoginAsync(dto);
            if (!result.Success) return Unauthorized(result.Message);
            return Ok(new { token = result.Token, userId = result.UserId });
        }

        //Returns the status of the user
        [Authorize]
        [HttpGet("status")]
        public Task<AccountStatusDto> GetMyStatus()
            => _account.GetStatusAsync(User.GetUserId(), applyDecay: false);

        //Decays the user's amount of strikes
        [Authorize]
        [HttpPost("status/decay-now")]
        public async Task<IActionResult> ApplyDecayNow()
        {
            await _account.RemoveStrikesAsync(User.GetUserId());
            return Ok();
        }
    }
}
