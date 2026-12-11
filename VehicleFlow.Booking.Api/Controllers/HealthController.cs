using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace VehicleFlow.Booking.Api.Controllers
{
    [ApiController]
    [Route("health")]
    public class HealthController : ControllerBase
    {

        [HttpGet]
        public IActionResult Get()
        {
            var status = new
            {
                service = "VehicleFlow.Booking.Api",
                status = "Healthy"
            };
            return Ok(status);
        }
    }
}
