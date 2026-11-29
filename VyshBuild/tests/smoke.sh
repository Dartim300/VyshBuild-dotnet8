#!/usr/bin/env bash
# Запуск из корня проекта после docker compose up. Нужны curl и jq.
set -euo pipefail
base=http://localhost:8080
assignment="smoke-$(date +%s)-$$"
submit() {
    curl -fsS -F 'student=Smoke' -F "assignment=$assignment" -F "file=@examples/$1.zip" "$base/submissions"
}
green=$(submit green)
id=$(jq -er '.submission.id' <<< "$green")
jq -e '.success == true' <<< "$green" >/dev/null
submit red | jq -e '.success == false' >/dev/null
curl -fsS "$base/reports/$id" | jq -e --arg id "$id" '.submission.id == $id' >/dev/null
curl -fsS "$base/reports/$id/card" | grep 'Проверка пройдена' >/dev/null
curl -fsS -X POST "$base/submissions/$id/retry" | jq -e --argjson old "$green" '. == $old' >/dev/null
curl -fsS "$base/assignments/$assignment/reports" | jq -e '.total == 2 and .passed == 1 and .failed == 1' >/dev/null
echo 'OK: сдачи, отчёт, карточка, повтор, сводка'
