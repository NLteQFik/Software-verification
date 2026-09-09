using System;
using System.Collections.Generic;
using System.Text;

namespace WEB_453502_ARESHCHANKA.Domain.Models
{
    public class ListModel<T>
    {
        public List<T> Items { get; set; } = new();
        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; } = 1;
    }
}
