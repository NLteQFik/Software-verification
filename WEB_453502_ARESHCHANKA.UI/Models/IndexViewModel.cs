using Microsoft.AspNetCore.Mvc.Rendering;

namespace WEB_453502_ARESHCHANKA.UI.Models
{
    public class IndexViewModel
    {
        public SelectList Items { get; set; }
        public int? SelectedItemId { get; set; }
    }
}
