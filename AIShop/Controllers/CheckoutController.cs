using System.Security.Claims;
using AIShop.Data;
using AIShop.Models;
using AIShop.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace AIShop.Controllers;
[Authorize,RequireHttps]
public class CheckoutController(CartService carts,CheckoutService checkout,ApplicationDbContext db,FulfillmentService fulfillment) : Controller {
 public async Task<IActionResult> Index(int? productId) {
  if(User.IsInRole("Admin"))return RedirectToAction("Index","Admin");
  try {
   var cart=await carts.GetAsync();var attempt=await checkout.QuoteAsync(cart,carts.UserId!,productId);
   if(productId.HasValue)cart.Items=cart.Items.Where(i=>i.ProductId==productId).ToList();
   var user=await db.Users.AsNoTracking().SingleAsync(u=>u.Id==carts.UserId);
   var form=new CheckoutPage(attempt,cart){CheckoutId=attempt.Id,CustomerName=User.FindFirstValue(ClaimTypes.GivenName)??"",CustomerPhone=user.PhoneNumber??"",Store=await fulfillment.GetAsync()};
   return View(form);
  } catch(ShopException e){TempData["Error"]=e.Message;return RedirectToAction("Index","Cart");}
 }
 async Task<IActionResult> RedisplayAsync(CheckoutForm form) {
  var attempt=await db.CheckoutAttempts.AsNoTracking().SingleOrDefaultAsync(a=>a.Id==form.CheckoutId && a.UserId==carts.UserId);
  if(attempt==null)return NotFound();
  var cart=await carts.GetAsync();if(cart.Id!=attempt.CartId)return NotFound();
  if(attempt.BuyNowProductId.HasValue)cart.Items=cart.Items.Where(i=>i.ProductId==attempt.BuyNowProductId).ToList();
  var page=new CheckoutPage(attempt,cart){Store=await fulfillment.GetAsync()};form.CopyTo(page);return View("Index",page);
 }
 [HttpPost] public async Task<IActionResult> Confirm(CheckoutForm form) {
  if(User.IsInRole("Admin"))return RedirectToAction("Index","Admin");
  if(!ModelState.IsValid)return await RedisplayAsync(form);
  try {
   var order=await checkout.ConfirmAsync(form.CheckoutId,carts.UserId!,form.Outcome,form);
   TempData["OrderConfirmed"]=order.Id;return RedirectToAction("Details","Orders",new{id=order.Id});
  } catch(ShopException e){TempData["Error"]=e.Message;return RedirectToAction("Index","Cart");}
 }
}
