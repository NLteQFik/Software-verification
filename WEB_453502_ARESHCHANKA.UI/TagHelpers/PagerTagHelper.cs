using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.AspNetCore.Routing;

namespace WEB_453502_ARESHCHANKA.UI.TagHelpers
{
    [HtmlTargetElement("pager")]
    public class PagerTagHelper : TagHelper
    {
        private const int WindowSize = 3;

        private readonly LinkGenerator _linkGenerator;
        private readonly IHttpContextAccessor _httpContextAccessor;

        [HtmlAttributeName("current-page")]
        public int CurrentPage { get; set; } = 1;

        [HtmlAttributeName("total-pages")]
        public int TotalPages { get; set; } = 1;

        [HtmlAttributeName("category")]
        public string? Category { get; set; }

        [HtmlAttributeName("admin")]
        public bool Admin { get; set; }

        public PagerTagHelper(
            LinkGenerator linkGenerator,
            IHttpContextAccessor httpContextAccessor)
        {
            _linkGenerator = linkGenerator;
            _httpContextAccessor = httpContextAccessor;
        }

        public override void Process(TagHelperContext context, TagHelperOutput output)
        {
            if (TotalPages <= 1)
            {
                output.SuppressOutput();
                return;
            }

            var currentPage = Math.Clamp(CurrentPage, 1, TotalPages);
            var httpContext = _httpContextAccessor.HttpContext
                ?? throw new InvalidOperationException("HttpContext is not available");

            var startPage = Math.Max(1, currentPage - 1);
            var endPage = Math.Min(TotalPages, startPage + WindowSize - 1);

            if (endPage - startPage + 1 < WindowSize)
            {
                startPage = Math.Max(1, endPage - WindowSize + 1);
            }

            var list = new TagBuilder("ul");
            list.AddCssClass("pagination");
            list.AddCssClass("justify-content-center");

            list.InnerHtml.AppendHtml(CreateNavigationItem(
                httpContext,
                currentPage - 1,
                currentPage == 1,
                "« Предыдущая",
                "Предыдущая страница"));

            if (startPage > 1)
            {
                list.InnerHtml.AppendHtml(CreateEllipsis());
            }

            for (var page = startPage; page <= endPage; page++)
            {
                list.InnerHtml.AppendHtml(CreatePageItem(
                    httpContext,
                    page,
                    page == currentPage));
            }

            if (endPage < TotalPages)
            {
                list.InnerHtml.AppendHtml(CreateEllipsis());
            }

            list.InnerHtml.AppendHtml(CreateNavigationItem(
                httpContext,
                currentPage + 1,
                currentPage == TotalPages,
                "Следующая »",
                "Следующая страница"));

            output.TagName = "nav";
            output.TagMode = TagMode.StartTagAndEndTag;
            output.Attributes.SetAttribute("aria-label", "Навигация по страницам");
            output.Content.SetHtmlContent(list);
        }

        private TagBuilder CreateNavigationItem(
            HttpContext httpContext,
            int page,
            bool disabled,
            string text,
            string ariaLabel)
        {
            var item = new TagBuilder("li");
            item.AddCssClass("page-item");

            if (disabled)
            {
                item.AddCssClass("disabled");

                var span = new TagBuilder("span");
                span.AddCssClass("page-link");
                span.InnerHtml.Append(text);
                item.InnerHtml.AppendHtml(span);
            }
            else
            {
                var link = new TagBuilder("a");
                link.AddCssClass("page-link");
                link.Attributes["href"] = GetPageUrl(httpContext, page);
                link.Attributes["aria-label"] = ariaLabel;
                link.InnerHtml.Append(text);
                item.InnerHtml.AppendHtml(link);
            }

            return item;
        }

        private TagBuilder CreatePageItem(HttpContext httpContext, int page, bool active)
        {
            var item = new TagBuilder("li");
            item.AddCssClass("page-item");

            if (active)
            {
                item.AddCssClass("active");
            }

            var link = new TagBuilder("a");
            link.AddCssClass("page-link");
            link.Attributes["href"] = GetPageUrl(httpContext, page);
            link.InnerHtml.Append(page.ToString());
            item.InnerHtml.AppendHtml(link);

            return item;
        }

        private TagBuilder CreateEllipsis()
        {
            var item = new TagBuilder("li");
            item.AddCssClass("page-item");
            item.AddCssClass("disabled");

            var span = new TagBuilder("span");
            span.AddCssClass("page-link");
            span.InnerHtml.Append("…");
            item.InnerHtml.AppendHtml(span);

            return item;
        }

        private string GetPageUrl(HttpContext httpContext, int page)
        {
            if (Admin)
            {
                return _linkGenerator.GetPathByPage(
                    httpContext,
                    page: "/Books/Index",
                    values: new { area = "Admin", pageNo = page })
                    ?? "#";
            }

            return _linkGenerator.GetPathByName(
                httpContext,
                endpointName: "catalog",
                values: new
                {
                    category = string.IsNullOrWhiteSpace(Category) ? null : Category,
                    pageNo = page
                })
                ?? "#";
        }
    }
}
