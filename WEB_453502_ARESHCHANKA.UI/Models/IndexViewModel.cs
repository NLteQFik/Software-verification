using Microsoft.AspNetCore.Mvc.Rendering;

namespace WEB_453502_ARESHCHANKA.UI.Models
{
    public class IndexViewModel
    {
        public SelectList Items { get; set; } = new SelectList(Array.Empty<object>());
        public int? SelectedItemId { get; set; }
    }
}
