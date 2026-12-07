import json
import re
import sys
import time
from pathlib import Path

sys.stdout.reconfigure(encoding="utf-8")

import requests
from playwright.sync_api import sync_playwright, expect

BASE_URL = "http://127.0.0.1:7010"
EVIDENCE = Path("Docs/Materials/Evidence/Lab3/ui")
EVIDENCE.mkdir(parents=True, exist_ok=True)

results = []


def admin_token():
    response = requests.post(
        f"{BASE_URL}/api/test-auth/login",
        json={"username": "admin", "password": "password"},
        timeout=10,
    )
    response.raise_for_status()
    return response.json()["token"]


class CatalogPage:
    def __init__(self, page):
        self.page = page

    def open(self, category: str | None = None, page_no: int = 1):
        url = f"{BASE_URL}/Catalog"
        if category:
            url += f"/{category}"
        if page_no > 1:
            url += f"?pageNo={page_no}"
        self.page.goto(url, wait_until="networkidle")
        self.page.wait_for_selector("#book-list")
        self.ensure_cart_empty()

    def ensure_cart_empty(self):
        if self.page.locator("#cartDropdown").count() == 0:
            return
        if "(0)" in self.page.locator("#cartDropdown").inner_text():
            return
        self.open_cart()
        clear = self.page.locator(".dropdown-menu.show a.text-danger")
        if clear.count() > 0:
            clear.first.click()
            self.page.wait_for_load_state("networkidle")

    def cards(self):
        return self.page.locator("#book-list .card")

    def add_first(self):
        self.page.locator("#book-list .card a.btn-primary").first.click()
        self.page.wait_for_load_state("networkidle")

    def cart_text(self):
        return self.page.locator("#cartDropdown").inner_text()

    def open_cart(self):
        self.page.locator("#cartDropdown").click()
        self.page.wait_for_selector(".dropdown-menu.show")

    def remove_first(self):
        self.open_cart()
        self.page.locator(".dropdown-menu.show a.btn-outline-danger").first.click()
        self.page.wait_for_load_state("networkidle")

    def clear_cart(self):
        self.open_cart()
        self.page.locator(".dropdown-menu.show a.text-danger").first.click()
        self.page.wait_for_load_state("networkidle")


class AdminBooksPage:
    def __init__(self, page):
        self.page = page

    def open(self, page_no: int = 1):
        suffix = f"?pageNo={page_no}" if page_no > 1 else ""
        self.page.goto(f"{BASE_URL}/Admin/Books{suffix}", wait_until="networkidle")
        self.page.wait_for_selector("table, .alert")

    def rows(self):
        return self.page.locator("table tbody tr")

    def open_create(self):
        self.page.goto(f"{BASE_URL}/Admin/Books/Create", wait_until="networkidle")

    def open_edit(self, book_id: int):
        self.page.goto(f"{BASE_URL}/Admin/Books/Edit/{book_id}", wait_until="networkidle")

    def open_delete(self, book_id: int):
        self.page.goto(f"{BASE_URL}/Admin/Books/Delete/{book_id}", wait_until="networkidle")

    def fill_book(self, name, author="UI test author", description="UI test description", price="12.34"):
        self.page.fill('input[name="Book.Name"]', name)
        self.page.fill('input[name="Book.Author"]', author)
        self.page.fill('textarea[name="Book.Description"]', description)
        self.page.fill('input[name="Book.Price"]', price)
        self.page.select_option('select[name="Book.CategoryId"]', index=1)

    def submit(self):
        self.page.locator('main form button[type="submit"]').first.click()
        self.page.wait_for_load_state("networkidle")


def create_book_api(name):
    token = admin_token()
    payload = {
        "Name": name,
        "Author": "API setup",
        "Description": "Created for UI test",
        "Price": 10.0,
        "CategoryId": 1,
    }
    response = requests.post(
        f"{BASE_URL}/api/books",
        headers={"Authorization": f"Bearer {token}"},
        files={"book": (None, json.dumps(payload, ensure_ascii=False))},
        timeout=15,
    )
    response.raise_for_status()
    return response.json()["id"]


def delete_book_api(book_id):
    token = admin_token()
    requests.delete(
        f"{BASE_URL}/api/books/{book_id}",
        headers={"Authorization": f"Bearer {token}"},
        timeout=10,
    )


