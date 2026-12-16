using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers.Api;

[ApiController]
[Route("api/evcil-hayvanlar")]
[Authorize(Roles = $"{DbSeeder.UyeRolu},{DbSeeder.AdminRolu}")]
public class EvcilHayvanlarController : ControllerBase
{
    private readonly IAsiService _asiService;

    public EvcilHayvanlarController(IAsiService asiService) => _asiService = asiService;

    [HttpGet("{id:int}/asi-takvimi")]
    public async Task<ActionResult<AsiTakvimiDto>> AsiTakvimi(int id)
    {
        // Başkasının hayvanı için de 404 döner, kaydın var olup olmadığı sızmaz
        var takvim = await _asiService.TakvimGetirAsync(id, User.ToKullanici());
        return takvim is null ? NotFound() : Ok(takvim);
    }
}