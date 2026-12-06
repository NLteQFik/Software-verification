import json
import os
import time
from datetime import datetime, timezone
from pathlib import Path

import requests

BASE_URL = "http://127.0.0.1:7010"
EVIDENCE = Path("Docs/Evidence/Lab3")
EVIDENCE.mkdir(parents=True, exist_ok=True)

results = []


def login(username: str, password: str = "password"):
    response = requests.post(
        f"{BASE_URL}/api/test-auth/login",
        json={"username": username, "password": password},
        timeout=10,
    )
    response.raise_for_status()
    return response.json()["token"]


def record(case_id, title, requirement, method, path, expected, response, extra_ok=True, note=""):
    actual = response.status_code
    passed = actual == expected and extra_ok
    results.append(
        {
            "id": case_id,
            "title": title,
            "requirement": requirement,
            "method": method,
            "path": path,
            "expectedStatus": expected,
            "actualStatus": actual,
            "passed": passed,
            "note": note,
            "responsePreview": response.text[:700],
            "elapsedMs": round(response.elapsed.total_seconds() * 1000, 2),
        }
    )
    print(f"{case_id:7} {passed and 'PASS' or 'FAIL'}  {method:6} {path} -> {actual}")


def create_book(session, name):
    payload = {
        "Name": name,
        "Author": "API test",
        "Description": "Created by Lab3 API test",
        "Price": 12.34,
        "CategoryId": 1,
    }
    return session.post(
        f"{BASE_URL}/api/books",
        files={"book": (None, json.dumps(payload))},
        timeout=15,
    )


