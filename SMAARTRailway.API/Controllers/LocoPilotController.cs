
namespace SMAARTRailway.API.Controllers
{
    using Microsoft.AspNetCore.Mvc;
    using SMAARTRailway.Model;
    using SMAARTRailway.DAL.Services;

    /// <summary>
    /// Controller handles API requests related to Loco Pilots.
    /// </summary>
    /// <remarks>
    /// Initializes a new instance of the <see cref="LocoPilotController"/> class.
    /// </remarks>
    /// <param name="logger">The logger instance used to log messages for this controller.</param>
    /// <param name="configuration">The configuration instance used to initialize dependencies.</param>
    [Route("api/[controller]")]
    [ApiController]
    public class LocoPilotController(ILogger<LocoPilotController> logger, IConfiguration configuration) : ControllerBase
    {
        private readonly ILogger<LocoPilotController> _logger = logger;
        private readonly SmartRailwayRepository _trainRepository = new SmartRailwayRepository(configuration);

        [HttpGet]
        public IActionResult Get()
        {
            return Ok(new { message = $"Smaart Railway API is up and running. Now in server - {DateTime.Now.ToShortDateString()} {DateTime.Now.ToLongTimeString()}!" });
        }

        [HttpGet("GetLocoPilots")]
        public async Task<IActionResult> GetLocoPilots([FromQuery] string designation)
        {
            List<LocoPilot> result = new();
            try
            {
                result = await _trainRepository.GetLocoPilots(designation);
            }
            catch (Exception ex)
            {
                _logger?.LogError("Error retrieving Loco Pilots from database. ERROR: " + ex.Message);
                return StatusCode(500, "Error retrieving Loco Pilots from database. ERROR: " + ex.Message);
            }
            return Ok(result);
        }

        [HttpPost("SaveLocoPilot")]
        public async Task<IActionResult> SaveLocoPilot([FromBody] LocoPilot locoPilot)
        {
            if (locoPilot == null)
            {
                return BadRequest("LocoPilot data is not found.");
            }
            try
            {
                var locoPilots = await _trainRepository.SaveLocoPilot(locoPilot);
                if (locoPilots != null)
                {
                    return Ok(locoPilots);
                }
                return BadRequest(new { Message = "Failed to create new pilot" });
            }
            catch (Exception ex)
            {
                _logger?.LogError("Error adding Loco Pilot to the database. ERROR: " + ex.Message);
                return StatusCode(500, "Error adding Loco Pilot to the database. ERROR: " + ex.Message);
            }
        }
    }
}