def find_book_api(name):
    token = admin_token()
    page_no = 1
    while True:
        response = requests.get(
            f"{BASE_URL}/api/books",
            params={"pageNo": page_no, "pageSize": 20},
            headers={"Authorization": f"Bearer {token}"},
            timeout=10,
        )
        body = response.json()
        for book in body["data"]["items"]:
            if book["name"] == name:
                return book
        if page_no >= body["data"]["totalPages"]:
            return None
        page_no += 1


def run_case(case_id, title, requirement, action):
    page = None
    try:
        page = action()
        page.screenshot(path=str(EVIDENCE / f"{case_id}.png"), full_page=True)
        results.append(
            {
                "id": case_id,
                "title": title,
                "requirement": requirement,
                "passed": True,
                "note": "",
                "screenshot": (EVIDENCE / f"{case_id}.png").as_posix(),
            }
        )
        print(f"{case_id} PASS {title}")
    except Exception as exc:
        if page is not None:
            try:
                page.screenshot(path=str(EVIDENCE / f"{case_id}_failure.png"), full_page=True)
            except Exception:
                pass
        results.append(
            {
                "id": case_id,
                "title": title,
                "requirement": requirement,
                "passed": False,
                "note": str(exc)[:500],
                "screenshot": (EVIDENCE / f"{case_id}_failure.png").as_posix(),
            }
        )
        print(f"{case_id} FAIL {title}: {exc}")


