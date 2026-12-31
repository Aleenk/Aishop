using System.ComponentModel.DataAnnotations;
using System.Data;
using AIShop.Data;
using AIShop.Models;
using Microsoft.EntityFrameworkCore;
namespace AIShop.Services;
public class CheckoutService(ApplicationDbContext db)
{
    public static decimal ValidateAndTotal(Cart cart, DateTime now)
    {
        if (cart.Items.Count == 0) throw new ShopException("העגלה ריקה.");
        foreach (var i in cart.Items)
        {
            if (i.Quantity < 1 || i.Quantity > 999 || i.Product.IsDeleted || i.Product.IsHidden) throw new ShopException($"המוצר {i.Product.Name} אינו זמין. הסירי אותו מהעגלה.");
            if (i.Product.StockQuantity < i.Quantity) throw new ShopException($"אין מספיק מלאי של {i.Product.Name}; נותרו {i.Product.StockQuantity} יחידות.");
        }
        return cart.Items.Sum(i => i.Quantity * i.Product.CurrentPrice(now));
    }
    public async Task<CheckoutAttempt> QuoteAsync(Cart cart, string uid, int? productId = null)
    {
        if (productId.HasValue) cart = new Cart { Id = cart.Id, Revision = cart.Revision, Items = cart.Items.Where(i => i.ProductId == productId).ToList() };
        var attempt = new CheckoutAttempt { Id = Guid.NewGuid(), UserId = uid, CartId = cart.Id, Revision = cart.Revision, BuyNowProductId = productId, Total = ValidateAndTotal(cart, DateTime.UtcNow) };
        db.CheckoutAttempts.Add(attempt); await db.SaveChangesAsync(); return attempt;
    }
    public async Task<Order> ConfirmAsync(Guid checkoutId, string uid, string outcome, CheckoutForm details)
    {
        if (outcome != "success" && outcome != "failure") throw new ShopException("יש לבחור תוצאת תשלום תקינה.");
        var previous = await db.Orders.Include(o => o.Items).SingleOrDefaultAsync(o => o.CheckoutId == checkoutId && o.UserId == uid);
        if (previous != null) return previous;
        details.CheckoutId=checkoutId;details.Outcome=outcome;
        var errors=new List<ValidationResult>();
        if(!Validator.TryValidateObject(details,new ValidationContext(details),errors,true))throw new ShopException(string.Join(" ",errors.Select(e=>e.ErrorMessage)));
        var store=await new FulfillmentService(db).GetAsync();
        if(details.FulfillmentMethod==FulfillmentMethod.Pickup && string.IsNullOrWhiteSpace(store.PickupAddress) && !details.AcceptPickupCoordination)throw new ShopException("טרם הוגדרה כתובת איסוף. יש לאשר שהאיסוף ייעשה רק לאחר תיאום עם החנות, או לבחור משלוח לבית.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var a = await db.CheckoutAttempts.SingleOrDefaultAsync(x => x.Id == checkoutId && x.UserId == uid);
            if (a == null || a.State != "Pending" || a.CreatedUtc < DateTime.UtcNow.AddMinutes(-30)) throw new ShopException("אישור התשלום פג או כבר נכשל. חזרי לעגלה והתחילי תשלום מחדש.");
            // Lock/claim the cart in the database before reading its items. Two confirmations cannot consume the same revision.
            var claimed = await db.Carts.Where(c => c.Id == a.CartId && c.UserId == uid && c.Revision == a.Revision).ExecuteUpdateAsync(s => s.SetProperty(c => c.Revision, c => c.Revision + 1));
            if (claimed != 1) throw new ShopException("העגלה השתנתה מאז פתיחת התשלום. חזרי לעגלה לקבלת מחיר מעודכן.");
            var cart = await db.Carts.AsNoTracking().Include(c => c.Items).ThenInclude(i => i.Product).ThenInclude(p=>p.Category).SingleAsync(c => c.Id == a.CartId);
            if (a.BuyNowProductId.HasValue) cart.Items = cart.Items.Where(i => i.ProductId == a.BuyNowProductId).ToList();
            var now = DateTime.UtcNow;
            var total = ValidateAndTotal(cart, now);
            if (total != a.Total) throw new ShopException("המחירים או המבצעים השתנו. חזרי לעגלה ואשרי את המחיר המעודכן.");
            if (outcome == "failure")
            {
                a.State = "Failed"; await db.SaveChangesAsync(); await transaction.CommitAsync();
                throw new ShopException("התשלום המדומה נכשל כפי שנבחר. לא נוצרה הזמנה ולא הופחת מלאי. אפשר לנסות שוב מהעגלה.");
            }
            foreach (var i in cart.Items.OrderBy(i => i.ProductId))
            {
                var price = i.Product.CurrentPrice(now);
                var updated = await db.Products.Where(p => p.Id == i.ProductId && !p.IsDeleted && !p.IsHidden && p.StockQuantity >= i.Quantity && p.Price == i.Product.Price && p.DiscountPrice == i.Product.DiscountPrice && p.DiscountStartUtc == i.Product.DiscountStartUtc && p.DiscountEndUtc == i.Product.DiscountEndUtc)
                 .ExecuteUpdateAsync(s => s.SetProperty(p => p.StockQuantity, p => p.StockQuantity - i.Quantity));
                if (updated != 1) throw new ShopException($"המלאי או המחיר של {i.Product.Name} השתנו. לא בוצעה רכישה; חזרי לעגלה.");
            }
            int customerNumber=(await db.Orders.Where(o=>o.UserId==uid).MaxAsync(o=>(int?)o.CustomerOrderNumber)??0)+1;
            var email=await db.Users.Where(u=>u.Id==uid).Select(u=>u.Email).SingleAsync();
            var order = new Order
            {
                UserId = uid,
                CheckoutId = checkoutId,
                Total = total,
                PaymentSucceeded = details.PaymentMethod==PaymentMethod.CardSimulation,
                PaymentCollectedUtc=details.PaymentMethod==PaymentMethod.CardSimulation?now:null,
                CustomerOrderNumber=customerNumber,
                CustomerName=details.CustomerName.Trim(),CustomerPhone=details.CustomerPhone.Trim(),CustomerEmail=email,
                PaymentMethod=details.PaymentMethod,FulfillmentMethod=details.FulfillmentMethod,
                City=details.FulfillmentMethod==FulfillmentMethod.HomeDelivery?details.City?.Trim():null,
                Street=details.FulfillmentMethod==FulfillmentMethod.HomeDelivery?details.Street?.Trim():null,
                HouseNumber=details.FulfillmentMethod==FulfillmentMethod.HomeDelivery?details.HouseNumber?.Trim():null,
                Apartment=details.FulfillmentMethod==FulfillmentMethod.HomeDelivery?details.Apartment?.Trim():null,
                Floor=details.FulfillmentMethod==FulfillmentMethod.HomeDelivery?details.Floor?.Trim():null,
                PostalCode=details.FulfillmentMethod==FulfillmentMethod.HomeDelivery?details.PostalCode?.Trim():null,
                DeliveryNotes=details.DeliveryNotes?.Trim(),
                PickupAddress=details.FulfillmentMethod==FulfillmentMethod.Pickup?store.PickupAddress:null,
                PickupInstructions=details.FulfillmentMethod==FulfillmentMethod.Pickup?store.PickupInstructions:null,
                Status = OrderStatus.Pending,
                Items = cart.Items.Select(i => new OrderItem { ProductId = i.ProductId, ProductName = i.Product.Name, ImageUrl = CatalogArt.Image(i.Product), IsIllustration=CatalogArt.IsIllustration(i.Product), CategoryName=i.Product.Category?.Name, Specifications=i.Product.Specifications, OriginalPrice = i.Product.Price, UnitPrice = i.Product.CurrentPrice(now), Quantity = i.Quantity }).ToList()
            };
            db.Orders.Add(order); a.State = "Completed";
            await db.CartItems.Where(i => i.CartId == cart.Id && (!a.BuyNowProductId.HasValue || i.ProductId == a.BuyNowProductId)).ExecuteDeleteAsync();
            await db.SaveChangesAsync(); await transaction.CommitAsync(); return order;
        }
        catch (ShopException) { throw; }
        catch (DbUpdateException) { throw new ShopException("הרכישה התנגשה בעדכון אחר. לא בוצע חיוב אמיתי; חזרי לעגלה ובדקי את ההזמנות לפני ניסיון נוסף."); }
        catch (System.Data.Common.DbException) { throw new ShopException("עדכון מקביל במסד. רענני ובדקי את ההזמנות; אישור חוזר עם אותו מזהה אינו יוצר הזמנה כפולה."); }
    }
}
