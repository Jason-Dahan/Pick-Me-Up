using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PickMeUp.Backend.Services.Interfaces;
using PickMeUp.Shared.DTO;

namespace PickMeUp.Backend.Controllers
{
    [ApiController]
    [Route("api/drives")]
    public sealed class DrivesController : ControllerBase
    {
        private readonly IDriveService _service;
        public DrivesController(IDriveService service) => _service = service;

        //Creates the drive
        [Authorize]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] DriveDto dto, CancellationToken ct)
        {
            dto.DriverId = User.GetUserId();
            var id = await _service.CreateAsync(dto, ct);
            return Ok(new { driveId = id });
        }

        //Searches the drives
        [HttpGet]
        public async Task<List<DriveDto>> Search(
    [FromQuery] double pickupLat,
    [FromQuery] double pickupLng,
    [FromQuery] DateTime desiredUtc,
    [FromQuery] int windowMinutes = 15,
    [FromQuery] int? minSeats = 1,
    CancellationToken ct = default)
        {

            return await _service.SearchAsync(
                pickupLat, pickupLng, desiredUtc, windowMinutes, minSeats, ct);
        }

        //Retrieves the passengers for rating
        [HttpGet("{driveId:int}/passengers-for-rating")]
        public Task<List<PassengerForRatingDto>> PassengersForRating(int driveId, CancellationToken ct)
            => _service.GetPassengersForRatingAsync(driveId, ct);

        //Gets a drive by its id
        [HttpGet("{id:int}")]
        public async Task<ActionResult<DriveDto>> GetById(int id, CancellationToken ct)
        {
            var dto = await _service.GetByIdAsync(id, ct);
            return dto is null ? NotFound() : Ok(dto);
        }

        //Deletes the drive
        [Authorize]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id, CancellationToken ct)
        {
            await _service.DeleteAsync(id, User.GetUserId(), ct);
            return NoContent();
        }
    }


}
