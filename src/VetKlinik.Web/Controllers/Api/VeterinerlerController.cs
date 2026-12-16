using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;

namespace VetKlinik.Web.Controllers.Api;

[ApiController]
[Route("api/veterinerler")]
[Authorize]
public class VeterinerlerController : ControllerBase
{
    private readonly AppDbContext _db;

    public VeterinerlerController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<VeterinerDto>>> Listele(
        [FromQuery] int? klinikId, [FromQuery] string? uzmanlik, [FromQuery] int? hizmetId)
    {
        var sorgu = _db.Veterinerler.AsNoTracking().AsQueryable();

        if (klinikId is not null)
            sorgu = sorgu.Where(v => v.KlinikId == klinikId);

        if (hizmetId is not null)
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId));

        if (!string.IsNullOrWhiteSpace(uzmanlik))
            sorgu = sorgu.Where(v => v.UzmanlikAlanlari != null
                                     && EF.Functions.Like(v.UzmanlikAlanlari, $"%{uzmanlik.Trim()}%"));

        var liste = await sorgu
            .OrderBy(v => v.AdSoyad)
            .Select(v => new VeterinerDto(
                v.Id, v.AdSoyad, v.UzmanlikAlanlari, v.KlinikId, v.Klinik!.Ad,
                v.Hizmetler.Select(h => h.Ad).ToList()))
            .ToListAsync();

        return Ok(liste);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<VeterinerDto>> Getir(int id)
    {
        var vet = await _db.Veterinerler.AsNoTracking()
            .Where(v => v.Id == id)
            .Select(v => new VeterinerDto(
                v.Id, v.AdSoyad, v.UzmanlikAlanlari, v.KlinikId, v.Klinik!.Ad,
                v.Hizmetler.Select(h => h.Ad).ToList()))
            .FirstOrDefaultAsync();

        return vet is null ? NotFound() : Ok(vet);
    }
}