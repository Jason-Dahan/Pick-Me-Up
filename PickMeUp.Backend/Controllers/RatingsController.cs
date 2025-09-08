using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PickMeUp.Backend.Services.Interfaces;
using PickMeUp.Shared.DTO;

namespace PickMeUp.Backend.Controllers
{
    [ApiController]
    [Route("api/ratings")]
    public sealed class RatingsController : ControllerBase
    {
        private readonly IRatingsService _ratings;
        public RatingsController(IRatingsService ratings) => _ratings = ratings;


        //Rates the driver
        [Authorize]
        [HttpPost("driver")]
        public async Task<IActionResult> RateDriver([FromBody] RatingDto dto, CancellationToken ct)
        {
            if (dto is null)
                return BadRequest("Body required.");
            if (dto.Rating > 5)
                return BadRequest("Score must be 0–5.");

            var raterId = User.GetUserId(); // the hitchhiker/passenger who is rating
            if (raterId == dto.ReceiverId)
                return BadRequest("You cannot rate yourself.");

            await _ratings.RateDriver(dto.ReceiverId, dto.Rating, ct);
            return Ok();
        }

        //Rates all passengers in the list
        [Authorize]
        [HttpPost("batch")]
        public async Task<IActionResult> RatePassengers([FromBody] List<RatingDto> ratings, CancellationToken ct)
        {
            if (ratings == null || ratings.Count == 0)
                return BadRequest("No ratings provided.");
            await _ratings.BatchRatePassengersAsync(ratings, ct);
            return Ok();
        }


        //Returns a RatingSummary which includes the avgscore and amount of ratings
        [Authorize]
        [HttpGet("{userId:int}")]
        public Task<RatingSummaryDto> GetUserSummary(int userId, CancellationToken ct)
    => _ratings.GetSummaryAsync(userId, ct);
    }
}

