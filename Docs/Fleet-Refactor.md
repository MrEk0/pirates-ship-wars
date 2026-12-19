# Общая сборка и конфигурация флота

19.12.2026 · Unity 6000.3.19f1 · [Как добавить тип корабля](../README.md#как-изменить-флот)

В [BattleRules](../Assets/PiratesShipWars/Configs/Rules/BattleRules.asset) список **Active Ships** задаёт порядок кораблей для обеих сторон. Изначально выбраны шлюп, фрегат и галеон. Для каждого типа есть [описание](../Assets/PiratesShipWars/Configs/Ships) и отдельный [вариант префаба](../Assets/PiratesShipWars/Prefabs/Ships). Изменять сцену при замене типа не требуется.

## Устройство матча

1. В сцене Battle сохранены камера, EventSystem и связанный BattleHUD. Объект SceneManager передаёт BattleBootstrap ссылки на BattleRules и BotWeights.
2. При каждом старте BattleRules проверяет три слота. Имя файла, подпись и характеристики копируются в неизменяемые ShipStats, ссылки на префабы остаются в слое Unity. Стороны используют общие параметры и независимые боевые состояния.
3. ShipFactory создаёт экземпляры для обеих сторон по начальному снимку. При реванше прежние объекты деактивируются и уничтожаются. Поле без запущенного матча не содержит кораблей.
4. Имя типа в отчётах берётся из имени файла ScriptableObject. Подпись в игре задаётся полем Display Name. Для различения повторяющихся типов CSV содержит идентификатор в каждом слоте. Новые серии сохраняются в `TestResults/M4/Fleets/`. Исторические результаты оставлены в прежних каталогах.

Размер флота по правилам MVP остаётся равным трём. Активный список общий для обеих сторон. Экран выбора кораблей, дополнительные боевые механики и Android-сборка в задачу не входили.

## Проверки

| Проверка | Результат |
|---|---|
| EditMode | 129 из 129, без пропусков. Проверены сборки, префабы, порядок слотов, копирование настроек, некорректный состав и игровые правила |
| Новый тип | На временной копии конфига создан «Бриг» с другими параметрами. Он занял два слота у каждой стороны. Проверены движение, урон, перестановка, независимость HP и создание экземпляров. В основном списке остались исходные корабли |
| PlayMode | 16 из 16, без пропусков. Проверены создание шести кораблей, визуальные различия, повторный запуск без дубликатов, анимации, затопление, меню и полный бой через UI |
| Game View | Проверены кириллица, размеры подписей, цвета и паруса обеих команд. Тесты проверяют переносы, выход текста за границы и наличие глифов |
| Генерация | 1 000 карт, 974 уникальные, без переходов на резервную карту |
| Сопоставление с серией до рефакторинга | При штатном бюджете планировщика 90 мс в четырёх из 400 боёв ботов отличались игровые показатели. Все четыре содержали решения дольше бюджета. Ещё 160 сравнений тактик совпали |

Для проверки влияния ограничения времени проведён отдельный прогон в Editor с бюджетом 2 000 мс на решение. В игре сохранены 90 мс. По всем 560 матчам совпали все прежние поля CSV, кроме времени вычислений, после сопоставления названий типов с номерами слотов. Основная и контрольная серии воспроизвели 52 415 команд, сравнение тактик — 19 347. При обычном бюджете время расчёта на 95-м процентиле в двух сериях составило 1,14 и 1,11 мс, максимум достиг 244,8 мс. Воспроизводимость при задержках Editor ограничена временем на поиск хода.

В `TestResults/FleetRefactor/` сохранены отчёты EditMode.xml, PlayMode.xml и Reference.xml. Каталог Reference содержит CSV дополнительного прогона. Локальные результаты исключены из Git.

## Изменённые файлы

Пути приведены относительно [Assets/PiratesShipWars](../Assets/PiratesShipWars). Созданные, перемещённые и удалённые ассеты сопровождаются соответствующими изменениями `.meta`.

| Область | Файлы |
|---|---|
| Сборки | `Scripts/PSW.Unity.asmdef` перенесён из Unity с сохранением GUID. Удалены локальные asmdef и AssemblyInfo.cs из AI, Application и Domain. Обновлены PSW.Editor, PSW.Tests.EditMode и PSW.Tests.PlayMode |
| Конфигурация и сцена | `Configs/Rules/BattleRules.asset`, `Configs/Ships/{Sloop,Frigate,Galleon}.asset`, `Prefabs/Ships/{Sloop,Frigate,Galleon}.prefab`, `Prefabs/UI/{BattleBoard,BattleHUD}.prefab`, `Scenes/Battle.unity` |
| Scripts/Domain и AI | AttackValues, BattleConfig, Board, CombatRules, CommandProcessor, MapValidator, MatchState, MoveMap, ShipSnapshot, ShipStats, FiringDistances. Перечисление ShipClass удалено |
| Scripts/Unity | BattleSceneManager, ShipDefinition, ShipFactory, BattleBootstrap, BattleRulesAsset, BattleBoardView, BattleOcean, BattlePlayback, BattleDialogs, BattleHud, FleetQueue, ShipView, SceneNavigationButton, MatchMetrics, PlaytestSeries |
| Тесты | AssemblyBoundaryTests, BattleConfigTests, BattleFixture, BotPlannerTests, PairedMatchTests, ProjectSetupTests, VisualStateTests, BattleViewTests |
| Документация от корня проекта | AGENTS.md, README.md, Docs/Fleet-Refactor.md |

Игровой код собран в PSW.Unity. Пространства имён Domain, Application и AI сохранены. Отсутствие прямых обращений к Unity в этих папках проверяется тестом исходного кода. Прежнего ограничения на уровне отдельных сборок больше нет.
