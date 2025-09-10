using ChokeOptimizationDataGenrator.Services;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace ChokeOptimizationDataGenrator.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EventLogController : ControllerBase
    {
        private readonly string _jsonFilePath = "eventlogs.json";

        [HttpGet("stream-json")]
        public async IAsyncEnumerable<string> StreamJson([FromServices] DataGeneratorService generator)
        {
            await foreach (var log in generator.GenerateDataAsync(HttpContext.RequestAborted))
            {
                yield return JsonSerializer.Serialize(log) + "\n";
            }
        }

        [HttpGet("download-json")]
        public IActionResult DownloadJson()
        {
            if (!System.IO.File.Exists(_jsonFilePath))
            {
                return NotFound("JSON file not found.");
            }

            var fileBytes = System.IO.File.ReadAllBytes(_jsonFilePath);
            return File(fileBytes, "application/json", "eventlogs.json");
        }
    }
}