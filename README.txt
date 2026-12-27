АРЕНА ГЕРОЕВ — сборка APK на GitHub Actions (без Unity!)

Как получить готовый файл .apk за 3 простых шага:

1. ЗАГРУЗИТЕ ПРОЕКТ НА GITHUB
   - Распакуйте архив CSharpArenaGame.zip на компьютере.
   - Создайте новый репозиторий на GitHub (например, arena-game).
   - Загрузите все файлы из папки CSharpArenaGame в корень репозитория
     (важно, чтобы папка .github/workflows/build-apk.yml тоже загрузилась!).
   - Можно сделать через Git:
       git init
       git add .
       git commit -m "Initial commit"
       git branch -M main
       git remote add origin https://github.com/ВАШ_ЛОГИН/arena-game.git
       git push -u origin main

2. ОТКРОЙТЕ ВКЛАДКУ ACTIONS
   - Перейдите в вашем репозитории на GitHub во вкладку «Actions».
   - Сборка «Build Android APK» запустится автоматически после push
     (или нажмите «Run workflow» вручную).
   - Подождите примерно 2–4 минуты, пока рядом с задачей появится зелёная галочка.

3. СКАЧАЙТЕ И УСТАНОВИТЕ .APK НА ТЕЛЕФОН
   - Откройте завершённую сборку.
   - Внизу в разделе «Artifacts» нажмите «CSharpArenaGame-APK» и скачайте ZIP-архив.
   - Распакуйте его, скопируйте файл .apk на Android-телефон и откройте для установки
     (при необходимости разрешите установку из неизвестных источников).

Приятной игры!
