# Короткие команды запуска. Секреты берутся из .env (см. .env.example).
.PHONY: up down restart logs ps test

up: .env
	docker compose up --build -d
	@echo "Сайт: http://localhost:$$(docker compose port web 8080 | cut -d: -f2)"

down:
	docker compose down

restart: down up

logs:
	docker compose logs -f web

ps:
	docker compose ps

test:
	dotnet test AscendingDispersionGame.sln

.env:
	@echo "Нет .env: скопируйте .env.example в .env и замените заглушки." >&2
	@exit 1
