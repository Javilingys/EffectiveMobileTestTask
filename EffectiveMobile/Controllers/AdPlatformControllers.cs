using EffectiveMobile.Core.Abstractions;
using Microsoft.AspNetCore.Mvc;

namespace EffectiveMobile.Controllers
{
    // Представим будто тут есть версионирование.
    [ApiController]
    [Route("api/ad-platforms")]
    public sealed class AdPlatformControllers : ControllerBase
    {
        private readonly ILogger<AdPlatformControllers> _logger;
        private readonly IAdPlatformService _service;

        public AdPlatformControllers(
            ILogger<AdPlatformControllers> logger,
            IAdPlatformService service)
        {
            _logger = logger;
            _service = service;
        }

        /// <summary>
        /// Полностью перезаписывает хранимую информацию о площадках из файла.
        /// </summary>
        [HttpPost("upload")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> UploadAsync([FromForm] IFormFile? file = null)
        {
            Stream stream;
            if (file is not null)
            {
                stream = file.OpenReadStream();
            }
            else
            {
                // Позволяем прислать "text/plain" в теле запроса без multipart
                stream = Request.Body;
            }

            using (stream)
            {
                await _service.LoadAsync(stream);
            }

            return NoContent();
        }

        /// <summary>
        /// Ищет площадки, подходящие для указанной локации.
        /// </summary>
        /// <param name="location">Например: /ru/svrd/revda</param>
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public ActionResult<IReadOnlyCollection<string>> Search([FromQuery] string location)
        {
            if (string.IsNullOrWhiteSpace(location))
                return BadRequest("Параметр 'location' обязателен.");

            var result = _service.Find(location);
            return Ok(result);
        }
    }
}
