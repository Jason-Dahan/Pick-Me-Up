using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;              
using PickMeUp.Backend.Services.Interfaces;
using PickMeUp.Shared.DTO;

namespace PickMeUp.Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public sealed class ProfileController : ControllerBase
    {
        private readonly IProfileService _profiles;

        public ProfileController(IProfileService profiles) => _profiles = profiles;

        //Gets my profile
        [Authorize]
        [HttpGet("me")]
        public Task<ProfileDto> GetMe(CancellationToken ct) =>
            _profiles.GetByUserIdAsync(User.GetUserId(), ct);

        //Gets public profile-future use
        [HttpGet("getpublic/{userId:int}")]
        public Task<ProfileDto> GetPublic(int userId, CancellationToken ct) =>
            _profiles.GetPublicAsync(userId, ct);

        //Updates profile
        [Authorize]
        [HttpPut("updateme")]
        public async Task<IActionResult> UpdateMe([FromBody] UpdateProfileRequest req, CancellationToken ct)
        {
            await _profiles.UpdateProfileAsync(User.GetUserId(), req, ct);
            return NoContent();
        }
    }
}
