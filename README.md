# Pirates Ship Wars

Офлайн-пошаговая 2D-тактика для двух флотов на поле 12 × 7. В M3 бой против бота сопровождают анимации движения, залпа и затопления. Ручной режим M1 доступен в отладке.

## Запуск в Unity

1. Откройте корневую папку проекта в Unity **6000.3.19f1**. Версия указана в [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt). Подождите, пока завершится компиляция.
2. Выберите **Pirates Ship Wars → Open MainMenu** или откройте [MainMenu.unity](Assets/PiratesShipWars/Scenes/MainMenu.unity).
3. Нажмите **Play** в Unity, затем **Играть против бота** в Game View. В [Battle.unity](Assets/PiratesShipWars/Scenes/Battle.unity) вы управляете синими, бот — красными. Жёлтое кольцо отмечает активный корабль. Буквы Ш, Ф и Г над судами обозначают класс, число рядом показывает HP.
4. Выберите голубую клетку для движения или вражеский корабль для атаки. Подтвердите повторным нажатием или кнопкой на панели приказов. На узком экране панель находится под полем. Другой выбор заменит предыдущий. Для перестановки выберите второй корабль в верхней очереди своей стороны.
5. Без выбранной цели можно укрепиться. Кнопка **Завершить ход** передаёт управление другой стороне. Через **Пауза** можно сдаться. В конце матча выберите **Реванш** или **В меню**.

Во время хода бота можно осматривать корабли и поставить игру на паузу. При сдаче игрок проигрывает независимо от того, кто ходит. Реванш начинает новый бой с новым seed.

Шлюп, фрегат и галеон на поле различаются одним, двумя и тремя парусами. Кружок внутри клетки показывает, что после движения останется доступная атака. Пунктир ведёт по маршруту, стрелка указывает направление залпа. Щит с галочкой у скалы показывает укрытие от выбранной атаки, щит с плюсом у HP обозначает броню. При 75% HP и ниже появляются повреждения, при 30% и ниже — дым. Пока идёт действие, отсчёт времени и приказы приостановлены. Через **Отладка → Скорость x1** можно включить ускорение x6.

Последнее поле боя с ботом сохраняется локально в PlayerPrefs под ключом `PSW.LastMap`. Запись содержит seed, версию генератора, номер попытки, признак резервной карты и все 84 клетки. Восстановление хода партии после выхода в меню в MVP не предусмотрено.

В Editor кнопка **Отладка** открывает ввод seed, изменение HP и режим попаданий. Введите seed и выберите **Бой с ботом** для воспроизведения карты или **Ручной бой M1** для управления обоими флотами на фиксированной карте. При seed `7` первыми ходят синие, при `0` — красные. Новая партия сбрасывает тестовые подмены.

## Как изменить флот

Откройте [BattleRules](Assets/PiratesShipWars/Configs/Rules/BattleRules.asset) и раскройте **Active Ships**. Три слота определяют начальную очередь и расстановку обеих сторон. Один тип можно повторять. Синие и красные получают отдельные экземпляры кораблей. Изменения параметров вступают в силу со следующего матча, включая реванш.

Чтобы добавить тип корабля с существующими механиками, выполните три шага.

1. В [Prefabs/Ships](Assets/PiratesShipWars/Prefabs/Ships) создайте **Prefab Variant** от `Ship.prefab` или дубликат одного из вариантов. Настройте размер `Visual`, паруса и спрайты для обеих команд в `ShipView`. В массивах **Blue** и **Red** первые три спрайта показывают состояния корпуса по мере повреждения, четвёртый используется для парусов.
2. В [Configs/Ships](Assets/PiratesShipWars/Configs/Ships) выберите **Create → Pirates Ship Wars → Ship**. Дайте файлу уникальное имя для статистики, заполните **Display Name**, **Health**, **Damage**, **Range**, **Move Cost**, **Max Route** и перетащите созданный префаб в **Prefab**. Диапазон дальности от 1 до 6 клеток определяется действующими правилами урона.
3. Перетащите созданный asset в нужный слот **Active Ships**. Запустите бой, проверьте подписи и размещение на карте. Для исходного состава по порядку используются [Sloop](Assets/PiratesShipWars/Configs/Ships/Sloop.asset), [Frigate](Assets/PiratesShipWars/Configs/Ships/Frigate.asset), [Galleon](Assets/PiratesShipWars/Configs/Ships/Galleon.asset).

