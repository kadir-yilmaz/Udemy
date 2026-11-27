using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Udemy.PhotoStock.API.Services;

namespace Udemy.PhotoStock.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PhotosController : ControllerBase
    {
        private readonly IMinioStorageService _minioStorageService;

        public PhotosController(IMinioStorageService minioStorageService)
        {
            _minioStorageService = minioStorageService;
        }

        [HttpPost]
        public async Task<IActionResult> PhotoSave([FromForm] IFormFile photo, CancellationToken cancellationToken)
        {
            if (photo == null || photo.Length == 0)
                return BadRequest("Photo is empty");

            // Use the filename provided by the client (sanitized)
            var fileName = Path.GetFileName(photo.FileName);
            if (string.IsNullOrEmpty(fileName))
            {
                fileName = Guid.NewGuid() + Path.GetExtension(photo.FileName);
            }

            var contentType = !string.IsNullOrEmpty(photo.ContentType) ? photo.ContentType : "image/jpeg";
            using var stream = photo.OpenReadStream();

            var photoUrl = await _minioStorageService.UploadPhotoAsync(stream, fileName, contentType, cancellationToken);

            return Ok(new
            {
                url = photoUrl
            });
        }

        [HttpDelete("{fileName}")]
        public async Task<IActionResult> PhotoDelete(string fileName, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(fileName))
            {
                return BadRequest("fileName is required");
            }

            // Strip path if provided (e.g. "photos/abc.jpg" -> "abc.jpg")
            fileName = Path.GetFileName(fileName);

            var result = await _minioStorageService.DeletePhotoAsync(fileName, cancellationToken);
            if (!result)
            {
                return NotFound("Photo not found");
            }

            return NoContent();
        }

        [HttpDelete]
        public async Task<IActionResult> PhotoDeleteByQuery([FromQuery] string photoUrl, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(photoUrl))
            {
                return BadRequest("photoUrl is required");
            }

            var fileName = Path.GetFileName(photoUrl);
            var result = await _minioStorageService.DeletePhotoAsync(fileName, cancellationToken);
            if (!result)
            {
                return NotFound("Photo not found");
            }

            return NoContent();
        }

        [HttpGet("/photos/{fileName}")]
        [HttpGet("{fileName}")]
        [HttpGet("photos/{fileName}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetPhoto(string fileName, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(fileName))
            {
                return BadRequest("fileName is required");
            }

            fileName = Path.GetFileName(fileName);

            var photo = await _minioStorageService.GetPhotoAsync(fileName, cancellationToken);
            if (photo == null)
            {
                return NotFound();
            }

            return File(photo.Value.Stream, photo.Value.ContentType);
        }
    }
}
