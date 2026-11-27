namespace WEB_453502_ARESHCHANKA.Domain.Entities
{
    public class Cart
    {
        public Dictionary<int, CartItem> CartItems { get; set; } = new();

        public int Count => CartItems.Sum(item => item.Value.Count);

        public decimal TotalPrice => CartItems.Sum(
            item => item.Value.Item.Price * item.Value.Count);

        public virtual void AddToCart(Book book)
        {
            if (CartItems.TryGetValue(book.Id, out var item))
            {
                item.Count++;
                return;
            }

            CartItems[book.Id] = new CartItem
            {
                Item = book,
                Count = 1
            };
        }

        public virtual void RemoveItems(int id)
        {
            CartItems.Remove(id);
        }

        public virtual void ClearAll()
        {
            CartItems.Clear();
        }
    }
}