def main():
    admin = login("admin")
    user = login("user")
    session = requests.Session()
    session.headers.update({"Authorization": f"Bearer {admin}"})
    anonymous = requests.Session()
    user_session = requests.Session()
    user_session.headers.update({"Authorization": f"Bearer {user}"})

    # FR-01, FR-13: защита и список книг
    r = session.get(f"{BASE_URL}/api/books", params={"pageNo": 1, "pageSize": 3}, timeout=10)
    body = r.json()
    record("API-01", "Список книг с авторизацией", "FR-01, FR-13", "GET", "/api/books?pageNo=1&pageSize=3", 200, r,
           body.get("successfull") is True and len(body["data"]["items"]) == 3)

    r = anonymous.get(f"{BASE_URL}/api/books", timeout=10)
    record("API-02", "Список книг без авторизации", "FR-01", "GET", "/api/books", 401, r)

    r = session.get(f"{BASE_URL}/api/books/fantasy", params={"pageSize": 20}, timeout=10)
    body = r.json()
    record("API-03", "Фильтр по категории fantasy", "FR-03", "GET", "/api/books/fantasy", 200, r,
           len(body["data"]["items"]) > 0 and all(b["categoryId"] == 1 for b in body["data"]["items"]))

    r = session.get(f"{BASE_URL}/api/books", params={"pageSize": 100}, timeout=10)
    body = r.json()
    record("API-04", "Ограничение pageSize = 20", "FR-13", "GET", "/api/books?pageSize=100", 200, r,
           len(body["data"]["items"]) <= 20)

    r = session.get(f"{BASE_URL}/api/books", params={"pageSize": 0}, timeout=10)
    body = r.json()
    record("API-05", "Граница pageSize = 0", "FR-13", "GET", "/api/books?pageSize=0", 200, r,
           len(body["data"]["items"]) == 1)

    r = session.get(f"{BASE_URL}/api/books", params={"pageNo": 999}, timeout=10)
    body = r.json()
    record("API-06", "Выход за последнюю страницу", "FR-13", "GET", "/api/books?pageNo=999", 404, r,
           False,
           "Ожидался 404/400 по REST, фактически 200 successfull=false (ISSUE-007)")

    # FR-14
    r = session.get(f"{BASE_URL}/api/books/1", timeout=10)
    record("API-07", "Книга по Id", "FR-14", "GET", "/api/books/1", 200, r, r.json().get("id") == 1)

    r = session.get(f"{BASE_URL}/api/books/999999", timeout=10)
    record("API-08", "Несуществующая книга", "FR-14", "GET", "/api/books/999999", 404, r)

    # FR-15
    created_name = f"API test book {int(time.time())}"
    r = create_book(session, created_name)
    created_id = r.json().get("id") if r.status_code == 201 else None
    record("API-09", "Создание книги", "FR-15", "POST", "/api/books", 201, r,
           r.status_code == 201 and r.json().get("name") == created_name)

    r = session.get(f"{BASE_URL}/api/books/{created_id}", timeout=10)
    record("API-10", "Чтение созданной книги", "FR-14", "GET", f"/api/books/{created_id}", 200, r,
           r.json().get("name") == created_name)

    update_payload = {
        "Id": created_id,
        "Name": "Updated API test book",
        "Author": "API test",
        "Description": "Updated by Lab3",
        "Price": 99.99,
        "CategoryId": 1,
    }
    r = session.put(
        f"{BASE_URL}/api/books/{created_id}",
        files={"book": (None, json.dumps(update_payload))},
        timeout=15,
    )
    record("API-11", "Обновление книги", "FR-16", "PUT", f"/api/books/{created_id}", 204, r)

    r = session.get(f"{BASE_URL}/api/books/{created_id}", timeout=10)
    record("API-12", "Чтение обновлённой книги", "FR-16", "GET", f"/api/books/{created_id}", 200, r,
           r.json().get("name") == "Updated API test book")

    invalid_payload = {
        "Name": "",
        "Author": "",
        "Description": "",
        "Price": 0,
        "CategoryId": 999,
    }
    r = session.post(
        f"{BASE_URL}/api/books",
        files={"book": (None, json.dumps(invalid_payload))},
        timeout=15,
    )
    record("API-13", "Создание книги с невалидными данными", "FR-15", "POST", "/api/books", 400, r)

    r = session.put(
        f"{BASE_URL}/api/books/999999",
        files={"book": (None, json.dumps(update_payload))},
        timeout=15,
    )
    record("API-14", "Обновление несуществующей книги", "FR-16", "PUT", "/api/books/999999", 404, r)

    r = session.delete(f"{BASE_URL}/api/books/{created_id}", timeout=10)
    record("API-15", "Удаление книги", "FR-17", "DELETE", f"/api/books/{created_id}", 204, r)

    r = session.get(f"{BASE_URL}/api/books/{created_id}", timeout=10)
    record("API-16", "Чтение удалённой книги", "FR-17", "GET", f"/api/books/{created_id}", 404, r)

    r = session.delete(f"{BASE_URL}/api/books/999999", timeout=10)
    record("API-17", "Повторное удаление книги", "FR-17", "DELETE", "/api/books/999999", 404, r)

    # FR-20: роли
    r = user_session.post(
        f"{BASE_URL}/api/books",
        files={"book": (None, json.dumps({"Name": "Forbidden", "Author": "User", "Description": "Forbidden", "Price": 1, "CategoryId": 1}))},
        timeout=15,
    )
    record("API-18", "Создание книги пользователем без прав", "FR-20", "POST", "/api/books", 403, r)

    r = anonymous.post(
        f"{BASE_URL}/api/books",
        files={"book": (None, json.dumps({"Name": "Anon", "Author": "Anon", "Description": "Anon", "Price": 1, "CategoryId": 1}))},
        timeout=15,
    )
    record("API-19", "Создание книги без авторизации", "FR-20", "POST", "/api/books", 401, r)

    # FR-18: категории
    r = session.get(f"{BASE_URL}/api/categories", timeout=10)
    record("API-20", "Список категорий", "FR-18", "GET", "/api/categories", 200, r,
           isinstance(r.json(), list) and len(r.json()) >= 7)

    category_name = f"API category {int(time.time())}"
    r = session.post(
        f"{BASE_URL}/api/categories",
        json={"Name": category_name, "NormalizedName": f"api-category-{int(time.time())}"},
        timeout=10,
    )
    category_id = r.json().get("id") if r.status_code == 201 else None
    record("API-21", "Создание категории", "FR-18", "POST", "/api/categories", 201, r,
           r.status_code == 201 and r.json().get("name") == category_name)

    r = session.get(f"{BASE_URL}/api/categories/{category_id}", timeout=10)
    record("API-22", "Категория по Id", "FR-18", "GET", f"/api/categories/{category_id}", 200, r)

    r = session.put(
        f"{BASE_URL}/api/categories/{category_id}",
        json={"Id": category_id, "Name": "Updated API category", "NormalizedName": "updated-api-category"},
        timeout=10,
    )
    record("API-23", "Обновление категории", "FR-18", "PUT", f"/api/categories/{category_id}", 204, r)

    r = session.delete(f"{BASE_URL}/api/categories/{category_id}", timeout=10)
    record("API-24", "Удаление категории", "FR-18", "DELETE", f"/api/categories/{category_id}", 204, r)

    r = session.get(f"{BASE_URL}/api/categories/{category_id}", timeout=10)
    record("API-25", "Несуществующая категория", "FR-18", "GET", f"/api/categories/{category_id}", 404, r)

    # FR-16 / ISSUE-008: пустое описание при PUT
    r = session.put(
        f"{BASE_URL}/api/books/1",
        files={"book": (None, json.dumps({"Id": 1, "Name": "1984", "Author": "Джордж Оруэлл", "Description": "", "Price": 15.99, "CategoryId": 1}))},
        timeout=15,
    )
    record("API-26", "PUT с пустым Description", "FR-16", "PUT", "/api/books/1", 400, r,
           False, "Фактически 204: описание не валидируется (ISSUE-008)")

    # NFR-03 / ISSUE-004: файл с расширением .jpg, но не изображение
    fake_image = ("fake.jpg", b"this is not an image", "image/jpeg")
    r = session.post(
        f"{BASE_URL}/api/books",
        files={
            "book": (None, json.dumps({"Name": "Fake image book", "Author": "Test", "Description": "Fake", "Price": 1, "CategoryId": 1})),
            "file": fake_image,
        },
        timeout=15,
    )
    fake_id = r.json().get("id") if r.status_code == 201 else None
    record("API-27", "Файл .jpg с текстовым содержимым", "NFR-03", "POST", "/api/books", 400, r,
           False, "Фактически 201: проверяется только расширение (ISSUE-004)")
    if fake_id:
        session.delete(f"{BASE_URL}/api/books/{fake_id}", timeout=10)

    r = session.get(f"{BASE_URL}/api/does-not-exist", timeout=10)
    record("API-28", "Несуществующий endpoint", "NFR-04", "GET", "/api/does-not-exist", 404, r)

    # NFR-09 / ISSUE-003: удаление категории с книгами не должно удалять книги
    category_name = f"Cascade category {int(time.time())}"
    r = session.post(
        f"{BASE_URL}/api/categories",
        json={"Name": category_name, "NormalizedName": f"cascade-{int(time.time())}"},
        timeout=10,
    )
    cascade_category_id = r.json().get("id") if r.status_code == 201 else None
    r = session.post(
        f"{BASE_URL}/api/books",
        files={"book": (None, json.dumps({"Name": "Cascade book", "Author": "Test", "Description": "Cascade", "Price": 1, "CategoryId": cascade_category_id}))},
        timeout=15,
    )
    cascade_book_id = r.json().get("id") if r.status_code == 201 else None
    r = session.delete(f"{BASE_URL}/api/categories/{cascade_category_id}", timeout=10)
    record("API-29", "Удаление категории с книгами", "NFR-09", "DELETE", f"/api/categories/{cascade_category_id}", 409, r,
           False, "Фактически 204 и каскадное удаление книг (ISSUE-003)")
    if cascade_book_id:
        r = session.get(f"{BASE_URL}/api/books/{cascade_book_id}", timeout=10)
        record("API-30", "Книга удалена вместе с категорией", "NFR-09", "GET", f"/api/books/{cascade_book_id}", 200, r,
               False, "Фактически 404: книга удалена каскадом (ISSUE-003)")

    passed = sum(1 for item in results if item["passed"])
    summary = {
        "generatedAt": datetime.now(timezone.utc).isoformat(),
        "baseUrl": BASE_URL,
        "total": len(results),
        "passed": passed,
        "failed": len(results) - passed,
        "passRate": round(passed / len(results) * 100, 2),
        "results": results,
    }
    (EVIDENCE / "api-results.json").write_text(
        json.dumps(summary, ensure_ascii=False, indent=2), encoding="utf-8"
    )
    render_html(summary)
    print(f"\nTOTAL {summary['total']}, PASS {summary['passed']}, FAIL {summary['failed']}, RATE {summary['passRate']}%")


