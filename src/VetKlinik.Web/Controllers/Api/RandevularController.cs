using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers.Api;

[ApiController]
[Route("api/randevular")]
[Authorize]
public class RandevularController : ControllerBase
{
    private readonly IRandevuService _service;

    public RandevularController(IRandevuService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<List<RandevuDto>>> Listele()
    {
        var liste = await _service.ListeleAsync(User.ToKullanici());
        return Ok(liste.Select(RandevuDto.From).ToList());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        var randevu = await _service.GetirAsync(id, User.ToKullanici());
        return randevu is null ? NotFound() : Ok(RandevuDto.From(randevu));
    }

    [HttpPost]
    [Authorize(Roles = $"{DbSeeder.UyeRolu},{DbSeeder.AdminRolu}")]
    public async Task<ActionResult<RandevuDto>> Olustur(RandevuOlusturIstegi istek)
    {
        var kullanici = User.ToKullanici();

        var sonuc = await _service.OlusturAsync(new RandevuTalebi
        {
            EvcilHayvanId = istek.EvcilHayvanId,
            HizmetId = istek.HizmetId,
            VeterinerId = istek.VeterinerId,
            Baslangic = istek.Baslangic!.Value
        }, kullanici);

        if (sonuc.Tur == SonucTuru.Bulunamadi) return NotFound();

        if (!sonuc.Basarili)
            return Problem(title: "Randevu oluşturulamadı", detail: sonuc.Mesaj,
                           statusCode: StatusCodes.Status400BadRequest);

        var randevu = await _service.GetirAsync(sonuc.KayitId!.Value, kullanici);
        return CreatedAtAction(nameof(Getir), new { id = randevu!.Id }, RandevuDto.From(randevu));
    }
}