using VetKlinik.Web.Models;

namespace VetKlinik.Web.Data;

public static class HayvanSorguExtensions
{
    // Admin tüm hayvanları görür, diğer kullanıcılar yalnızca kendilerine ait olanları
    public static IQueryable<EvcilHayvan> SahibineGore(
        this IQueryable<EvcilHayvan> sorgu, string kullaniciId, bool adminMi)
    {
        return adminMi ? sorgu : sorgu.Where(h => h.SahipId == kullaniciId);
    }
}