using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers.Api;

[ApiController]
[Route("api/hizmetler")]
[Authorize(Roles = $"{DbSeeder.UyeRolu},{DbSeeder.AdminRolu}")]
public class HizmetlerController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IRandevuService _randevuService;

    public HizmetlerController(AppDbContext db, IRandevuService randevuService)
    {
        _db = db;
        _randevuService = randevuService;
    }

    [HttpGet("{hizmetId:int}/uygun-veterinerler")]
    public async Task<ActionResult<List<UygunSaatDto>>> UygunVeterinerler(
        int hizmetId, [FromQuery] DateOnly? tarih)
    {
        if (tarih is null)
            return Problem(title: "Geçersiz istek", detail: "tarih parametresi zorunludur (yyyy-MM-dd).",
                           statusCode: StatusCodes.Status400BadRequest);

        if (tarih < DateOnly.FromDateTime(DateTime.Today))
            return Problem(title: "Geçersiz istek", detail: "Geçmiş bir tarih için randevu saati sorgulanamaz.",
                           statusCode: StatusCodes.Status400BadRequest);

        if (!await _db.Hizmetler.AnyAsync(h => h.Id == hizmetId))
            return NotFound();

        return Ok(await _randevuService.UygunSaatlerAsync(hizmetId, tarih.Value));
    }
}