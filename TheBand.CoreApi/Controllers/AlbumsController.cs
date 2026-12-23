using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TheBand.CoreApplication.Dtos;
using TheBand.CoreApplication.Interfaces;

namespace TheBand.CoreApi.Controllers;

[ApiController]
[Authorize]
[Route("api/albums")]
public sealed class AlbumsController(IRandomAlbumService service) : BaseController
{
    [HttpGet("random")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<RandomAlbumDto>> GetRandom(
        CancellationToken cancellationToken,
        [FromQuery] Guid previousGuid = default,
        [FromQuery] string previousFormat = "")
    {
        if (string.IsNullOrWhiteSpace(UserId))
            return Unauthorized();

        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        if ((previousGuid == Guid.Empty && previousFormat != "") ||
            (previousGuid != Guid.Empty && previousFormat is not ("vinyl" or "cd" or "k7")))
            return BadRequest("Informe o GUID e formato (vinyl, cd ou k7) do álbum anterior.");

        var album = await service.GetRandomAsync(UserId, cancellationToken, previousGuid, previousFormat);

        return album is null ? NoContent() : Ok(album);
    }
}
