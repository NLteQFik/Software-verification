import random

from locust import HttpUser, between, task


class BookStoreUser(HttpUser):
    """Профиль покупателя: вход, просмотр каталога, карточки и категорий."""

    wait_time = between(0.5, 1.5)

    def on_start(self):
        response = self.client.post(
            "/api/test-auth/login",
            json={"username": "admin", "password": "password"},
            name="/api/test-auth/login",
        )
        response.raise_for_status()
        token = response.json()["token"]
        self.client.headers.update({"Authorization": f"Bearer {token}"})

    @task(5)
    def catalog_first_page(self):
        self.client.get(
            "/api/books",
            params={"pageNo": 1, "pageSize": 3},
            name="/api/books?pageNo=1&pageSize=3",
        )

    @task(3)
    def catalog_large_page(self):
        self.client.get(
            "/api/books",
            params={"pageNo": 1, "pageSize": 20},
            name="/api/books?pageNo=1&pageSize=20",
        )

    @task(2)
    def book_card(self):
        book_id = random.randint(1, 30)
        self.client.get(f"/api/books/{book_id}", name="/api/books/{id}")

    @task(1)
    def categories(self):
        self.client.get("/api/categories", name="/api/categories")

    @task(1)
    def filtered_books(self):
        self.client.get(
            "/api/books/fantasy",
            params={"pageSize": 20},
            name="/api/books/fantasy",
        )
