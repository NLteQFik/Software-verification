using WEB_453502_ARESHCHANKA.Domain.Entities;
using WEB_453502_ARESHCHANKA.UI.Extensions;

namespace WEB_453502_ARESHCHANKA.UI.Services.CartService
{
    public class SessionCart : Cart
    {
        private const string CartKey = "cart";
        private readonly ISession _session;

        public SessionCart(ISession session)
        {
            _session = session;
        }

        public override void AddToCart(Book book)
        {
            base.AddToCart(book);
            Save();
        }

        public override void RemoveItems(int id)
        {
            base.RemoveItems(id);
            Save();
        }

        public override void ClearAll()
        {
            base.ClearAll();
            Save();
        }

        public static Cart GetCart(IServiceProvider services)
        {
            var accessor = services.GetRequiredService<IHttpContextAccessor>();
            var session = accessor.HttpContext?.Session
                ?? throw new InvalidOperationException("Session is not available");

            var stored = session.Get<Cart>(CartKey);
            var cart = new SessionCart(session);

            if (stored?.CartItems is not null)
            {
                cart.CartItems = stored.CartItems;
            }

            return cart;
        }

        private void Save()
        {
            _session.Set(CartKey, this);
        }
    }
}
