import json
from datetime import datetime, timezone
from pathlib import Path

import requests

BASE_URL = "http://127.0.0.1:7010"
EVIDENCE = Path("Docs/Evidence/Lab4")
EVIDENCE.mkdir(parents=True, exist_ok=True)
results = []


def login(username):
    response = requests.post(
        f"{BASE_URL}/api/test-auth/login",
        json={"username": username, "password": "password"},
        timeout=10,
    )
    response.raise_for_status()
    return response.json()["token"]


def add(case_id, title, requirement, expected_status, response, extra_ok=True, note=""):
    text = response.text
    leaks = [
        token for token in ["Exception", "SQLite", "Sqlite", "SQL", "D:\\", "   at "]
        if token in text
    ]
    passed = response.status_code == expected_status and extra_ok and not leaks
    results.append(
        {
            "id": case_id,
            "title": title,
            "requirement": requirement,
            "expectedStatus": expected_status,
            "actualStatus": response.status_code,
            "passed": passed,
            "leaks": leaks,
            "note": note,
            "responsePreview": text[:500],
        }
    )
    print(f"{case_id} {'PASS' if passed else 'FAIL'} {response.status_code} {title}")


def main():
    admin = login("admin")
    user = login("user")
    admin_headers = {"Authorization": f"Bearer {admin}"}
    user_headers = {"Authorization": f"Bearer {user}"}

    # Доступ в авторизованную зону без авторизации
    r = requests.get(f"{BASE_URL}/Admin/Books", allow_redirects=False, timeout=10)
    add("SEC-01", "Админка без авторизации", "FR-20, NFR-02", 401, r)

    r = requests.get(
        f"{BASE_URL}/Admin/Books",
        headers={"X-User": "bob", "X-Role": "user"},
        allow_redirects=False,
        timeout=10,
    )
    add("SEC-02", "Админка пользователем без роли", "FR-20, NFR-02", 403, r)

    r = requests.get(
        f"{BASE_URL}/Admin/Books",
        headers={"X-User": "admin"},
        allow_redirects=False,
        timeout=10,
    )
    add("SEC-03", "Админка администратором", "FR-20", 200, r)

    # IDOR: изменение чужой книги пользователем без прав
    r = requests.put(
        f"{BASE_URL}/api/books/2",
        headers=user_headers,
        files={"book": (None, json.dumps({"Id": 2, "Name": "Hacked", "Author": "A", "Description": "D", "Price": 1, "CategoryId": 1}))},
        timeout=15,
    )
    add("SEC-04", "IDOR: пользователь меняет книгу id=2", "FR-20, NFR-02", 403, r)

    r = requests.get(f"{BASE_URL}/api/books/2", headers=admin_headers, timeout=10)
    add("SEC-05", "Книга id=2 не изменена после IDOR-попытки", "NFR-04", 200, r,
        extra_ok=r.json().get("name") != "Hacked")

    r = requests.delete(f"{BASE_URL}/api/books/2", headers=user_headers, timeout=10)
    add("SEC-06", "IDOR: пользователь удаляет книгу id=2", "FR-20, NFR-02", 403, r)

    r = requests.get(f"{BASE_URL}/api/books/2", headers=admin_headers, timeout=10)
    add("SEC-07", "Книга id=2 существует после попытки удаления", "NFR-04", 200, r)

    # Ошибки не должны раскрывать внутренности
    r = requests.post(
        f"{BASE_URL}/api/books",
        headers=admin_headers,
        files={"book": (None, "{ broken json")},
        timeout=15,
    )
    add("SEC-08", "Битый JSON в создании книги", "NFR-04", 400, r)

    r = requests.get(f"{BASE_URL}/api/books/999999", headers=admin_headers, timeout=10)
    add("SEC-09", "404 без стека вызовов", "NFR-04", 404, r)

    r = requests.get(f"{BASE_URL}/api/does-not-exist", headers=admin_headers, timeout=10)
    add("SEC-10", "Несуществующий endpoint без стека", "NFR-04", 404, r)

    r = requests.get(
        f"{BASE_URL}/api/books/fantasy%27%20OR%201%3D1%20--",
        headers=admin_headers,
        timeout=10,
    )
    add("SEC-11", "SQL-подобный ввод в фильтре категории", "NFR-04", 404, r)

    r = requests.get(f"{BASE_URL}/api/categories/999999", headers=admin_headers, timeout=10)
    add("SEC-12", "404 категории без внутренних путей", "NFR-04", 404, r)

    # Проверка логирования: запрос с 404 должен попасть в лог TestHost
    r = requests.get(f"{BASE_URL}/missing-for-log-check", timeout=10)
    add("SEC-13", "404 для проверки логирования", "NFR-08", 404, r)

    summary = {
        "generatedAt": datetime.now(timezone.utc).isoformat(),
        "total": len(results),
        "passed": sum(1 for item in results if item["passed"]),
        "failed": sum(1 for item in results if not item["passed"]),
        "results": results,
    }
    (EVIDENCE / "security-results.json").write_text(
        json.dumps(summary, ensure_ascii=False, indent=2), encoding="utf-8"
    )
    print(json.dumps({"total": summary["total"], "passed": summary["passed"], "failed": summary["failed"]}, ensure_ascii=False))


if __name__ == "__main__":
    main()
