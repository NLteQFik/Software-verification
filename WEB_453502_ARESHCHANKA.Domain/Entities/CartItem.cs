namespace WEB_453502_ARESHCHANKA.Domain.Entities
{
    public class CartItem
    {
        public Book Item { get; set; } = null!;
        public int Count { get; set; }
    }
}