В [Battle](Assets/PiratesShipWars/Scenes/Battle.unity) объект **SceneManager** передаёт настройки в `BattleBootstrap`. Камера, EventSystem и связанный UI остаются в сцене. [ShipFactory](Assets/PiratesShipWars/Scripts/Unity/ShipFactory.cs) создаёт корабли при запуске каждого матча. Подробности и результаты проверок приведены в [отчёте о структуре проекта](Docs/Fleet-Refactor.md).

## Где редактировать интерфейс

Откройте [Prefabs/UI](Assets/PiratesShipWars/Prefabs/UI) в Project. Двойной щелчок по префабу откроет его в Prefab Mode. Для настройки расположения в общем контексте откройте соответствующую сцену без запуска Play Mode.

| Что изменить | Префаб |
| --- | --- |
| Главное меню и загрузка | [MainMenu](Assets/PiratesShipWars/Prefabs/UI/MainMenu.prefab), [Loading](Assets/PiratesShipWars/Prefabs/UI/Loading.prefab) |
| Компоновка боя, таймер, кнопки, нижняя строка | [BattleHUD](Assets/PiratesShipWars/Prefabs/UI/BattleHUD.prefab) |
| Правая панель и кнопки приказов | [Orders](Assets/PiratesShipWars/Prefabs/UI/Orders.prefab) |
| Обе очереди кораблей | [FleetQueue](Assets/PiratesShipWars/Prefabs/UI/FleetQueue.prefab) |
| Игровое поле | [BattleBoard](Assets/PiratesShipWars/Prefabs/UI/BattleBoard.prefab) |
| Общая основа и внешний вид каждого типа | [Ship](Assets/PiratesShipWars/Prefabs/Ships/Ship.prefab), [Sloop](Assets/PiratesShipWars/Prefabs/Ships/Sloop.prefab), [Frigate](Assets/PiratesShipWars/Prefabs/Ships/Frigate.prefab), [Galleon](Assets/PiratesShipWars/Prefabs/Ships/Galleon.prefab) |
| Эффекты попадания и промаха | [SeaEffects](Assets/PiratesShipWars/Prefabs/VFX/SeaEffects.prefab) |
| Окна паузы, результата и отладки | [PauseDialog](Assets/PiratesShipWars/Prefabs/UI/PauseDialog.prefab), [ResultDialog](Assets/PiratesShipWars/Prefabs/UI/ResultDialog.prefab), [DebugDialog](Assets/PiratesShipWars/Prefabs/UI/DebugDialog.prefab) |

Позиции судов и подсветку определяет состояние матча. [Остров и скала](Assets/PiratesShipWars/Prefabs/Map) расставляются при загрузке карты. При замене элемента сохраните его ссылки в Inspector у BattleBootstrap. Веса бота задаются в [BotWeights](Assets/PiratesShipWars/Configs/AI/BotWeights.asset) и копируются при старте матча.

## Проверки

В **Window → General → Test Runner** запустите **Run All** отдельно во вкладках **EditMode** и **PlayMode**. В EditMode проверяются игровые правила, генерация, решения бота и связи префабов. В PlayMode [BattleViewTests](Assets/PiratesShipWars/Tests/PlayMode/BattleViewTests.cs) проводят обе разновидности матча через интерфейс. На полный бой с ботом требуется около минуты. Отчёты можно экспортировать в исключённую из Git папку `TestResults/`.