def render_html(summary):
    rows = []
    for item in summary["results"]:
        status = "PASS" if item["passed"] else "FAIL"
        css = "pass" if item["passed"] else "fail"
        rows.append(
            f"<tr class='{css}'><td>{item['id']}</td><td>{item['title']}</td>"
            f"<td>{item['requirement']}</td><td>{item['method']} {item['path']}</td>"
            f"<td>{item['expectedStatus']}</td><td>{item['actualStatus']}</td>"
            f"<td>{status}</td><td><code>{item['responsePreview'][:250]}</code></td>"
            f"<td>{item['note']}</td></tr>"
        )

    html = f"""<!doctype html>
<html lang="ru"><head><meta charset="utf-8"><title>API test report — Lab 3</title>
<style>
body {{ font-family: Arial, sans-serif; margin: 24px; }}
table {{ border-collapse: collapse; width: 100%; font-size: 13px; }}
th, td {{ border: 1px solid #ccc; padding: 6px; vertical-align: top; }}
th {{ background: #eee; }}
tr.pass td:nth-child(7) {{ color: #0a7a2f; font-weight: bold; }}
tr.fail td:nth-child(7) {{ color: #b00020; font-weight: bold; }}
code {{ white-space: pre-wrap; word-break: break-word; }}
</style></head><body>
<h1>API test report — Lab 3</h1>
<p>Generated: {summary['generatedAt']}<br>Base URL: {summary['baseUrl']}<br>
Total: {summary['total']}, passed: {summary['passed']}, failed: {summary['failed']},
pass rate: {summary['passRate']}%</p>
<table><thead><tr><th>ID</th><th>Test</th><th>Requirement</th><th>Request</th>
<th>Expected</th><th>Actual</th><th>Status</th><th>Response preview</th><th>Note</th></tr></thead>
<tbody>{''.join(rows)}</tbody></table></body></html>"""
    (EVIDENCE / "api-report.html").write_text(html, encoding="utf-8")


if __name__ == "__main__":
    main()
