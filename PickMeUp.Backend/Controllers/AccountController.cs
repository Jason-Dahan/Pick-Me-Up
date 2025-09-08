using Microsoft.AspNetCore.Mvc;
using PickMeUp.Backend.Services.Interfaces;
using PickMeUp.Shared.DTO;

namespace PickMeUp.Backend.Controllers
{
    [ApiController]
    [Route("api/account")]
    public class AccountController : ControllerBase
    {
        private readonly IAccountService _acct;
        public AccountController(IAccountService acct) => _acct = acct;

        [HttpGet("status/{userId}")]
        public async Task<ActionResult<AccountStatusDto>> GetStatus(int userId)
            => Ok(await _acct.GetStatusAsync(userId));
    }
}
