<h1 align="center">Змейка слов</h1>

<p align="center">
  <strong>Словесная игра для Android на четырёх языках</strong><br>
  Веди змейку от буквы к букве. Чем длиннее слово, тем меньше места для поворота.
</p>

<p align="center">
  <a href="https://greedval-us.github.io/Snake/">Страница игры</a> ·
  <a href="#первая-партия">Первая партия</a> ·
  <a href="#запуск-в-unity">Запуск в Unity</a> ·
  <a href="#сборка-для-android">Сборка для Android</a> ·
  <a href="#проверки">Проверки</a>
</p>

<p align="center">
  <img src="docs/images/menu.png" width="31%" alt="Змейка слов. Главное меню с мятной змейкой">
  <img src="docs/images/classic.png" width="31%" alt="Классика. На поле нужно собрать Б, Е и Г в этом порядке">
  <img src="docs/images/campaign.png" width="31%" alt="Кампания цитат. Открыт шестой уровень с цитатой Александра Пушкина">
</p>

## Первая партия

Нажми **«Играть»** и посмотри на слово над полем. Змейка ждёт твоей
команды. На среднем снимке нужно собрать **Б → Е → Г**. Прямой путь
влево перекрывает хвост. Сначала поднимись на две клетки, затем поверни
к левому краю и подойди к «Б» снизу.

**Классика.** За каждую верную букву получаешь 10 очков. Первое слово
добавит ещё 100, второе подряд — 200, третье — 300. Ошибка сбрасывает
серию и прогресс текущего слова, а змейка всё равно растёт. Длина слов
увеличивается с трёх букв до восьми. В словарях для русского языка 659 слов, для английского — 943, для испанского — 161, для бразильского португальского — 176.

**Кампания цитат.** На первом уровне собери «А», «СУДЬИ», «КТО».
Здесь неверная буква оставляет собранную часть слова на месте.
За прохождение без ошибок получишь три звезды, с одной или двумя ошибками —
две. Всего в [кампании](docs/QUOTE_SOURCES_V10.md) 60 уровней и 180 звёзд.
В настройках выбери русский, английский, испанский или бразильский португальский. При смене языка прогресс сохраняется.

| Действие | На телефоне | В редакторе |
| --- | --- | --- |
| Повернуть | Экранные стрелки или свайп | Стрелки, WASD или мышь |
| Ускориться вдвое | Удерживай стрелку или палец на поле в режиме свайпов | Удерживай клавишу направления |
| Пауза | Кнопка паузы | Esc |

## Запуск в Unity

1. В Unity Hub добавь корневую папку проекта и выбери [Unity 6000.5.7f1](ProjectSettings/ProjectVersion.txt).
2. Дождись импорта [пакетов](Packages/manifest.json) и открой [MainMenu.unity](Assets/Scenes/MainMenu.unity).
3. Выбери **Tools → Snake Words → Portrait Preview** и нажми **Play**.

Для игры в редакторе ключи и настройки Firebase не нужны.
В сборке игра стартует со сцены [Boot](Assets/Scenes/Boot.unity).

## Сборка для Android

Проект рассчитан на Android 9 и новее, ARM64, IL2CPP. Установи через Unity Hub
модуль **Android Build Support** с Android SDK & NDK Tools и OpenJDK.

1. Переключись на Android в **File → Build Profiles**.
2. Положи конфигурацию своего приложения Firebase для `com.alexgreed.snakewords`
   в `Assets/google-services.json`. Без неё [сборщик](Assets/Editor/FirebaseAndroidBuild.cs)
   остановит сборку. В проекте используются Firebase Analytics и Crashlytics.
3. Выбери **Tools → Snake Words → Build Android APK**.
   Готовый файл появится в `Builds/Android/SnakeWords.apk`.

Для AAB укажи собственный ключ в **Player Settings → Publishing Settings**,
затем выбери **Tools → Snake Words → Build Google Play App Bundle**.
Файл появится в `Builds/GooglePlay/SnakeWords.aab`. Храни ключ вне проекта.
Перед коммитом проверь, что в `ProjectSettings.asset` не осталось пути к ключу
и имени ключа.

## Проверки

- **Tools → Snake Words → Verify Project** проверяет сцены, шрифт, словарь,
  префабы и настройки игры.
- В **Window → General → Test Runner** запусти **Run All** отдельно для
  [EditMode](Assets/Tests/EditMode) и [PlayMode](Assets/Tests/PlayMode).

## Где искать код

| Что изменить | Файлы |
| --- | --- |
| Размер поля и скорость | [GameConfig](Assets/Resources/GameConfig.asset) и [режимы](Assets/Scripts/Modes/GameModeManager.cs) |
| Движение и препятствия | [Змейка](Assets/Scripts/Snake) и [сетка](Assets/Scripts/Grid) |
| Слова и переводы | [Словари](Assets/Resources/Words), [правила сбора](Assets/Scripts/Words/WordManager.cs) и [локализация](Assets/Localization) |
| Уровни и награды | [Каталог цитат](Assets/Scripts/Progression/CampaignCatalog.cs) и [прогресс](Assets/Scripts/Progression/ProgressionService.cs) |

На [странице игры](https://greedval-us.github.io/Snake/#classic) нажми **«Показать путь»**,
чтобы увидеть маршрут на поле. Локально открой [docs/index.html](docs/index.html) в браузере.
Для работы с кодом действуют [общие правила Git](https://github.com/greedval-us/.github/blob/main/CONTRIBUTING.md).
