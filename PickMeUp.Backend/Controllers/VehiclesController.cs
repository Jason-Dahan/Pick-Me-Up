using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PickMeUp.Backend.Services.Interfaces;
using PickMeUp.Shared.DTO;

namespace PickMeUp.Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public sealed class VehiclesController : ControllerBase
    {
        private readonly IVehicleService _vehicles;

        public VehiclesController(IVehicleService vehicles)
        {
            _vehicles = vehicles;
        }

        //Get my vehicles
        [Authorize]
        [HttpGet("mine")]
        public Task<List<VehicleDto>> GetMine(CancellationToken ct) =>
            _vehicles.GetByUserAsync(User.GetUserId(), ct);

        //Adds vehicle to the user's list
        [Authorize]
        [HttpPost]
        public async Task<ActionResult<int>> Add([FromBody] VehicleDto dto, CancellationToken ct)
        {
            var id = await _vehicles.AddAsync(User.GetUserId(), dto, ct);
            return Ok(id);
        }

        //Removes vehicle from the list
        [Authorize]
        [HttpDelete("{vehicleId:int}")]
        public async Task<IActionResult> Remove(int vehicleId, CancellationToken ct)
        {
            await _vehicles.RemoveAsync(User.GetUserId(), vehicleId, ct);
            return NoContent();
        }
    }
}
