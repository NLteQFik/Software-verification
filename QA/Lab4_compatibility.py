import json
from pathlib import Path

from playwright.sync_api import sync_playwright, expect

BASE_URL = "http://127.0.0.1:7010"
EVIDENCE = Path("Docs/Evidence/Lab4")
EVIDENCE.mkdir(parents=True, exist_ok=True)

browser_names = ["chromium", "firefox", "webkit"]
viewports = [(360, 800), (768, 1024), (1280, 900)]
results = []


def check_page(page, viewport_name):
    checks = {}
    console_errors = []
    network_404 = []
    failed_requests = []

    page.on("console", lambda msg: console_errors.append(msg.text) if msg.type == "error" else None)
    page.on("requestfailed", lambda request: failed_requests.append(request.url))
    page.on("response", lambda response: network_404.append(response.url) if response.status == 404 else None)

    page.goto(f"{BASE_URL}/Catalog", wait_until="networkidle")
    page.wait_for_selector("#book-list .card")

    checks["cards_visible"] = page.locator("#book-list .card").count() == 3
    checks["no_horizontal_scroll"] = page.evaluate(
        "() => document.documentElement.scrollWidth <= window.innerWidth + 1"
    )
    checks["images_loaded"] = page.evaluate(
        "() => Array.from(document.querySelectorAll('#book-list .card img')).every(img => img.complete && img.naturalWidth > 0)"
    )
    checks["text_inside_cards"] = page.evaluate(
        """() => Array.from(document.querySelectorAll('#book-list .card')).every(card => {
            const title = card.querySelector('.card-title');
            const cardRect = card.getBoundingClientRect();
            const titleRect = title.getBoundingClientRect();
            return titleRect.left >= cardRect.left - 1 && titleRect.right <= cardRect.right + 1;
        })"""
    )
    checks["pagination_visible"] = page.locator("#book-list .pagination").count() == 1
    checks["catalog_heading"] = page.locator("h1").inner_text().strip() == "Каталог книг"

    # Пустой список
    page.goto(f"{BASE_URL}/Catalog/empty", wait_until="networkidle")
    checks["empty_state_visible"] = page.locator(".alert-warning").count() == 1

    # Длинный текст
    page.goto(f"{BASE_URL}/Catalog?pageNo=6", wait_until="networkidle")
    long_title = page.locator("#book-list .card-title").first
    checks["long_text_visible"] = len(long_title.inner_text()) > 50
    checks["long_text_inside_card"] = page.evaluate(
        """() => {
            const card = document.querySelector('#book-list .card');
            const title = card.querySelector('.card-title');
            const c = card.getBoundingClientRect(), t = title.getBoundingClientRect();
            return t.left >= c.left - 1 && t.right <= c.right + 1;
        }"""
    )

    # Ссылка «Каталог» в меню
    page.goto(f"{BASE_URL}/", wait_until="networkidle")
    page.locator("a.nav-link", has_text="Каталог").click()
    page.wait_for_load_state("networkidle")
    checks["nav_catalog_link"] = "/Catalog" in page.url

    # Фокус в поле ввода на главной
    page.goto(f"{BASE_URL}/", wait_until="networkidle")
    page.locator("#login").focus()
    checks["focus_login_field"] = page.evaluate(
        "() => document.activeElement && document.activeElement.id === 'login'"
    )

    # Логотип: должен вести на главную
    page.goto(f"{BASE_URL}/Catalog", wait_until="networkidle")
    page.locator("a.navbar-brand").click()
    page.wait_for_timeout(300)
    checks["logo_goes_home"] = page.url.rstrip("/") == BASE_URL

    # Favicon: браузер запрашивает /favicon.ico; файл должен отдаваться
    page.goto(f"{BASE_URL}/", wait_until="networkidle")
    checks["favicon_link_present"] = page.locator('link[rel="icon"], link[rel="shortcut icon"]').count() > 0
    favicon = page.request.get(f"{BASE_URL}/favicon.ico")
    checks["favicon_available"] = favicon.status == 200

    # Наведение на кнопку
    page.goto(f"{BASE_URL}/Catalog", wait_until="networkidle")
    button = page.locator("#book-list .card a.btn-primary").first
    before = button.evaluate("el => getComputedStyle(el).backgroundColor")
    button.hover()
    page.wait_for_timeout(300)
    after = button.evaluate("el => getComputedStyle(el).backgroundColor")
    checks["button_hover_effect"] = before != after

    # Много элементов: пагинация и отсутствие ошибок 404 (кроме favicon)
    page.goto(f"{BASE_URL}/Catalog?pageNo=12", wait_until="networkidle")
    checks["last_page_accessible"] = page.locator("#book-list .card").count() > 0

    checks["console_errors_empty"] = len(console_errors) == 0
    checks["no_unexpected_404"] = all("favicon.ico" in url for url in network_404)
    checks["no_failed_requests"] = len(failed_requests) == 0

    return {
        "viewport": viewport_name,
        "checks": checks,
        "consoleErrors": console_errors,
        "network404": network_404,
        "failedRequests": failed_requests,
    }


def main():
    with sync_playwright() as playwright:
        for browser_name in browser_names:
            browser_type = getattr(playwright, browser_name)
            browser = browser_type.launch(headless=True)

            for width, height in viewports:
                context = browser.new_context(
                    viewport={"width": width, "height": height},
                    extra_http_headers={"X-User": "alice"},
                )
                page = context.new_page()
                try:
                    outcome = check_page(page, f"{width}x{height}")
                    outcome["browser"] = browser_name
                    outcome["screenshot"] = f"Evidence/compat_{browser_name}_{width}.png"
                    page.screenshot(path=str(EVIDENCE / f"compat_{browser_name}_{width}.png"), full_page=False)
                    results.append(outcome)
                    print(f"{browser_name} {width}x{height}: " + ", ".join(
                        f"{name}={'OK' if value else 'FAIL'}" for name, value in outcome["checks"].items()
                    ))
                finally:
                    context.close()

            # Мобильная эмуляция (iPhone 13) в том же движке
            mobile = playwright.devices["iPhone 13"]
            context = browser.new_context(
                **mobile,
                extra_http_headers={"X-User": "alice"},
            )
            page = context.new_page()
            try:
                outcome = check_page(page, "iPhone 13")
                outcome["browser"] = browser_name
                outcome["screenshot"] = f"Evidence/compat_{browser_name}_mobile.png"
                page.screenshot(path=str(EVIDENCE / f"compat_{browser_name}_mobile.png"), full_page=False)
                results.append(outcome)
                print(f"{browser_name} mobile: " + ", ".join(
                    f"{name}={'OK' if value else 'FAIL'}" for name, value in outcome["checks"].items()
                ))
            finally:
                context.close()

            browser.close()

    (EVIDENCE / "compatibility-results.json").write_text(
        json.dumps(results, ensure_ascii=False, indent=2), encoding="utf-8"
    )
    print(f"saved {len(results)} runs")


if __name__ == "__main__":
    main()