Для надписей на Canvas используйте **TextMeshProUGUI**, для ссылок в коде — **TMP_Text**, для полей ввода — **TMP_InputField**. Проверяйте кириллицу и размеры подписей в Game View. Правила работы собраны в [AGENTS.md](AGENTS.md).

## Парные матчи M4 в Editor

1. В Unity откройте **Pirates Ship Wars → M4 → Парные матчи**. Окно можно закрепить рядом с Game View.
2. Запустите Play и войдите в бой через **Играть против бота**. В окне серии нажмите **Начать партию 1**. Эта команда заменит текущий бой. Игрок управляет синими.
3. Доиграйте до результата, включая возможную сдачу. Вернитесь в окно серии и нажмите **Начать партию 2**. Второй матч пройдёт на той же карте с другой инициативой. Для каждой следующей пары порядок первого хода меняется.
4. Повторите для 20 пар. После выхода из Play серия продолжится с первого незаписанного матча. При выходе в меню до результата партия не засчитывается. Кнопка **Реванш** запускает обычный бой вне серии.

Во время записи отключены подмена попаданий, правка HP и ускорение. Итоги сохраняются локально в `TestResults/M4/Fleets/Human.csv` после завершения первой партии. Прежние серии в `TestResults/M4/` и `TestResults/M4/Duel/` остаются отдельными. Внутри серии сохраняйте неизменными составы, правила и веса бота.

В EditMode тесты [PairedMatchTests](Assets/PiratesShipWars/Tests/EditMode/PairedMatchTests.cs) записывают в `TestResults/M4/Fleets/` основную серию `BotVsBot.csv` (seed 0–99), контрольную `Validation.csv` (100–199) и сравнение тактик `Policies.csv`. Для каждой карты проверяются обе инициативы. Префиксы колонок A1–A3 и B1–B3 обозначают команду и слот. Поле Type содержит имя файла описания корабля без расширения в URL-кодировке. [Исходный отчёт M4](Docs/M4-Report.md) и [результаты дуэлей](Docs/M4-Duel.md) содержат методику и ограничения замеров.

В [BotWeights](Assets/PiratesShipWars/Configs/AI/BotWeights.asset) поле **Outcome** задаёт вес победы или поражения. В группе **Дуэль 1 на 1** настраиваются начало и максимум агрессии в парах ходов без урона, множитель при равных HP, бонусы сближения и выстрела, снижение штрафа за риск. После попадания с уроном бот сразу возвращается к обычной оценке. Изменения в Inspector влияют на следующий матч.

## Проект

Код, тесты и ресурсы игры находятся в [Assets/PiratesShipWars](Assets/PiratesShipWars). Пакеты закреплены в [manifest.json](Packages/manifest.json) и [packages-lock.json](Packages/packages-lock.json). Для M0 используются URP 17.3.0 с Renderer2D, Input System 1.19.0, uGUI 2.0.0 и Unity Test Framework 1.6.0.

Для первого APK потребуется добавить к этой версии Editor через Unity Hub модуль **Android Build Support** с **Android SDK & NDK Tools** и **OpenJDK**. Перед сборкой проверьте профиль Android, порядок сцен MainMenu → Battle и обе горизонтальные ориентации. Минимальную версию Android и устройства предстоит согласовать.

[План MVP](Docs/MVP-Plan.md) · [Результаты M0](Docs/M0-Report.md) · [Результаты M1](Docs/M1-Report.md) · [Результаты M2](Docs/M2-Report.md) · [Результаты M3](Docs/M3-Report.md) · [Результаты M4](Docs/M4-Report.md)

Графика Kenney Pirate Pack используется с [лицензией CC0](Docs/ThirdParty/Kenney-PiratePack-LICENSE.txt). Шрифт Liberation Sans входит в ресурсы TextMeshPro и распространяется по [лицензии OFL](Assets/PiratesShipWars/Art/TextMesh%20Pro/Fonts/LiberationSans%20-%20OFL.txt).
