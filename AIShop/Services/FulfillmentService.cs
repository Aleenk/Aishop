using AIShop.Data;
using AIShop.Models;
using Microsoft.EntityFrameworkCore;
namespace AIShop.Services;
public class FulfillmentService(ApplicationDbContext db) {
 public async Task<StoreFulfillmentSettings> GetAsync()=>await db.StoreFulfillmentSettings.AsNoTracking().SingleOrDefaultAsync(s=>s.Id==1)??new();
 public async Task SaveAsync(StoreFulfillmentSettings form) {
  var settings=await db.StoreFulfillmentSettings.SingleOrDefaultAsync(s=>s.Id==1);
  if(settings==null){settings=new();db.StoreFulfillmentSettings.Add(settings);}
  settings.PickupAddress=form.PickupAddress?.Trim()??"";settings.PickupInstructions=form.PickupInstructions?.Trim()??"";settings.ContactPhone=form.ContactPhone?.Trim()??"";await db.SaveChangesAsync();
 }
}
