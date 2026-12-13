# M0. Подготовка проекта

**12.12.2026. Реализация готова к приёмке.** В Unity 6000.3.19f1 можно открыть MainMenu, перейти в Battle, вернуться и повторить маршрут. Инструкция приведена в [README](../README.md). Пустая сцена Battle соответствует [плану M0](MVP-Plan.md). Игровые правила и бот в этот этап не входят.

## Проверки в Editor

| Проверка | Результат |
| --- | --- |
| Компиляция | Unity собрала все семь сборок. В конце прогона в Console 0 предупреждений и 0 ошибок. |
| EditMode | 8 из 8. Три проверки загрузки сборок без ссылок на UnityEngine и UnityEditor, четыре проверки зависимостей между игровыми сборками, одна проверка порядка сцен. |
| PlayMode | 1 из 1. Два цикла MainMenu → Battle → MainMenu. Проверены доступность кнопки через UI, единственный EventSystem с Input System, блокировка повторного нажатия и выгрузка предыдущей сцены. Повторный запуск также прошёл. |
| Мышь в Game View | Обе кнопки сработали. Кириллица отображается. После остановки Play Mode снова открыта MainMenu. |
| Графика | Оба профиля URP ссылаются на Renderer2D. В Editor загружаются спрайты `ship (1).png` размером 66 × 113 и `tile_01.png` размером 64 × 64. Оба используют 64 PPU. |
| Зависимости и данные | Версии пакетов, входные действия, исходные PNG и SampleScene сохранены без изменений. Для Domain, Application и AI включены No Engine References. |

Отчёты первого прогона проверены в `TestResults/M0-EditMode.xml` и `TestResults/M0-PlayMode.xml`. Файлы локальные. Для повторной проверки используйте Test Runner и при необходимости **Export Results**. При старте открытого Editor в журнале были сообщения об ошибке соединения клиента лицензирования. Они не помешали компиляции и тестам. Отдельный пакетный запуск на той же папке завершился до компиляции из-за открытого проекта. Все результаты получены в уже открытом Editor.

## Изменённые и новые файлы

Пути к игровым файлам приведены относительно [Assets/PiratesShipWars](../Assets/PiratesShipWars). Включены парные файлы `.meta` и метаданные каталогов.

| Путь | Назначение |
| --- | --- |
| `Scenes/MainMenu.unity`, `Scenes/Battle.unity` | Две сцены с ортографическими камерами, uGUI и Input System. |
| `Scripts/Domain/PSW.Domain.asmdef`, `Scripts/Application/PSW.Application.asmdef`, `Scripts/AI/PSW.AI.asmdef` | Границы чистого C#. В каждом каталоге добавлен `AssemblyInfo.cs`, чтобы Unity компилировала сборку до появления игровых типов. |
| `Scripts/Unity/PSW.Unity.asmdef`, `Scripts/Unity/SceneNavigationButton.cs` | Кнопки переключают сцены асинхронно и блокируются после первого подтверждения. |
| `Scripts/Editor/PSW.Editor.asmdef`, `Scripts/Editor/ProjectScenes.cs` | Открытие сцен из меню Editor с проверкой несохранённых правок. |
| `Tests/EditMode/PSW.Tests.EditMode.asmdef`, `AssemblyBoundaryTests.cs`, `ProjectSetupTests.cs` | Изоляция сборок и порядок сцен. |
| `Tests/PlayMode/PSW.Tests.PlayMode.asmdef`, `SceneNavigationTests.cs` | Интеграционная проверка повторного входа. |
| `Art/{Animations,Atlases,Materials,Shaders}`, `Configs/{AI,Map,Rules,Ships,Visuals}`, `Prefabs/{Map,Ships,UI,VFX}` | Структура из TDD §02. Файлы `.gitkeep` сохраняют пустые папки в Git. |

В корне проекта добавлены `.editorconfig` и `README.md`. В `ProjectSettings/EditorBuildSettings.asset` изменён список сцен. Unity создала `ProjectSettings/SceneTemplateSettings.json`. В `Docs/MVP-Plan.md` отмечено утверждение плана. Этот отчёт находится в `Docs/M0-Report.md`.

## Ограничения и решения перед M1

- Для прототипа выбран встроенный шрифт LegacyRuntime с поддержкой русских надписей. Ресурсы TextMeshPro не импортировались. Настройки остальных 196 текстур сохранены для M3.
- Android Build Support для установленной версии отсутствует. APK, сенсорный ввод, поведение на устройстве и чистый импорт в отдельной копии не проверялись.
- Перед реализацией M1 предлагается согласовать поиск пути в порядке север → восток → юг → запад, целочисленную проверку пересечений, раздельные потоки случайных чисел по TDD §07 и диагностическое воспроизведение по §26. Поведение бота после потопления цели остаётся вопросом M2.
