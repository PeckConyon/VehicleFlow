using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VehicleFlow.Booking.Api.Data;

namespace VehicleFlow.Booking.Api.Controllers
{
    [ApiController]
    [Route("health")]
    public class HealthController : ControllerBase
    {
        private readonly BookingDbContext _dbContext;
        public HealthController(BookingDbContext dbContext)
        {
            _dbContext = dbContext;
        }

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

        [HttpGet]
        [Route("database")]
        public async Task<IActionResult> CheckDBConnection(CancellationToken cancellationToken)
        {
            bool canConnect = await _dbContext.Database.CanConnectAsync(cancellationToken);
            var status = new
            {
                service = "Database Connectivity",
                status = canConnect ? "Healthy" : "Unhealthy",
                dbName = _dbContext.Database.GetDbConnection().Database,
            };
            return Ok(status);
        }
    }
}