def main():
    with sync_playwright() as playwright:
        browser = playwright.chromium.launch(headless=True)
        context = browser.new_context(
            viewport={"width": 1280, "height": 900},
            extra_http_headers={"X-User": "alice"},
        )
        page = context.new_page()
        catalog = CatalogPage(page)
        admin = AdminBooksPage(page)

        def case_01():
            catalog.open()
            expect(catalog.cards()).to_have_count(3)
            expect(page.locator("h1")).to_contain_text("Каталог")
            return page

        run_case("TC-01", "Каталог доступен авторизованному пользователю", "FR-01", case_01)

        def case_05():
            catalog.open()
            before = catalog.cards().first.locator(".card-title").inner_text()
            page.locator("#book-list .pagination a.page-link").nth(1).click()
            page.wait_for_load_state("networkidle")
            page.wait_for_timeout(500)
            expect(page.locator("#book-list .pagination .active")).to_have_text("2")
            after = catalog.cards().first.locator(".card-title").inner_text()
            assert before != after, "pagination did not change cards"
            return page

        run_case("TC-05", "Переход на вторую страницу каталога", "FR-02", case_05)

        def case_07():
            catalog.open()
            page.locator(".dropdown.mb-3 .dropdown-toggle").click()
            page.locator(".dropdown.mb-3 .dropdown-item", has_text="Фантастика").click()
            page.wait_for_load_state("networkidle")
            expect(page).to_have_url(re.compile(r"/Catalog/fantasy"))
            expect(catalog.cards()).to_have_count(3)
            return page

        run_case("TC-07", "Фильтрация каталога по категории", "FR-03", case_07)

        def case_08():
            catalog.open(category="empty")
            expect(page.locator(".alert-warning")).to_contain_text("Книги не найдены")
            return page

        run_case("TC-08", "Пустой список книг в категории", "FR-03", case_08)

        def case_10():
            catalog.open()
            first = catalog.cards().first
            expect(first.locator(".card-title")).not_to_have_text("")
            expect(first.locator(".card-text").first).to_contain_text("Автор")
            expect(first.locator("img")).to_be_visible()
            width = first.locator("img").evaluate("img => img.naturalWidth")
            assert width > 0, "image was not loaded"
            return page

        run_case("TC-10", "Карточка книги содержит поля и изображение", "FR-05", case_10)

        def case_11():
            catalog.open(page_no=6)
            longest = max(
                [catalog.cards().nth(i) for i in range(catalog.cards().count())],
                key=lambda card: len(card.locator(".card-title").inner_text()),
            )
            title = longest.locator(".card-title").inner_text()
            assert len(title) > 50, "long title was not found"
            card_box = longest.bounding_box()
            title_box = longest.locator(".card-title").bounding_box()
            assert title_box["x"] + title_box["width"] <= card_box["x"] + card_box["width"] + 2
            return page

        run_case("TC-11", "Длинные строки не ломают сетку карточки", "FR-05, NFR-06", case_11)

        def case_12():
            catalog.open()
            catalog.add_first()
            expect(page.locator("#cartDropdown")).to_contain_text("(1)")
            return page

        run_case("TC-12", "Добавление книги в корзину", "FR-06", case_12)

        def case_13():
            catalog.open()
            catalog.add_first()
            catalog.add_first()
            expect(page.locator("#cartDropdown")).to_contain_text("(2)")
            return page

        run_case("TC-13", "Повторное добавление увеличивает количество", "FR-06", case_13)

        def case_14():
            catalog.open()
            catalog.add_first()
            catalog.remove_first()
            expect(page.locator("#cartDropdown")).to_contain_text("(0)")
            return page

        run_case("TC-14", "Удаление позиции из корзины", "FR-07", case_14)

        def case_15():
            catalog.open()
            catalog.add_first()
            catalog.page.goto(f"{BASE_URL}/Catalog", wait_until="networkidle")
            catalog.add_first()
            catalog.clear_cart()
            expect(page.locator("#cartDropdown")).to_contain_text("(0)")
            return page

        run_case("TC-15", "Очистка корзины", "FR-07", case_15)

        def case_16():
            catalog.open()
            catalog.add_first()
            expect(page.locator("#cartDropdown")).not_to_contain_text("$0.00")
            return page

        run_case("TC-16", "Итоговая сумма корзины пересчитывается", "FR-08", case_16)

        def case_17():
            admin.open()
            expect(admin.rows()).to_have_count(3)
            expect(page.locator("table")).to_be_visible()
            return page

        run_case("TC-17", "Административный список книг", "FR-09", case_17)

        created_name = f"UI test book {int(time.time())}"

        def case_18():
            admin.open_create()
            admin.fill_book(created_name)
            admin.submit()
            expect(page).to_have_url(re.compile(r"/Admin/Books(\\?.*)?$"))
            book = find_book_api(created_name)
            assert book is not None, "created book not found through API"
            return page

        run_case("TC-18", "Создание книги через админку", "FR-10", case_18)
        created = find_book_api(created_name)
        if created:
            delete_book_api(created["id"])

        def case_19():
            admin.open_create()
            admin.page.locator('main form button[type="submit"]').first.click()
            page.wait_for_timeout(700)
            has_error = page.locator(".field-validation-error, .validation-summary-errors").count() > 0
            assert has_error or "/Create" in page.url, "no validation error shown"
            return page

        run_case("TC-19", "Создание книги с пустыми полями отклоняется", "FR-10", case_19)

        edit_name = f"UI edit book {int(time.time())}"
        edit_id = create_book_api(edit_name)
        updated_name = edit_name + " updated"

        def case_20():
            admin.open_edit(edit_id)
            admin.page.fill('input[name="Book.Name"]', updated_name)
            admin.submit()
            book = find_book_api(updated_name)
            assert book is not None, "updated book not found through API"
            return page

        run_case("TC-20", "Редактирование книги через админку", "FR-11", case_20)
        delete_book_api(edit_id)

        delete_name = f"UI delete book {int(time.time())}"
        delete_id = create_book_api(delete_name)

        def case_21():
            admin.open_delete(delete_id)
            page.locator('main form button[type="submit"]').first.click()
            page.wait_for_load_state("networkidle")
            assert find_book_api(delete_name) is None, "book still exists after delete"
            return page

        run_case("TC-21", "Удаление книги через админку", "FR-12", case_21)

        def case_31():
            user_context = browser.new_context(
                viewport={"width": 1280, "height": 900},
                extra_http_headers={"X-User": "bob", "X-Role": "user"},
            )
            user_page = user_context.new_page()
            response = user_page.goto(f"{BASE_URL}/Admin/Books", wait_until="networkidle")
            assert response is not None and response.status == 403, f"status {response.status if response else 'none'}"
            user_context.close()
            return page

        run_case("TC-31", "Пользователь без роли не попадает в админку", "FR-20", case_31)

        browser.close()

    summary = {
        "total": len(results),
        "passed": sum(1 for item in results if item["passed"]),
        "failed": sum(1 for item in results if not item["passed"]),
        "results": results,
    }
    summary["passRate"] = round(summary["passed"] / summary["total"] * 100, 2)
    (Path("Docs/Materials/Evidence/Lab3")).mkdir(parents=True, exist_ok=True)
    (Path("Docs/Materials/Evidence/Lab3") / "ui-results.json").write_text(
        json.dumps(summary, ensure_ascii=False, indent=2), encoding="utf-8"
    )
    print(json.dumps({"total": summary["total"], "passed": summary["passed"], "failed": summary["failed"]}, ensure_ascii=False))


if __name__ == "__main__":
    main()
